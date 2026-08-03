using System;
using System.Collections.Generic;
using Donjon.Core.Combat;
using Donjon.Core.Economy;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Alien
{
    /// <summary>
    /// L'ennemi propre au niveau Alien : il retient le type d'arme qui l'a frappé et devient plus
    /// résistant à ce type. Marteler avec une seule arme devient donc de moins en moins efficace,
    /// ce qui donne son intérêt à une équipe qui alterne épée, rapière et massue.
    /// </summary>
    public class AdaptiveAlien : MonoBehaviour, IDamageable
    {
        [Header("Résistance")]
        [SerializeField] private float _maxHealth = 400f;

        [Tooltip("Résistance gagnée à chaque coup encaissé d'un même type d'arme.")]
        [SerializeField, Range(0.01f, 0.5f)] private float _adaptationPerHit = 0.08f;

        [Tooltip("Résistance maximale à un type d'arme donné.")]
        [SerializeField, Range(0.1f, 0.95f)] private float _maxResistance = 0.8f;

        [Header("Riposte")]
        [SerializeField] private float _damagePerHit = 18f;
        [SerializeField] private float _secondsBetweenHits = 2.5f;
        [SerializeField] private float _range = 4f;

        private readonly Dictionary<WeaponType, float> _resistances = new Dictionary<WeaponType, float>();
        private HealthPool _health;
        private float _nextHitTime;

        /// <summary>Émis quand l'alien tombe.</summary>
        public event Action<AdaptiveAlien> Defeated;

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

        /// <summary>Résistance acquise contre un type d'arme, entre 0 et le plafond configuré.</summary>
        public float GetResistance(WeaponType weaponType)
        {
            return _resistances.TryGetValue(weaponType, out float resistance) ? resistance : 0f;
        }

        public void TakeDamage(DamageInfo damage)
        {
            if (!IsAlive || damage.Amount <= 0f)
            {
                return;
            }

            // Le type d'arme n'est pas transporté par le coup : il se lit sur son auteur, ce qui
            // évite d'alourdir le contrat de dégâts pour un seul niveau.
            WeaponType weaponType = ResolveWeaponType(damage.Source);
            float resistance = GetResistance(weaponType);

            Health.TakeDamage(damage.Amount * (1f - resistance));
            _resistances[weaponType] = Mathf.Min(_maxResistance, resistance + _adaptationPerHit);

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

        private static WeaponType ResolveWeaponType(GameObject source)
        {
            if (source == null)
            {
                return WeaponType.Epee;
            }

            PlayerWeapon weapon = source.GetComponentInParent<PlayerWeapon>();
            return weapon == null ? WeaponType.Epee : weapon.EquippedWeapon;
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
