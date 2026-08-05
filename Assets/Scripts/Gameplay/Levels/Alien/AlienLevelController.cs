using Donjon.Core.Flow;
using Donjon.Core.Levels;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Alien
{
    /// <summary>
    /// Niveau du pool difficile : abattre un alien qui s'adapte aux dégâts qu'il subit.
    /// Il prouve qu'un niveau peut porter son propre état évolutif sans que la boucle le sache.
    /// L'échec par équipe entièrement à terre vient du contrat commun, pas d'ici.
    ///
    /// Il se joue en trois temps, et non d'une traite. Un boss qu'on affronte dans une seule arène
    /// jusqu'à ce qu'il tombe se résume à la même minute rejouée jusqu'à ce que les chiffres
    /// s'épuisent — long sans être plus dur. La chasse coupe ce combat en deux : elle change de
    /// terrain, retire à l'équipe le droit de riposter, et lui rend un adversaire qu'elle croyait
    /// connaître dans un décor où rien de ce qu'elle avait appris ne sert.
    ///
    /// Les points de vie ne sont pas rendus entre les temps : c'est un seul combat en trois lieux,
    /// et non trois combats à la suite.
    /// </summary>
    public class AlienLevelController : LevelController
    {
        /// <summary>Le temps du niveau où l'on se trouve.</summary>
        public enum Phase
        {
            Combat,
            Chasse,
            Final,
            Termine
        }

        [SerializeField] private AdaptiveAlien _alien;
        [SerializeField] private AlienBossPattern _pattern;

        [Header("Chasse")]
        [SerializeField] private AlienMaze _maze;

        [Tooltip("Part de vie restante en dessous de laquelle la chasse s'ouvre.")]
        [SerializeField, Range(0.1f, 0.95f)] private float _huntStartsAtRatio = 0.6f;

        [Tooltip("Le centre de l'arène, où l'équipe se bat aux premier et dernier temps.")]
        [SerializeField] private Transform _arena;

        private Phase _phase = Phase.Combat;

        /// <summary>Le temps du niveau en cours. L'ATH s'en sert pour l'annoncer.</summary>
        public Phase CurrentPhase => _phase;

        protected override void OnLevelStarted()
        {
            if (_alien == null)
            {
                Debug.LogWarning($"{nameof(AlienLevelController)} : aucun alien assigné.");
                ReportFailure();
                return;
            }

            _phase = Phase.Combat;
            _alien.Defeated += OnAlienDefeated;
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            if (_alien != null)
            {
                _alien.Defeated -= OnAlienDefeated;
            }

            // Le dédale ne survit pas au niveau : la scène est rechargée telle qu'elle a été
            // montée, et des murs laissés là attendraient la prochaine visite.
            _maze?.Clear();
        }

        private void Update()
        {
            if (!IsRunning || _alien == null)
            {
                return;
            }

            switch (_phase)
            {
                case Phase.Combat:
                    if (_alien.Health.Ratio <= _huntStartsAtRatio)
                    {
                        BeginHunt();
                    }

                    break;

                case Phase.Chasse:
                    if (AnyPlayerAtExit())
                    {
                        BeginFinal();
                    }

                    break;
            }
        }

        /// <summary>
        /// Ouvre la chasse : un dédale neuf, l'équipe à son entrée, l'alien au fond et intouchable.
        ///
        /// Intouchable pour la durée de la phase seulement. C'est ce qui fait la différence entre
        /// fuir et combattre en reculant — sans quoi le premier couloir un peu large redeviendrait
        /// une arène, et la chasse n'aurait servi qu'à déplacer le combat.
        /// </summary>
        private void BeginHunt()
        {
            if (_maze == null)
            {
                // Sans dédale, le niveau reste jouable d'une traite plutôt que de rester coincé
                // sur un temps qui ne peut pas s'ouvrir.
                Debug.LogWarning($"{nameof(AlienLevelController)} : aucun dédale monté, la chasse est sautée.");
                _phase = Phase.Final;
                return;
            }

            _phase = Phase.Chasse;
            _maze.Generate(Random.Range(int.MinValue, int.MaxValue));

            MovePlayersTo(_maze.EntrancePosition);
            _alien.transform.position = _maze.HunterStart;
            _alien.SetInvulnerable(true);
            _pattern?.SetHunting(true);
        }

        /// <summary>Referme la chasse et ramène tout le monde dans l'arène pour le dernier temps.</summary>
        private void BeginFinal()
        {
            _phase = Phase.Final;

            Vector3 arena = _arena != null ? _arena.position : Vector3.zero;
            MovePlayersTo(arena);

            // L'alien revient à distance et non au milieu de l'équipe : réapparaître au contact
            // lui offrirait une frappe que personne n'a eu l'occasion d'éviter.
            _alien.transform.position = arena + Vector3.forward * 10f;
            _alien.SetInvulnerable(false);
            _pattern?.SetHunting(false);

            _maze.Clear();
        }

        private bool AnyPlayerAtExit()
        {
            if (_maze == null || !_maze.IsBuilt)
            {
                return false;
            }

            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player != null && !player.IsDowned && _maze.HasReachedExit(player.transform.position))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Déplace l'équipe d'un lieu à l'autre, en éventail : posés au même point, les avatars
        /// naîtraient l'un dans l'autre et la physique les enverrait au loin.
        /// </summary>
        private static void MovePlayersTo(Vector3 destination)
        {
            int index = 0;

            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player == null)
                {
                    continue;
                }

                float angle = index * 90f * Mathf.Deg2Rad;
                Vector3 spread = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * (index == 0 ? 0f : 1.4f);

                player.transform.position = destination + spread + Vector3.up * 1.2f;
                index++;
            }
        }

        private void OnAlienDefeated(AdaptiveAlien alien)
        {
            _phase = Phase.Termine;
            ReportSuccess();
        }
    }
}
