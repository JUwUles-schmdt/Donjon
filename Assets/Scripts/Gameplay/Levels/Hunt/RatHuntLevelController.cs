using System.Collections.Generic;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using Donjon.Gameplay.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Hunt
{
    /// <summary>
    /// Niveau du pool facile : vider la cave de ses rats avant la fin du minuteur.
    ///
    /// Il se joue comme le ménage — un compte à faire tomber à zéro, un temps pour le faire — mais
    /// il ne se gagne pas de la même façon. Une tache de poussière attend qu'on vienne la balayer ;
    /// un rat s'en va. Le minuteur n'y punit donc pas la lenteur mais la mauvaise arme et la
    /// mauvaise approche, ce qui en fait le premier niveau où le choix de l'armurerie se paie.
    /// </summary>
    public class RatHuntLevelController : LevelController
    {
        [Header("Objectif")]
        [Tooltip("Temps accordé pour vider la cave, en secondes.")]
        [SerializeField] private float _timeLimitSeconds = 150f;

        private readonly List<EnemyHealth> _rats = new List<EnemyHealth>();
        private int _remaining;
        private float _timeLeft;

        /// <summary>Rats restant à attraper.</summary>
        public int Remaining => _remaining;

        public float TimeLeft => _timeLeft;

        protected override void OnLevelStarted()
        {
            _rats.Clear();
            _timeLeft = _timeLimitSeconds;

            // Les rats sont recensés par ce qu'ils portent et non par leur composant de conduite :
            // c'est leur barre de vie qui annonce leur chute, et c'est elle qu'il faut écouter.
            foreach (Rat rat in FindObjectsByType<Rat>(FindObjectsSortMode.None))
            {
                EnemyHealth health = rat.GetComponent<EnemyHealth>();

                if (health == null)
                {
                    continue;
                }

                _rats.Add(health);
                health.Defeated += OnRatCaught;
            }

            _remaining = _rats.Count;

            if (_remaining == 0)
            {
                // Une cave sans rat est un défaut de montage, pas une victoire.
                Debug.LogWarning($"{nameof(RatHuntLevelController)} : aucun rat dans la scène.");
                ReportFailure();
            }
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            foreach (EnemyHealth rat in _rats)
            {
                if (rat != null)
                {
                    rat.Defeated -= OnRatCaught;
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

        private void OnRatCaught(EnemyHealth rat)
        {
            _remaining--;

            if (_remaining <= 0)
            {
                ReportSuccess();
            }
        }
    }
}
