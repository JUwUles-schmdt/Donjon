using Donjon.Core.Session;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Combat
{
    /// <summary>
    /// Ce que l'effectif de l'équipe change aux points de vie d'un boss.
    ///
    /// Un boss taillé pour un joueur tombe en quelques secondes devant quatre, qui frappent quatre
    /// fois plus vite sans que lui n'ait appris à frapper plus fort. Ses points de vie suivent donc
    /// le nombre de présents — et seulement les siens : les gardes de salle et les chaloupes
    /// restent ce qu'elles sont, parce que leur nombre est déjà la difficulté qu'elles opposent.
    ///
    /// La montée est délibérément inférieure à l'effectif. Quatre joueurs frappent quatre fois plus
    /// mais s'organisent mal, se gênent et tombent séparément : quadrupler les points de vie
    /// rendrait le combat plus long pour tout le monde, ce qui n'est pas la même chose que plus dur.
    /// </summary>
    public static class TeamScaling
    {
        /// <summary>Ce que chaque joueur au-delà du premier ajoute, en proportion.</summary>
        public const float PerExtraPlayer = 0.6f;

        /// <summary>
        /// L'effectif à prendre en compte.
        ///
        /// La session fait foi quand elle existe : c'est elle qui connaît la composition, y compris
        /// celle d'un joueur dont l'avatar n'a pas encore été posé. Les avatars présents servent de
        /// repli pour une scène ouverte directement dans l'éditeur, et un seul joueur à défaut.
        /// </summary>
        public static int PlayerCount
        {
            get
            {
                GameSession session = GameSession.Instance;

                if (session != null && session.Players.Count > 0)
                {
                    return session.Players.Count;
                }

                return Mathf.Max(1, PlayerHealth.ActivePlayers.Count);
            }
        }

        /// <summary>Le facteur à appliquer aux points de vie d'un boss, jamais inférieur à 1.</summary>
        public static float HealthMultiplier => 1f + PerExtraPlayer * (PlayerCount - 1);
    }
}
