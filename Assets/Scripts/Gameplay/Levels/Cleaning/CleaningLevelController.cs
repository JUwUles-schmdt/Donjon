using System.Collections.Generic;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Cleaning
{
    /// <summary>
    /// Niveau du pool facile : nettoyer toutes les zones du château avant la fin du minuteur.
    /// Le plus simple des quatre, il sert de patron aux trois autres.
    /// </summary>
    public class CleaningLevelController : LevelController
    {
        [Header("Objectif")]
        [Tooltip("Temps accordé pour tout nettoyer, en secondes.")]
        [SerializeField] private float _timeLimitSeconds = 120f;

        private readonly List<DustPile> _piles = new List<DustPile>();
        private int _remaining;
        private float _timeLeft;

        /// <summary>Zones restant à nettoyer.</summary>
        public int Remaining => _remaining;

        public float TimeLeft => _timeLeft;

        protected override void OnLevelStarted()
        {
            _piles.Clear();
            _piles.AddRange(FindObjectsByType<DustPile>(FindObjectsSortMode.None));
            _remaining = _piles.Count;
            _timeLeft = _timeLimitSeconds;

            foreach (DustPile pile in _piles)
            {
                pile.Cleaned += OnPileCleaned;
            }

            if (_remaining == 0)
            {
                // Une scène sans zone à nettoyer est un défaut de montage, pas une victoire.
                Debug.LogWarning($"{nameof(CleaningLevelController)} : aucune zone à nettoyer dans la scène.");
                ReportFailure();
            }
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            foreach (DustPile pile in _piles)
            {
                if (pile != null)
                {
                    pile.Cleaned -= OnPileCleaned;
                }
            }
        }

        private void Update()
        {
            if (!IsRunning)
            {
                return;
            }

            _timeLeft -= Time.deltaTime;

            if (_timeLeft <= 0f)
            {
                ReportFailure();
            }
        }

        private void OnPileCleaned(DustPile pile)
        {
            _remaining--;

            if (_remaining <= 0)
            {
                ReportSuccess();
            }
        }
    }
}
