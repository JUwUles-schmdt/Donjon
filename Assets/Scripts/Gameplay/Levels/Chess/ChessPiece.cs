using System;
using Donjon.Core.Combat;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Chess
{
    /// <summary>
    /// L'ennemi propre au niveau Échecs. Pion, fou puis cavalier ne diffèrent que par leurs
    /// points de vie et leurs dégâts, ce qui suffit à rendre chaque salle plus dure que la précédente.
    /// </summary>
    public class ChessPiece : MonoBehaviour, IDamageable
    {
        [Header("Résistance")]
        [SerializeField] private float _maxHealth = 60f;

        [Header("Riposte")]
        [SerializeField] private float _damagePerHit = 12f;
        [SerializeField] private float _secondsBetweenHits = 2f;
        [SerializeField] private float _range = 3f;

        private HealthPool _health;
        private float _nextHitTime;

        /// <summary>Émis quand la pièce tombe.</summary>
        public event Action<ChessPiece> Defeated;

        public bool IsAlive => Health.Current > 0f;

        public HealthPool Health
        {
            get
            {
                if (_health == null)
                {
                    _health = new HealthPool(_maxHealth);
                }

                return _health;
            }
        }

        public void TakeDamage(DamageInfo damage)
        {
            if (!IsAlive)
            {
                return;
            }

            Health.TakeDamage(damage.Amount);

            if (IsAlive)
            {
                return;
            }

            Defeated?.Invoke(this);
            gameObject.SetActive(false);
        }

        private void Update()
        {
            if (!IsAlive || Time.time < _nextHitTime)
            {
                return;
            }

            PlayerHealth victim = FindPlayerInRange();

            if (victim == null)
            {
                return;
            }

            _nextHitTime = Time.time + _secondsBetweenHits;
            victim.TakeDamage(new DamageInfo(_damagePerHit, gameObject, false));
        }

        private PlayerHealth FindPlayerInRange()
        {
            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player == null || player.IsDowned)
                {
                    continue;
                }

                if (Vector3.Distance(transform.position, player.transform.position) <= _range)
                {
                    return player;
                }
            }

            return null;
        }
    }
}
