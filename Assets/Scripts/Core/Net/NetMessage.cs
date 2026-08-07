using System;

namespace Donjon.Core.Net
{
    /// <summary>
    /// Un message du jeu : de quelle famille il est, à quoi il se rapporte, qui l'a produit, et ce
    /// qu'il dit.
    ///
    /// L'auteur voyage avec chaque message et non avec le paquet qui les porte, alors qu'un paquet
    /// n'a par nature qu'un expéditeur. C'est deux octets de plus par message, payés pour une seule
    /// chose : que l'hôte puisse mêler dans le même envoi ce qu'il annonce lui-même et ce qu'il
    /// relaie pour un client. Sans cela il faudrait un paquet par auteur, et la promesse d'un seul
    /// envoi par destinataire tomberait le jour où deux joueurs frappent dans la même image — c'est-
    /// à-dire tout le temps.
    ///
    /// La cible est l'identité réseau de l'objet concerné, telle que le simulateur la distribue.
    /// Zéro pour ce qui ne vise rien de particulier : une graine, une issue de niveau, un solde.
    /// </summary>
    public readonly struct NetMessage
    {
        /// <summary>Ce que coûte un message avant sa charge utile : genre, auteur, cible, longueur.</summary>
        public const int HeaderByteCount = 9;

        /// <summary>
        /// Ce qu'un message peut porter au plus. Le canal accepterait davantage en fragmentant, mais
        /// un message du jeu qui aurait besoin d'être fragmenté arriverait après avoir cessé d'être
        /// vrai : le plafond est là pour que cette erreur-là se voie à l'écriture.
        /// </summary>
        public const int MaxPayloadByteCount = 512;

        /// <summary>Auteur d'un message que l'hôte produit de son propre chef.</summary>
        public const int HostAuthor = -1;

        public NetMessage(NetMessageKind kind, int authorId, uint targetId, ArraySegment<byte> payload)
        {
            Kind = kind;
            AuthorId = authorId;
            TargetId = targetId;
            Payload = payload;
        }

        public NetMessageKind Kind { get; }

        /// <summary>
        /// Le joueur qui a produit ce message, ou <see cref="HostAuthor"/> pour l'hôte lui-même.
        ///
        /// Chez l'hôte, cette valeur est réécrite avec l'expéditeur réel du paquet avant toute
        /// autre chose. C'est la ligne qui empêche un client de faire frapper l'avatar de son
        /// voisin, ou de signer une annonce du nom de l'hôte.
        /// </summary>
        public int AuthorId { get; }

        /// <summary>L'objet visé, ou zéro quand le message ne vise rien.</summary>
        public uint TargetId { get; }

        public ArraySegment<byte> Payload { get; }

        /// <summary>Pose le message dans le tampon d'un envoi, à la suite de ceux qui précèdent.</summary>
        public void Write(ref NetWriter writer)
        {
            writer.WriteByte((byte)Kind);
            writer.WriteShort((short)AuthorId);
            writer.WriteObjectId(TargetId);
            writer.WriteUShort((ushort)Payload.Count);

            if (Payload.Array != null)
            {
                writer.WriteBytes(Payload.Array, Payload.Offset, Payload.Count);
            }
        }

        /// <summary>
        /// Relit le message suivant d'un envoi groupé. Rend faux à la fin du paquet comme sur un
        /// paquet abîmé : les deux se traitent pareil — on s'arrête, et ce qui a déjà été lu reste
        /// bon. Un envoi tronqué ne fait donc perdre que sa fin.
        /// </summary>
        public static bool TryRead(ref NetReader reader, out NetMessage message)
        {
            message = default;

            if (reader.Remaining < HeaderByteCount)
            {
                return false;
            }

            NetMessageKind kind = (NetMessageKind)reader.ReadByte();
            int authorId = reader.ReadShort();
            uint targetId = reader.ReadObjectId();
            int length = reader.ReadUShort();

            if (length > MaxPayloadByteCount)
            {
                return false;
            }

            ArraySegment<byte> payload = reader.ReadSegment(length);

            if (!reader.IsIntact)
            {
                return false;
            }

            message = new NetMessage(kind, authorId, targetId, payload);
            return true;
        }

        /// <summary>Le même message, réattribué à son expéditeur réel.</summary>
        public NetMessage SignedBy(int authorId)
        {
            return new NetMessage(Kind, authorId, TargetId, Payload);
        }

        /// <summary>De quoi relire la charge utile telle que sa famille l'a écrite.</summary>
        public NetReader OpenPayload()
        {
            return new NetReader(Payload);
        }
    }
}
