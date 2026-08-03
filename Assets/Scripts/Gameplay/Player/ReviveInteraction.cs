using UnityEngine;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// Relever un coéquipier à terre en restant à son contact. C'est ce qui donne son sens à la
    /// coopération : sans coéquipier debout, tomber vaut échec du niveau.
    /// </summary>
    [RequireComponent(typeof(PlayerHealth))]
    public class ReviveInteraction : MonoBehaviour
    {
        [Header("Relève")]
        [Tooltip("Distance à laquelle un coéquipier à terre peut être relevé.")]
        [SerializeField] private float _reviveRadius = 2f;

        [Tooltip("Durée de contact nécessaire pour remettre un coéquipier debout.")]
        [SerializeField] private float _reviveSeconds = 3f;

        private PlayerHealth _health;
        private PlayerHealth _target;
        private float _elapsed;

        /// <summary>Le coéquipier en cours de relève, ou null quand aucune relève n'est engagée.</summary>
        public PlayerHealth Target => _target;

        /// <summary>Avancement de la relève en cours, entre 0 et 1.</summary>
        public float Progress => _reviveSeconds <= 0f ? 0f : Mathf.Clamp01(_elapsed / _reviveSeconds);

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        /// <summary>
        /// Fait avancer la relève. Extrait de <see cref="Update"/> pour rester pilotable pas à pas.
        /// </summary>
        public void Tick(float deltaTime)
        {
            if (_health.IsDowned)
            {
                Cancel();
                return;
            }

            PlayerHealth nearest = FindNearestDownedTeammate();

            if (nearest == null)
            {
                Cancel();
                return;
            }

            // Changer de cible repart de zéro : la relève ne se cumule pas d'un coéquipier à l'autre.
            if (nearest != _target)
            {
                _target = nearest;
                _elapsed = 0f;
            }

            _elapsed += deltaTime;

            if (_elapsed >= _reviveSeconds)
            {
                _target.Revive();
                Cancel();
            }
        }

        private void Cancel()
        {
            _target = null;
            _elapsed = 0f;
        }

        private PlayerHealth FindNearestDownedTeammate()
        {
            PlayerHealth nearest = null;
            float nearestDistance = float.MaxValue;

            foreach (PlayerHealth candidate in PlayerHealth.ActivePlayers)
            {
                if (candidate == _health || !candidate.IsDowned)
                {
                    continue;
                }

                float distance = Vector3.Distance(transform.position, candidate.transform.position);

                if (distance <= _reviveRadius && distance < nearestDistance)
                {
                    nearest = candidate;
                    nearestDistance = distance;
                }
            }

            return nearest;
        }
    }
}
