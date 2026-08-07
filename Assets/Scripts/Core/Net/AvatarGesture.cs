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
    /// Le message est volontairement minuscule et de taille fixe : neuf octets, quantifiés, qui
    /// tiennent dans un seul paquet. Un geste qui aurait besoin d'être fragmenté arriverait après
    /// avoir fini d'être joué.
    /// </summary>
    public readonly struct AvatarGesture
    {
        /// <summary>Taille du message, invariable. Un message d'une autre taille est rejeté.</summary>
        public const int ByteCount = 9;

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

        /// <summary>
        /// Écrit le message, précédé de l'identifiant du joueur qui l'a joué.
        ///
        /// L'auteur voyage dans le message et non dans l'enveloppe : chez un client, l'expéditeur
        /// du paquet est l'hôte, qui relaie — le seul moyen de savoir de quel coéquipier il s'agit
        /// est de le lire ici.
        /// </summary>
        public byte[] ToBytes(int playerId)
        {
            byte[] data = new byte[ByteCount];

            data[0] = (byte)Kind;
            data[1] = (byte)Weapon;
            data[2] = (byte)Spell;
            data[3] = (byte)Mathf.RoundToInt(Mathf.Clamp(Seconds, 0f, MaxSeconds) * 100f);
            data[4] = (byte)Mathf.Clamp(Mathf.RoundToInt(Pitch) + PitchOffset, 0, 255);

            data[5] = (byte)playerId;
            data[6] = (byte)(playerId >> 8);
            data[7] = (byte)(playerId >> 16);
            data[8] = (byte)(playerId >> 24);

            return data;
        }

        /// <summary>
        /// Relit un message reçu. Rend faux sur tout ce qui n'a pas la bonne taille : le canal de
        /// données fiables est partagé, et un jour quelque chose d'autre y passera.
        /// </summary>
        public static bool TryRead(ArraySegment<byte> data, out int playerId, out AvatarGesture gesture)
        {
            playerId = 0;
            gesture = default;

            if (data.Array == null || data.Count != ByteCount)
            {
                return false;
            }

            byte[] bytes = data.Array;
            int start = data.Offset;

            gesture = new AvatarGesture(
                (AvatarGestureKind)bytes[start],
                (WeaponType)bytes[start + 1],
                (WeaponSpell)bytes[start + 2],
                bytes[start + 3] / 100f,
                bytes[start + 4] - PitchOffset);

            playerId = bytes[start + 5]
                       | (bytes[start + 6] << 8)
                       | (bytes[start + 7] << 16)
                       | (bytes[start + 8] << 24);

            return true;
        }
    }
}
