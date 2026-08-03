using Donjon.Core.Flow;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Niveau du pool moyen : rallier la zone d'arrivée en mer avant que la coque ne cède.
    /// Il prouve qu'un niveau peut porter sa propre condition d'échec, distincte de la mise à
    /// terre de l'équipe, qui reste gérée par le contrat commun.
    /// </summary>
    public class PirateLevelController : LevelController
    {
        [Header("Bateau")]
        [SerializeField] private Transform _ship;
        [SerializeField] private float _hullPoints = 100f;

        [Header("Arrivée")]
        [SerializeField] private Transform _finishZone;
        [SerializeField] private float _finishRadius = 5f;

        private float _hullLeft;

        public float HullLeft => _hullLeft;

        protected override void OnLevelStarted()
        {
            _hullLeft = _hullPoints;

            if (_ship == null || _finishZone == null)
            {
                Debug.LogWarning($"{nameof(PirateLevelController)} : bateau ou zone d'arrivée non assigné.");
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

            if (Vector3.Distance(_ship.position, _finishZone.position) <= _finishRadius)
            {
                ReportSuccess();
            }
        }
    }
}
