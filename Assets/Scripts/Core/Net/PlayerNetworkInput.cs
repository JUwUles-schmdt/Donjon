using Fusion;
using UnityEngine;

namespace Donjon.Core.Net
{
    /// <summary>
    /// Ce que la machine d'un joueur envoie au simulateur à chaque pas : ses intentions, et rien
    /// d'autre.
    ///
    /// Ce sont des intentions et non des résultats — une direction demandée, pas une position
    /// atteinte. C'est ce qui distingue une architecture où l'hôte fait autorité d'une où chacun
    /// annonce où il se trouve : ici, personne ne peut se téléporter en le déclarant.
    ///
    /// La structure est volontairement minuscule. Elle voyage à chaque tick, pour chaque joueur :
    /// tout ce qu'on y met est payé plusieurs dizaines de fois par seconde. Les boutons tiennent
    /// donc dans un seul octet plutôt que dans quatre booléens.
    /// </summary>
    public struct PlayerNetworkInput : INetworkInput
    {
        public const byte JumpBit = 1 << 0;
        public const byte AttackBit = 1 << 1;
        public const byte SpellBit = 1 << 2;
        public const byte InteractBit = 1 << 3;

        /// <summary>Le déplacement demandé, dans le repère du joueur.</summary>
        public Vector2 Move;

        /// <summary>Le mouvement de vue de ce pas, en unités de souris.</summary>
        public Vector2 Look;

        /// <summary>Les boutons tenus, un bit chacun.</summary>
        public byte Buttons;

        public bool IsPressed(byte bit) => (Buttons & bit) != 0;

        public void SetPressed(byte bit, bool pressed)
        {
            if (pressed)
            {
                Buttons |= bit;
                return;
            }

            Buttons &= (byte)~bit;
        }
    }
}
