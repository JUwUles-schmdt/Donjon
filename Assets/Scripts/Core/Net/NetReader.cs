using System;

namespace Donjon.Core.Net
{
    /// <summary>
    /// La relecture de ce que <see cref="NetWriter"/> a posé, bornée à ce qui est réellement arrivé.
    ///
    /// Toute la difficulté d'un canal partagé est là : ce qu'on reçoit n'est pas forcément ce qu'on
    /// attend. Un message tronqué, un message d'une autre version du jeu, un message qu'on n'a jamais
    /// écrit — et une lecture naïve part au-delà du tableau, ou pire, lit des octets appartenant au
    /// message suivant et fait naître un ennemi aux points de vie tirés du hasard de la mémoire.
    ///
    /// D'où le parti pris : une lecture qui déborde ne lève pas, elle rend zéro et baisse
    /// <see cref="IsIntact"/> une fois pour toutes. L'appelant peut donc lire son message d'un trait,
    /// lisiblement, et ne poser la question qu'à la fin — au lieu d'un <c>if</c> par champ. Un message
    /// qui n'est plus intact est jeté en entier ; on ne rattrape rien à moitié.
    /// </summary>
    public struct NetReader
    {
        private readonly byte[] _buffer;
        private readonly int _end;
        private int _position;
        private bool _intact;

        public NetReader(ArraySegment<byte> data)
        {
            _buffer = data.Array;
            _position = data.Offset;
            _end = data.Offset + data.Count;
            _intact = data.Array != null;
        }

        public NetReader(byte[] buffer, int start, int count)
        {
            _buffer = buffer;
            _position = start;
            _end = start + count;
            _intact = buffer != null && start + count <= buffer.Length;
        }

        /// <summary>Vrai tant qu'aucune lecture n'a demandé plus d'octets qu'il n'en restait.</summary>
        public bool IsIntact => _intact;

        /// <summary>Combien d'octets restent à lire. Zéro quand le message est épuisé.</summary>
        public int Remaining => _intact ? _end - _position : 0;

        public byte ReadByte()
        {
            if (!Reserve(1))
            {
                return 0;
            }

            return _buffer[_position++];
        }

        public bool ReadBool()
        {
            return ReadByte() != 0;
        }

        public short ReadShort()
        {
            return unchecked((short)ReadUShort());
        }

        public ushort ReadUShort()
        {
            if (!Reserve(2))
            {
                return 0;
            }

            int value = _buffer[_position] | (_buffer[_position + 1] << 8);
            _position += 2;
            return (ushort)value;
        }

        public int ReadInt()
        {
            return unchecked((int)ReadUInt());
        }

        public uint ReadUInt()
        {
            if (!Reserve(4))
            {
                return 0;
            }

            uint value = (uint)(_buffer[_position]
                                | (_buffer[_position + 1] << 8)
                                | (_buffer[_position + 2] << 16)
                                | (_buffer[_position + 3] << 24));
            _position += 4;
            return value;
        }

        public float ReadFloat()
        {
            return System.BitConverter.Int32BitsToSingle(unchecked((int)ReadUInt()));
        }

        /// <summary>
        /// La valeur rendue par <see cref="NetWriter.WriteQuantized"/>, avec la même échelle. Une
        /// échelle qui ne correspondrait pas donnerait une valeur cent fois trop grande sans que
        /// rien ne le signale : les deux appels vont toujours par paires, dans le même fichier.
        /// </summary>
        public float ReadQuantized(float scale)
        {
            return scale == 0f ? 0f : ReadShort() / scale;
        }

        public uint ReadObjectId()
        {
            return ReadUInt();
        }

        /// <summary>
        /// Le texte qu'a posé <see cref="NetWriter.WriteString"/> : sa longueur, puis ses octets.
        ///
        /// Une longueur qui dépasserait <see cref="NetWriter.MaxStringByteCount"/> rompt la lecture
        /// au lieu d'être suivie. C'est le seul champ de ce canal dont la taille est dictée par le
        /// message lui-même, et donc le seul qu'un paquet abîmé — ou une machine qui ne joue pas la
        /// même version — puisse faire lire jusqu'au bout du tampon.
        ///
        /// Ce qui n'est pas de l'UTF-8 valide rend une chaîne vide plutôt que des points
        /// d'interrogation : un pseudo illisible vaut mieux absent qu'affiché en charabia.
        /// </summary>
        public string ReadString()
        {
            int count = ReadByte();

            if (!_intact || count > NetWriter.MaxStringByteCount)
            {
                _intact = false;
                return string.Empty;
            }

            ArraySegment<byte> bytes = ReadSegment(count);

            if (!_intact || bytes.Array == null)
            {
                return string.Empty;
            }

            try
            {
                return new System.Text.UTF8Encoding(false, true)
                    .GetString(bytes.Array, bytes.Offset, bytes.Count);
            }
            catch (ArgumentException)
            {
                return string.Empty;
            }
        }

        /// <summary>
        /// Une tranche des octets restants, sans les recopier : ce que le canal remet à un genre de
        /// message pour qu'il la relise à sa façon. Une tranche plus longue que ce qui reste rompt
        /// la lecture au lieu de rendre ce qu'elle trouve.
        /// </summary>
        public ArraySegment<byte> ReadSegment(int count)
        {
            if (!Reserve(count))
            {
                return default;
            }

            ArraySegment<byte> segment = new ArraySegment<byte>(_buffer, _position, count);
            _position += count;
            return segment;
        }

        private bool Reserve(int count)
        {
            if (!_intact || count < 0 || _position + count > _end)
            {
                _intact = false;
                return false;
            }

            return true;
        }
    }
}
