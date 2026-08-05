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
    /// s'épuisent — long sans être plus dur. Le temps du milieu coupe ce combat en deux : l'alien
    /// s'y dérobe, l'équipe doit le retrouver, et ce qu'elle a appris à esquiver ne lui sert plus
    /// à rien pendant qu'elle cherche son chemin.
    ///
    /// Les trois temps ont chacun leur lieu, et ces lieux se suivent : l'équipe part d'une
    /// antichambre où elle choisit son arme, entre dans la première salle où l'alien l'attend, le
    /// poursuit dans le dédale quand il s'y réfugie, et le retrouve dans la salle du fond. Rien
    /// n'est téléporté : le niveau se traverse.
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

        [Tooltip("La cloison qui ferme le dédale, retirée quand l'alien s'y réfugie.")]
        [SerializeField] private GameObject _mazeDoor;

        [Tooltip("Le centre de la salle du fond, où se joue le dernier temps.")]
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

            // Ses points de vie suivent l'effectif, et se fixent ici : le contrat commun ne démarre
            // le niveau qu'une fois toute l'équipe arrivée, c'est donc le seul moment où l'on sait
            // combien de lames l'attendent.
            _alien.ApplyTeamScaling();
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
        /// Ouvre la chasse : l'alien se réfugie dans un dédale qui vient d'être creusé, et la
        /// cloison qui le fermait s'ouvre derrière lui.
        ///
        /// L'équipe n'est pas transportée : elle le suit à pied, par où il est passé. Un niveau qui
        /// téléporte ses joueurs d'une salle à l'autre leur retire ce qu'ils viennent de faire —
        /// ici, la décision de le poursuivre reste la leur, et le seuil du dédale se franchit.
        ///
        /// Il y est intouchable, et pour la durée de cette phase seulement. C'est ce qui fait la
        /// différence entre fuir et combattre en reculant : sans cela, le premier couloir un peu
        /// large redeviendrait une arène, et la chasse n'aurait servi qu'à déplacer le combat.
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

            // Il se terre au fond du dédale, sans rien tenter. Ce n'est pas lui que cette phase
            // oppose à l'équipe, c'est le plan : le croiser dans un couloir ne doit rien coûter.
            _alien.transform.position = _maze.HunterStart;
            _alien.SetInvulnerable(true);
            _pattern?.SetHiding(true);

            // La cloison s'efface : c'est le seul signe qui dise où il est parti.
            _mazeDoor?.SetActive(false);
        }

        /// <summary>
        /// Referme la chasse : l'alien gagne la salle du fond et s'y retourne, de nouveau atteignable.
        ///
        /// Le dédale reste debout. L'effacer maintenant laisserait sans sol ceux qui y sont encore,
        /// et il n'est pas dit que toute l'équipe soit sortie en même temps que le premier.
        /// </summary>
        private void BeginFinal()
        {
            _phase = Phase.Final;

            Vector3 arena = _arena != null ? _arena.position : Vector3.zero;

            // Il attend au fond de la salle et non sur son seuil : réapparaître au contact de qui
            // en sort lui offrirait une frappe que personne n'a eu l'occasion d'éviter.
            _alien.transform.position = arena + Vector3.forward * 12f + Vector3.up * 1.5f;
            _alien.SetInvulnerable(false);
            _pattern?.SetHiding(false);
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

        private void OnAlienDefeated(AdaptiveAlien alien)
        {
            _phase = Phase.Termine;
            ReportSuccess();
        }
    }
}
