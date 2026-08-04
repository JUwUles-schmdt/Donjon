using System;
using System.Collections.Generic;
using Donjon.Core.Combat;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Alien
{
    /// <summary>
    /// L'ennemi propre au niveau Alien : il retient la façon dont on le frappe et s'endurcit
    /// contre elle. Marteler d'une seule manière devient donc de moins en moins efficace, ce qui
    /// donne son intérêt à une équipe qui alterne le tranchant, le perçant et le contondant.
    ///
    /// L'adaptation porte sur le type de dégâts et non sur l'arme : deux armes qui tranchent lui
    /// sont une seule et même menace, et il n'a rien à savoir de l'armurerie.
    /// </summary>
    public class AdaptiveAlien : MonoBehaviour, IDamageable
    {
        [Header("Résistance")]
        [SerializeField] private float _maxHealth = 400f;

        [Tooltip("Résistance gagnée à chaque coup encaissé de la même nature.")]
        [SerializeField, Range(0.001f, 0.5f)] private float _adaptationPerHit = 0.01f;

        [Tooltip("Résistance maximale à une nature de coup donnée.")]
        [SerializeField, Range(0.05f, 0.95f)] private float _maxResistance = 0.33f;

        [Header("Riposte")]
        [SerializeField] private float _damagePerHit = 18f;
        [SerializeField] private float _secondsBetweenHits = 2.5f;
        [SerializeField] private float _range = 4f;

        private readonly Dictionary<DamageType, float> _resistances = new Dictionary<DamageType, float>();
        private HealthPool _health;
        private float _nextHitTime;

        /// <summary>Émis quand l'alien tombe.</summary>
        public event Action<AdaptiveAlien> Defeated;

        /// <summary>
        /// La nature du dernier coup encaissé. C'est celle dont l'ATH montre l'adaptation :
        /// afficher les trois en même temps noierait la seule qui renseigne sur ce qu'on est en
        /// train de faire.
        /// </summary>
        public DamageType LastDamageType { get; private set; } = DamageType.Tranchant;

        /// <summary>Plafond de résistance, dont l'ATH tire l'échelle de sa jauge d'adaptation.</summary>
        public float MaxResistance => _maxResistance;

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

        /// <summary>Résistance acquise contre une nature de coup, entre 0 et le plafond configuré.</summary>
        public float GetResistance(DamageType damageType)
        {
            return _resistances.TryGetValue(damageType, out float resistance) ? resistance : 0f;
        }

        public void TakeDamage(DamageInfo damage)
        {
            if (!IsAlive || damage.Amount <= 0f)
            {
                return;
            }

            LastDamageType = damage.Type;
            float resistance = GetResistance(damage.Type);

            // La résistance s'applique au coup qui la fait monter, pas au suivant : le premier
            // coup d'une nature encore inconnue passe donc en entier.
            Health.TakeDamage(damage.Amount * (1f - resistance));
            _resistances[damage.Type] = Mathf.Min(_maxResistance, resistance + _adaptationPerHit);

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
