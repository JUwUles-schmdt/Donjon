using UnityEngine;

namespace Donjon.Core.Combat
{
    /// <summary>
    /// Un coup porté : ce qu'il retire et qui l'a porté. L'auteur est transporté pour que la cible
    /// puisse refuser un coup selon sa provenance, ce dont dépend l'interdiction du joueur contre joueur.
    /// </summary>
    public readonly struct DamageInfo
    {
        /// <summary>
        /// Le type est contondant par défaut : c'est ce que fait un coup venu de l'environnement,
        /// un boulet ou une charge, et cela évite d'avoir à le préciser partout où il ne compte pas.
        /// </summary>
        public DamageInfo(float amount, GameObject source, bool fromPlayer, DamageType type = DamageType.Contondant)
        {
            Amount = amount;
            Source = source;
            FromPlayer = fromPlayer;
            Type = type;
        }

        public float Amount { get; }

        /// <summary>
        /// La nature du coup. Transportée par le coup lui-même et non déduite de son auteur :
        /// c'est ce qui permet à un ennemi de s'endurcir contre une façon de frapper sans avoir
        /// à remonter jusqu'à l'arme, ni à savoir qu'il existe des armes.
        /// </summary>
        public DamageType Type { get; }

        /// <summary>L'objet à l'origine du coup, ou null quand il vient de l'environnement.</summary>
        public GameObject Source { get; }

        /// <summary>
        /// Vrai quand le coup vient d'un joueur. Les joueurs refusent ces coups entre eux :
        /// le jeu est strictement joueurs contre environnement.
        /// </summary>
        public bool FromPlayer { get; }
    }
}
