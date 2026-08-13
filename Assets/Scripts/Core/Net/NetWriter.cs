namespace Donjon.Core.Net
{
    /// <summary>
    /// De quoi poser des valeurs dans un tampon d'octets, sans rien allouer au passage.
    ///
    /// Une structure et non une classe, sur un tampon fourni par l'appelant : les messages du jeu
    /// partent par dizaines dans la même image, et un tableau neuf par message ferait travailler le
    /// ramasse-miettes à la cadence du niveau. Le tampon est celui du canal, réemployé d'une image
    /// sur l'autre ; ce qui coûte encore, c'est l'envoi lui-même, une fois par destinataire.
    ///
    /// Étant une structure, elle se passe en <c>ref</c> : un message qui écrirait dans une copie
    /// n'écrirait nulle part. Les méthodes qui prennent la plume la reçoivent donc toutes ainsi.
    ///
    /// Ce qui déborde du tampon n'est pas écrit et lève un drapeau, plutôt que d'écraser ce qui
    /// suit : un message trop long vaut mieux perdu qu'à demi.
    /// </summary>
    public struct NetWriter
    {
        /// <summary>
        /// Ce qu'un texte peut porter d'octets, longueur non comprise. Quatre fois la borne d'un
        /// pseudo : un caractère latin en coûte un, un emoji jusqu'à quatre, et un nom entier de
        /// seize signes tient donc dedans quelle que soit l'écriture employée.
        /// </summary>
        public const int MaxStringByteCount = 64;

        private readonly byte[] _buffer;
        private int _position;
        private bool _overflowed;

        public NetWriter(byte[] buffer)
        {
            _buffer = buffer;
            _position = 0;
            _overflowed = buffer == null;
        }

        public NetWriter(byte[] buffer, int start)
        {
            _buffer = buffer;
            _position = start;
            _overflowed = buffer == null || start > buffer.Length;
        }

        /// <summary>Le tampon écrit, pour qui doit le remettre au canal.</summary>
        public byte[] Buffer => _buffer;

        /// <summary>Combien d'octets ont été posés jusqu'ici.</summary>
        public int Position => _position;

        /// <summary>Vrai dès qu'une écriture n'a pas tenu. Le contenu est alors à jeter.</summary>
        public bool HasOverflowed => _overflowed;

        public void WriteByte(byte value)
        {
            if (!Reserve(1))
            {
                return;
            }

            _buffer[_position++] = value;
        }

        public void WriteBool(bool value)
        {
            WriteByte(value ? (byte)1 : (byte)0);
        }

        /// <summary>
        /// Un entier court, en petit-boutiste. L'ordre des octets est fixé ici et non emprunté à la
        /// machine : deux joueurs peuvent tourner sur des processeurs qui ne le rangent pas pareil.
        /// </summary>
        public void WriteShort(short value)
        {
            WriteUShort(unchecked((ushort)value));
        }

        public void WriteUShort(ushort value)
        {
            if (!Reserve(2))
            {
                return;
            }

            _buffer[_position++] = (byte)value;
            _buffer[_position++] = (byte)(value >> 8);
        }

        public void WriteInt(int value)
        {
            WriteUInt(unchecked((uint)value));
        }

        public void WriteUInt(uint value)
        {
            if (!Reserve(4))
            {
                return;
            }

            _buffer[_position++] = (byte)value;
            _buffer[_position++] = (byte)(value >> 8);
            _buffer[_position++] = (byte)(value >> 16);
            _buffer[_position++] = (byte)(value >> 24);
        }

        /// <summary>
        /// Un flottant tel quel, quatre octets. À réserver à ce qui a besoin de toute sa précision :
        /// la plupart des grandeurs du jeu — des points de vie, un angle, une durée — tiennent dans
        /// une valeur quantifiée deux fois plus courte.
        /// </summary>
        public void WriteFloat(float value)
        {
            WriteUInt(unchecked((uint)System.BitConverter.SingleToInt32Bits(value)));
        }

        /// <summary>
        /// Un flottant ramené à un entier court en le multipliant par une échelle convenue.
        ///
        /// C'est ce qui fait tenir un point de vie ou un angle dans deux octets au lieu de quatre.
        /// L'échelle dit ce qu'on garde : cent pour des centièmes, un pour des unités entières. Une
        /// valeur qui sort de la plage est ramenée à son bord plutôt que de repartir de l'autre côté,
        /// parce qu'une barre de vie plafonnée se voit moins qu'une barre qui saute au maximum.
        /// </summary>
        public void WriteQuantized(float value, float scale)
        {
            float scaled = value * scale;

            if (scaled > short.MaxValue)
            {
                scaled = short.MaxValue;
            }
            else if (scaled < short.MinValue)
            {
                scaled = short.MinValue;
            }

            WriteShort((short)(scaled >= 0f ? scaled + 0.5f : scaled - 0.5f));
        }

        /// <summary>
        /// L'identité réseau d'un objet, telle que le simulateur la distribue. Elle est ce qui
        /// permet à l'annonce de désigner un ennemi précis chez celui qui la reçoit, sans que les
        /// deux machines aient à s'entendre sur un annuaire.
        /// </summary>
        public void WriteObjectId(uint objectId)
        {
            WriteUInt(objectId);
        }

        /// <summary>
        /// Un texte court, précédé de sa longueur en octets.
        ///
        /// Un octet de longueur et pas davantage : le seul texte que ce canal ait à porter est un
        /// pseudo, borné à <c>PlayerIdentity.MaxLength</c> caractères. Ce qui dépasserait
        /// <see cref="MaxStringByteCount"/> est tronqué à l'écriture plutôt que refusé — un nom
        /// écourté reste un nom, là où un message perdu ferait un joueur sans étiquette.
        ///
        /// La troncature porte sur les octets et non sur les caractères, et elle recule jusqu'à la
        /// dernière frontière de caractère : couper au milieu d'une séquence UTF-8 donnerait un
        /// texte que le lecteur d'en face ne saurait pas relire.
        /// </summary>
        public void WriteString(string value)
        {
            byte[] bytes = System.Text.Encoding.UTF8.GetBytes(value ?? string.Empty);
            int count = bytes.Length;

            if (count > MaxStringByteCount)
            {
                count = MaxStringByteCount;

                // Un octet de continuation vaut 10xxxxxx : tant qu'on est dessus, on est au milieu
                // d'un caractère, et il faut reculer jusqu'à celui qui l'ouvre.
                while (count > 0 && (bytes[count] & 0xC0) == 0x80)
                {
                    count--;
                }
            }

            WriteByte((byte)count);
            WriteBytes(bytes, 0, count);
        }

        /// <summary>Recopie un bloc d'octets déjà formé.</summary>
        public void WriteBytes(byte[] source, int start, int count)
        {
            if (source == null || !Reserve(count))
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                _buffer[_position++] = source[start + i];
            }
        }

        private bool Reserve(int count)
        {
            if (_overflowed || _position + count > _buffer.Length)
            {
                _overflowed = true;
                return false;
            }

            return true;
        }
    }
}
