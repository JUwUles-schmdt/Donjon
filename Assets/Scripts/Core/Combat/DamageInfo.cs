using UnityEngine;

namespace Donjon.Core.Combat
{
    /// <summary>
    /// Un coup porté : ce qu'il retire et qui l'a porté. L'auteur est transporté pour que la cible
    /// puisse refuser un coup selon sa provenance, ce dont dépend l'interdiction du joueur contre joueur.
    /// </summary>
    public readonly struct DamageInfo
    {
        public DamageInfo(float amount, GameObject source, bool fromPlayer)
        {
            Amount = amount;
            Source = source;
            FromPlayer = fromPlayer;
        }

        public float Amount { get; }

        /// <summary>L'objet à l'origine du coup, ou null quand il vient de l'environnement.</summary>
        public GameObject Source { get; }

        /// <summary>
        /// Vrai quand le coup vient d'un joueur. Les joueurs refusent ces coups entre eux :
        /// le jeu est strictement joueurs contre environnement.
        /// </summary>
        public bool FromPlayer { get; }
    }
}
