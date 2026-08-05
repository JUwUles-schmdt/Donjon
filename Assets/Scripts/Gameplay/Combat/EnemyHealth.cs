using System;
using Donjon.Core.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Combat
{
    /// <summary>
    /// Ce qu'un ennemi encaisse, quand il n'a rien de particulier à en faire.
    ///
    /// La pièce d'échecs et l'alien tiennent leurs points de vie eux-mêmes, parce qu'ils en font
    /// quelque chose : l'une se dédouble, l'autre s'endurcit contre ce qui le frappe. Tout le reste
    /// — chaloupes, pirates, tentacules — n'a besoin que de tomber quand la barre est vide, et ce
    /// composant leur évite d'écrire six fois le même compte à rebours.
    ///
    /// Ce qui meurt disparaît de la scène par défaut : un ennemi vaincu qui resterait planté là
    /// continuerait de bloquer les coups portés à ceux qui sont encore debout.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        [SerializeField] private float _maxHealth = 40f;

        [Tooltip("Éteint l'objet à sa chute. À décocher pour ce qui doit rester en scène après coup.")]
        [SerializeField] private bool _disableOnDefeat = true;

        private HealthPool _health;
        private bool _isDefeated;
        private bool _isScaled;

        /// <summary>Émis quand l'ennemi tombe, une seule fois.</summary>
        public event Action<EnemyHealth> Defeated;

        public bool IsAlive => !_isDefeated && Health.Current > 0f;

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

        /// <summary>Fixe les points de vie par code, pour ce qui naît en cours de niveau.</summary>
        public void SetMaxHealth(float maxHealth)
        {
            _maxHealth = maxHealth;
            _health = new HealthPool(maxHealth);
        }

        /// <summary>
        /// Majore les points de vie selon l'effectif de l'équipe. Réservée aux boss, et appelée au
        /// moment où le combat s'ouvre : l'effectif n'est sûr qu'une fois tout le monde arrivé.
        ///
        /// Sans effet au deuxième appel : un boss dont le combat reprendrait après une interruption
        /// verrait sinon ses points de vie majorés une fois de plus à chaque reprise.
        /// </summary>
        public void ApplyTeamScaling()
        {
            if (_isScaled)
            {
                return;
            }

            _isScaled = true;
            SetMaxHealth(_maxHealth * TeamScaling.HealthMultiplier);
        }

        public void TakeDamage(DamageInfo damage)
        {
            if (!IsAlive || damage.Amount <= 0f)
            {
                return;
            }

            Health.TakeDamage(damage.Amount);

            if (Health.Current > 0f)
            {
                return;
            }

            _isDefeated = true;
            Defeated?.Invoke(this);

            if (_disableOnDefeat)
            {
                gameObject.SetActive(false);
            }
        }
    }
}
