using System;
using System.Collections.Generic;
using Donjon.Core.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Alien
{
    /// <summary>
    /// Ce que l'alien encaisse : ses points de vie, et la façon dont il s'endurcit contre la
    /// manière dont on le frappe. Marteler d'une seule manière devient de moins en moins efficace,
    /// ce qui donne son intérêt à une équipe qui alterne le tranchant, le perçant et le contondant.
    ///
    /// L'adaptation porte sur le type de dégâts et non sur l'arme : deux armes qui tranchent lui
    /// sont une seule et même menace, et il n'a rien à savoir de l'armurerie.
    ///
    /// Sa conduite au combat est ailleurs, dans <see cref="AlienBossPattern"/> : ce qu'il subit et
    /// ce qu'il entreprend sont deux sujets, et les mêler donnerait un fichier qu'on ne relit plus.
    /// </summary>
    public class AdaptiveAlien : MonoBehaviour, IDamageable
    {
        [Header("Résistance")]
        [SerializeField] private float _maxHealth = 400f;

        [Tooltip("Résistance gagnée à chaque coup encaissé de la même nature.")]
        [SerializeField, Range(0.001f, 0.5f)] private float _adaptationPerHit = 0.01f;

        [Tooltip("Résistance maximale à une nature de coup donnée.")]
        [SerializeField, Range(0.05f, 0.95f)] private float _maxResistance = 0.33f;

        [Header("Mue")]
        [Tooltip("Multiplicateur de dégâts pendant que l'alien mue, carapace ouverte.")]
        [SerializeField, Range(1f, 5f)] private float _vulnerableMultiplier = 2f;

        private readonly Dictionary<DamageType, float> _resistances = new Dictionary<DamageType, float>();
        private HealthPool _health;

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

        /// <summary>Vrai pendant la mue : la carapace est ouverte et les coups portent double.</summary>
        public bool IsVulnerable { get; private set; }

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

        /// <summary>
        /// Ouvre ou referme la carapace. La mue est le moment où l'équipe est récompensée d'avoir
        /// poussé jusqu'à la phase suivante, et c'est là qu'il faut frapper fort.
        /// </summary>
        public void SetVulnerable(bool vulnerable)
        {
            IsVulnerable = vulnerable;
        }

        /// <summary>
        /// Efface tout ce que l'alien avait appris. Appelé à chaque mue : le combat repart sur des
        /// bases neuves, et une équipe qui avait épuisé une nature de coup peut y revenir.
        /// </summary>
        public void ResetAdaptation()
        {
            _resistances.Clear();
        }

        public void TakeDamage(DamageInfo damage)
        {
            if (!IsAlive || damage.Amount <= 0f)
            {
                return;
            }

            LastDamageType = damage.Type;
            float resistance = GetResistance(damage.Type);
            float multiplier = IsVulnerable ? _vulnerableMultiplier : 1f;

            // La résistance s'applique au coup qui la fait monter, pas au suivant : le premier
            // coup d'une nature encore inconnue passe donc en entier.
            Health.TakeDamage(damage.Amount * (1f - resistance) * multiplier);
            _resistances[damage.Type] = Mathf.Min(_maxResistance, resistance + _adaptationPerHit);

            if (IsAlive)
            {
                return;
            }

            Defeated?.Invoke(this);
            gameObject.SetActive(false);
        }
    }
}
