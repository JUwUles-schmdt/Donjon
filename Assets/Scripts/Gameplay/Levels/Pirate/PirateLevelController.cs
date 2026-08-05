using System.Collections.Generic;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Niveau du pool moyen : rallier la zone d'arrivée en mer avant que la coque ne cède, puis
    /// abattre ce qui la garde.
    ///
    /// Il porte sa propre condition d'échec, distincte de la mise à terre de l'équipe, qui reste
    /// gérée par le contrat commun : la coque cède, et la traversée est perdue même si tout le monde
    /// est debout.
    ///
    /// Arriver ne gagne plus rien par soi-même. Un niveau qui s'achevait au moment où le navire
    /// entrait dans un cercle récompensait la route et rien d'autre ; l'équipe qui avait tenu la
    /// barre sans jamais servir le canon finissait comme celle qui avait coulé toutes ses
    /// poursuivantes. Le gardien de l'arrivée est ce qui départage les deux.
    /// </summary>
    public class PirateLevelController : LevelController
    {
        [Header("Bateau")]
        [SerializeField] private Transform _ship;
        [SerializeField] private float _hullPoints = 100f;

        [Header("Arrivée")]
        [SerializeField] private Transform _finishZone;
        [SerializeField] private float _finishRadius = 5f;

        [Header("Gardiens")]
        [Tooltip("Les gardiens possibles de l'arrivée. Un seul est réveillé, tiré au sort.")]
        [SerializeField] private List<PirateBoss> _bosses = new List<PirateBoss>();

        private float _hullLeft;
        private PirateBoss _boss;

        public float HullLeft => _hullLeft;

        public float HullRatio => _hullPoints <= 0f ? 0f : Mathf.Clamp01(_hullLeft / _hullPoints);

        /// <summary>Le gardien en cours, ou null tant que le navire n'est pas arrivé.</summary>
        public PirateBoss Boss => _boss;

        /// <summary>Vrai une fois l'arrivée atteinte, pendant que le gardien tient encore.</summary>
        public bool IsBossFight => _boss != null && _boss.IsFighting;

        protected override void OnLevelStarted()
        {
            _hullLeft = _hullPoints;
            _boss = null;

            if (_ship == null || _finishZone == null)
            {
                Debug.LogWarning($"{nameof(PirateLevelController)} : bateau ou zone d'arrivée non assigné.");
            }

            // Les trois gardiens dorment jusqu'au tirage : monté éveillé, celui du fond de carte
            // canonnerait le navire depuis le départ.
            foreach (PirateBoss boss in _bosses)
            {
                if (boss != null)
                {
                    boss.gameObject.SetActive(false);
                }
            }
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            if (_boss != null)
            {
                _boss.Defeated -= OnBossDefeated;
            }
        }

        /// <summary>Retire des points de structure au bateau. Appelé par les ennemis du niveau.</summary>
        public void DamageHull(float amount)
        {
            if (!IsRunning || amount <= 0f)
            {
                return;
            }

            _hullLeft = Mathf.Max(0f, _hullLeft - amount);

            if (_hullLeft <= 0f)
            {
                ReportFailure();
            }
        }

        private void Update()
        {
            if (!IsRunning || _ship == null || _finishZone == null)
            {
                return;
            }

            // Le gardien réveillé, la zone d'arrivée n'a plus rien à dire : c'est sa chute qui
            // termine le niveau, et repasser dans le cercle ne doit pas le gagner à sa place.
            if (_boss != null)
            {
                return;
            }

            if (Vector3.Distance(_ship.position, _finishZone.position) <= _finishRadius)
            {
                BeginBossFight();
            }
        }

        /// <summary>
        /// Réveille un gardien au hasard. Au hasard et non selon la difficulté ou l'ordre : les
        /// trois se combattent de trois façons différentes, et savoir lequel attend enlèverait à
        /// l'équipe la seule raison qu'elle a d'arriver prête à tout.
        /// </summary>
        private void BeginBossFight()
        {
            PirateBoss chosen = PickBoss();

            if (chosen == null)
            {
                // Une arrivée sans gardien reste une arrivée : le niveau se gagne comme avant
                // plutôt que de rester en course indéfiniment sur un défaut de montage.
                Debug.LogWarning($"{nameof(PirateLevelController)} : aucun gardien monté à l'arrivée.");
                ReportSuccess();
                return;
            }

            _boss = chosen;
            _boss.Defeated += OnBossDefeated;
            _boss.BeginFight(this, _ship == null ? null : _ship.GetComponent<ShipController>());
        }

        private PirateBoss PickBoss()
        {
            List<PirateBoss> candidates = new List<PirateBoss>();

            foreach (PirateBoss boss in _bosses)
            {
                if (boss != null)
                {
                    candidates.Add(boss);
                }
            }

            return candidates.Count == 0 ? null : candidates[Random.Range(0, candidates.Count)];
        }

        private void OnBossDefeated(PirateBoss boss)
        {
            ReportSuccess();
        }
    }
}
