using System;
using Donjon.Core.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Cleaning
{
    /// <summary>
    /// Une zone à nettoyer du niveau Ménage. Elle implémente le contrat de dégâts comme n'importe
    /// quel ennemi, mais ne riposte pas : ce niveau prouve qu'un thème peut n'avoir aucun danger actif.
    /// </summary>
    public class DustPile : MonoBehaviour, IDamageable
    {
        [SerializeField] private float _resistance = 20f;

        private float _remaining;
        private bool _isCleaned;

        /// <summary>Émis quand la zone est entièrement nettoyée.</summary>
        public event Action<DustPile> Cleaned;

        public bool IsAlive => !_isCleaned;

        private void Awake()
        {
            _remaining = _resistance;
        }

        public void TakeDamage(DamageInfo damage)
        {
            if (_isCleaned || damage.Amount <= 0f)
            {
                return;
            }

            _remaining -= damage.Amount;

            if (_remaining > 0f)
            {
                return;
            }

            _isCleaned = true;
            Cleaned?.Invoke(this);
            gameObject.SetActive(false);
        }
    }
}
