using System;
using Donjon.Core.Economy;
using UnityEngine;

namespace Donjon.Core.Net
{
    /// <summary>
    /// Le geste d'un avatar, mis en forme pour le réseau : ce qu'il a fait, avec quelle arme, sur
    /// combien de temps, et vers où il regardait en le faisant.
    ///
    /// Ce qui voyage est l'annonce du geste et non le geste lui-même. Répliquer la position de
    /// l'arme image par image aurait coûté un flux continu par joueur pour un mouvement qui dure
    /// trois dixièmes de seconde ; ici, un message part au moment où le coup s'engage et chaque
    /// machine rejoue le geste en entier chez elle — avec sa traînée, ses poses et sa cadence, que
    /// personne n'a besoin de transmettre puisqu'elles sont écrites dans le même code partout.
    ///
    /// Le message est volontairement minuscule et de taille fixe : cinq octets, quantifiés. L'auteur
    /// n'y figure plus — il voyage dans l'en-tête que le canal pose devant chaque message, et l'y
    /// répéter coûterait quatre octets pour une information que le canal réécrit de toute façon avec
    /// l'expéditeur réel.
    /// </summary>
    public readonly struct AvatarGesture
    {
        /// <summary>Taille du message, invariable. Un message d'une autre taille est rejeté.</summary>
        public const int ByteCount = 5;

        /// <summary>
        /// Durée maximale transmissible, la durée voyageant en centièmes de seconde sur un octet.
        /// Aucun geste du jeu n'en approche : le plus long est une garde tenue, plafonnée bien
        /// avant. Une durée plus longue est ramenée à ce plafond plutôt que de repartir à zéro.
        /// </summary>
        private const float MaxSeconds = 2.55f;

        /// <summary>
        /// Ce qu'on ajoute à l'inclinaison du regard pour la loger dans un octet non signé. Le
        /// regard va de quatre-vingts degrés vers le bas à autant vers le haut : le décalage tient
        /// donc largement, au degré près, qui ne se voit pas sur un bras qui se lève.
        /// </summary>
        private const int PitchOffset = 128;

        public AvatarGesture(AvatarGestureKind kind, WeaponType weapon, WeaponSpell spell, float seconds, float pitch)
        {
            Kind = kind;
            Weapon = weapon;
            Spell = spell;
            Seconds = seconds;
            Pitch = pitch;
        }

        public AvatarGestureKind Kind { get; }

        /// <summary>L'arme portée au moment du geste : elle en décide la forme et le modèle montré.</summary>
        public WeaponType Weapon { get; }

        /// <summary>Le tour déclenché, sans objet pour une frappe.</summary>
        public WeaponSpell Spell { get; }

        /// <summary>
        /// La durée du geste, telle que la machine du joueur l'a calculée. Transmise plutôt que
        /// recalculée : elle dépend de la cadence de l'arme au palier atteint, que les autres
        /// machines ne connaissent pas.
        /// </summary>
        public float Seconds { get; }

        /// <summary>
        /// L'inclinaison du regard au moment du geste, en degrés. C'est elle qui fait qu'un coup
        /// porté vers un rat au sol descend, au lieu de balayer l'air à hauteur d'épaule.
        /// </summary>
        public float Pitch { get; }

        /// <summary>Pose le geste dans le tampon du canal, à la suite des messages de la même image.</summary>
        public void Write(ref NetWriter writer)
        {
            writer.WriteByte((byte)Kind);
            writer.WriteByte((byte)Weapon);
            writer.WriteByte((byte)Spell);
            writer.WriteByte((byte)Mathf.RoundToInt(Mathf.Clamp(Seconds, 0f, MaxSeconds) * 100f));
            writer.WriteByte((byte)Mathf.Clamp(Mathf.RoundToInt(Pitch) + PitchOffset, 0, 255));
        }

        /// <summary>
        /// Relit un geste reçu. Rend faux sur ce qui n'a pas la bonne taille : le canal est partagé,
        /// et une machine qui ne jouerait pas la même version du jeu y mettrait autre chose.
        /// </summary>
        public static bool TryRead(ArraySegment<byte> data, out AvatarGesture gesture)
        {
            gesture = default;

            if (data.Count != ByteCount)
            {
                return false;
            }

            NetReader reader = new NetReader(data);

            AvatarGestureKind kind = (AvatarGestureKind)reader.ReadByte();
            WeaponType weapon = (WeaponType)reader.ReadByte();
            WeaponSpell spell = (WeaponSpell)reader.ReadByte();
            float seconds = reader.ReadByte() / 100f;
            float pitch = reader.ReadByte() - PitchOffset;

            if (!reader.IsIntact)
            {
                return false;
            }

            gesture = new AvatarGesture(kind, weapon, spell, seconds, pitch);
            return true;
        }
    }
}
