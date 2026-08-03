using System;
using UnityEngine;

namespace Donjon.Core.Combat
{
    /// <summary>
    /// Des points de vie, en C# pur : ni collision, ni scène, ni image. Sert aussi bien au joueur
    /// qu'aux ennemis des niveaux, et se teste sans lancer le jeu.
    /// </summary>
    public class HealthPool
    {
        private float _max;
        private float _current;

        public HealthPool(float max)
        {
            _max = Mathf.Max(0f, max);
            _current = _max;
        }

        public float Max => _max;

        public float Current => _current;

        public bool IsDepleted => _current <= 0f;

        /// <summary>Part de vie restante, entre 0 et 1. Vaut 0 quand le maximum est nul.</summary>
        public float Ratio => _max <= 0f ? 0f : _current / _max;

        /// <summary>Émis à chaque variation, avec la vie courante puis le maximum.</summary>
        public event Action<float, float> Changed;

        /// <summary>Émis au passage à zéro, une seule fois tant que la vie n'est pas remontée.</summary>
        public event Action Depleted;

        /// <summary>
        /// Retire des points de vie. Le total ne descend jamais sous zéro, quel que soit le montant.
        /// Rend ce qui a effectivement été retiré.
        /// </summary>
        public float TakeDamage(float amount)
        {
            if (amount <= 0f || IsDepleted)
            {
                return 0f;
            }

            float applied = Mathf.Min(amount, _current);
            _current -= applied;
            Changed?.Invoke(_current, _max);

            if (IsDepleted)
            {
                Depleted?.Invoke();
            }

            return applied;
        }

        /// <summary>Rend des points de vie, sans jamais dépasser le maximum.</summary>
        public float Heal(float amount)
        {
            if (amount <= 0f)
            {
                return 0f;
            }

            float applied = Mathf.Min(amount, _max - _current);

            if (applied <= 0f)
            {
                return 0f;
            }

            _current += applied;
            Changed?.Invoke(_current, _max);
            return applied;
        }

        /// <summary>
        /// Change le maximum en conservant la proportion de vie courante. Acheter un palier d'armure
        /// augmente donc le plafond sans offrir un soin gratuit.
        /// </summary>
        public void SetMax(float max)
        {
            float newMax = Mathf.Max(0f, max);

            if (Mathf.Approximately(newMax, _max))
            {
                return;
            }

            float ratio = Ratio;
            _max = newMax;
            _current = _max * ratio;
            Changed?.Invoke(_current, _max);
        }

        /// <summary>Remet la vie au maximum, sans toucher au plafond.</summary>
        public void Refill()
        {
            if (Mathf.Approximately(_current, _max))
            {
                return;
            }

            _current = _max;
            Changed?.Invoke(_current, _max);
        }

        /// <summary>Remet la vie à une fraction du maximum, ce dont se sert la relève d'un coéquipier.</summary>
        public void SetToRatio(float ratio)
        {
            _current = _max * Mathf.Clamp01(ratio);
            Changed?.Invoke(_current, _max);
        }
    }
}
