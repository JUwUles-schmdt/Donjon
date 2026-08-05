using System;
using Donjon.Core.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Cleaning
{
    /// <summary>
    /// Une tache à nettoyer du niveau Ménage. Elle implémente le contrat de dégâts comme n'importe
    /// quel ennemi, mais ne riposte pas : ce niveau prouve qu'un thème peut n'avoir aucun danger actif.
    ///
    /// Elle s'efface à mesure qu'on la balaie, en rétrécissant vers son centre. C'est le seul retour
    /// qu'a le joueur : une tache qui garderait sa taille jusqu'à disparaître d'un coup ne dirait
    /// jamais s'il reste un coup de balai à donner ou dix, et balayer se jouerait les yeux fermés.
    /// </summary>
    public class DustPile : MonoBehaviour, IDamageable
    {
        [SerializeField] private float _resistance = 20f;

        [Tooltip("Part de la tache qui subsiste au dernier coup de balai, avant qu'elle ne parte.")]
        [SerializeField, Range(0.05f, 1f)] private float _minimumScale = 0.25f;

        private float _remaining;
        private bool _isCleaned;
        private Vector3 _fullScale;
        private bool _isReady;

        /// <summary>Émis quand la zone est entièrement nettoyée.</summary>
        public event Action<DustPile> Cleaned;

        public bool IsAlive => !_isCleaned;

        /// <summary>Ce qu'il reste à balayer, de 1 à 0.</summary>
        public float Ratio => _resistance <= 0f ? 0f : Mathf.Clamp01(_remaining / _resistance);

        private void Awake()
        {
            EnsureReady();
        }

        /// <summary>
        /// Prépare la tache. Appelée depuis <see cref="Awake"/> et depuis le premier coup reçu :
        /// Unity n'appelle pas <see cref="Awake"/> hors mode Play, et l'échelle de départ doit être
        /// relevée avant d'être réduite, sous peine de rétrécir depuis une taille déjà rétrécie.
        /// </summary>
        private void EnsureReady()
        {
            if (_isReady)
            {
                return;
            }

            _isReady = true;
            _remaining = _resistance;
            _fullScale = transform.localScale;
        }

        public void TakeDamage(DamageInfo damage)
        {
            if (_isCleaned || damage.Amount <= 0f)
            {
                return;
            }

            EnsureReady();
            _remaining -= damage.Amount;

            if (_remaining > 0f)
            {
                Shrink();
                return;
            }

            _isCleaned = true;
            Cleaned?.Invoke(this);
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Resserre la tache sans l'aplatir davantage : seules ses deux dimensions au sol reculent.
        /// Réduire aussi son épaisseur la ferait s'enfoncer dans le plancher plutôt que s'effacer.
        /// </summary>
        private void Shrink()
        {
            float scale = Mathf.Lerp(_minimumScale, 1f, Ratio);
            transform.localScale = new Vector3(_fullScale.x * scale, _fullScale.y, _fullScale.z * scale);
        }
    }
}
