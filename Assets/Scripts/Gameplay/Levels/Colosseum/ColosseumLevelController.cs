using Donjon.Core.Flow;
using Donjon.Core.Levels;
using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Levels.Alien;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Colosseum
{
    /// <summary>
    /// Niveau du pool difficile : tenir un nombre de vagues dans l'arène, puis abattre ce qui entre
    /// à la fin.
    ///
    /// Les assaillants viennent des autres niveaux, mélangés et tirés au hasard : une pièce
    /// d'échecs, un pirate, un rat, dans un ordre que rien n'annonce. C'est le seul niveau qui
    /// demande de reconnaître un adversaire au lieu de l'apprendre — ailleurs, on sait ce qu'on va
    /// affronter avant d'entrer, et l'on choisit son arme en conséquence. Ici, la même arme devra
    /// servir contre ce qui charge et contre ce qui détale.
    ///
    /// Il n'a ni minuteur ni objectif à ramasser. Ce qu'il demande tient en une phrase — rester
    /// debout — et c'est ce qui en fait le niveau où l'on va mesurer ce que valent ses paliers.
    /// </summary>
    public class ColosseumLevelController : LevelController
    {
        [Header("Vagues")]
        [SerializeField] private WaveSpawner _spawner;

        [Tooltip("Nombre de vagues avant que le gardien n'entre.")]
        [SerializeField] private int _waveCount = 5;

        [SerializeField] private int _firstWaveSize = 3;

        [Tooltip("Ce que chaque vague ajoute à la précédente.")]
        [SerializeField] private int _waveGrowth = 2;

        [Tooltip("Répit entre deux vagues : de quoi souffler, pas de quoi se remettre.")]
        [SerializeField] private float _breathSeconds = 4f;

        [Header("Gardien")]
        [Tooltip("Ce qui entre quand les vagues sont passées. Éteint jusque-là.")]
        [SerializeField] private AdaptiveAlien _boss;

        private int _wavesDone;
        private float _nextWaveTime;
        private bool _isBossFight;
        private bool _isWaitingForWave;

        /// <summary>Vagues déjà repoussées.</summary>
        public int WavesDone => _wavesDone;

        public int WaveCount => _waveCount;

        /// <summary>
        /// Vagues qu'il reste à repousser avant le gardien, celle en cours comprise. C'est le seul
        /// chiffre que l'arène doive à l'équipe : elle n'a ni minuteur ni objectif à ramasser, et
        /// sans lui rien ne dit si l'on est au début d'une épreuve ou à la fin.
        /// </summary>
        public int WavesRemaining => Mathf.Max(0, _waveCount - _wavesDone);

        /// <summary>Assaillants encore debout dans la piste.</summary>
        public int EnemiesStanding => _spawner == null ? 0 : _spawner.AliveCount;

        /// <summary>Vrai pendant le répit qui sépare deux vagues.</summary>
        public bool IsBreathing => _isWaitingForWave;

        /// <summary>Vrai une fois le gardien entré.</summary>
        public bool IsBossFight => _isBossFight;

        protected override void OnLevelStarted()
        {
            if (_spawner == null)
            {
                Debug.LogWarning($"{nameof(ColosseumLevelController)} : aucun lâcher de vagues monté.");
                ReportFailure();
                return;
            }

            _wavesDone = 0;
            _isBossFight = false;
            _spawner.WaveCleared += OnWaveCleared;

            // Le gardien attend hors jeu : posé éveillé, il traverserait les cinq vagues avec
            // l'équipe et le dernier temps n'aurait plus rien à annoncer.
            if (_boss != null)
            {
                _boss.gameObject.SetActive(false);
                _boss.Defeated += OnBossDefeated;
            }

            ScheduleWave();
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            if (_spawner != null)
            {
                _spawner.WaveCleared -= OnWaveCleared;
                _spawner.Clear();
            }

            if (_boss != null)
            {
                _boss.Defeated -= OnBossDefeated;
            }
        }

        private void Update()
        {
            if (!IsRunning || !_isWaitingForWave || Time.time < _nextWaveTime)
            {
                return;
            }

            _isWaitingForWave = false;

            if (_wavesDone >= _waveCount)
            {
                BeginBossFight();
                return;
            }

            _spawner.SpawnWave(_firstWaveSize + _wavesDone * _waveGrowth);
        }

        /// <summary>
        /// Ouvre le dernier temps. Les points de vie du gardien suivent l'effectif, comme partout
        /// ailleurs, et se fixent à son entrée : c'est le moment où l'on sait combien d'équipiers
        /// sont encore debout pour l'accueillir.
        /// </summary>
        private void BeginBossFight()
        {
            _isBossFight = true;

            if (_boss == null)
            {
                // Une arène sans gardien se gagne aux vagues plutôt que de rester ouverte : mieux
                // vaut un niveau qui s'achève trop tôt qu'un niveau dont on ne sort pas.
                Debug.LogWarning($"{nameof(ColosseumLevelController)} : aucun gardien monté, l'arène se gagne aux vagues.");
                ReportSuccess();
                return;
            }

            _boss.gameObject.SetActive(true);
            _boss.ApplyTeamScaling();
        }

        private void OnWaveCleared()
        {
            if (!IsRunning || _isBossFight)
            {
                return;
            }

            _wavesDone++;
            ScheduleWave();
        }

        private void ScheduleWave()
        {
            _isWaitingForWave = true;
            _nextWaveTime = Time.time + _breathSeconds;
        }

        private void OnBossDefeated(AdaptiveAlien boss)
        {
            ReportSuccess();
        }
    }
}
