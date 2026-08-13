using UnityEngine;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// Relever un coéquipier à terre en restant à son contact. C'est ce qui donne son sens à la
    /// coopération : sans coéquipier debout, tomber vaut échec du niveau.
    ///
    /// <b>La jauge court chez celui qui relève, la relève se prononce chez l'hôte.</b> Le partage
    /// n'est pas arbitraire : une jauge qui attendrait le tour du réseau pour avancer ne se
    /// sentirait pas, et un joueur lâcherait le contact en croyant qu'il ne se passe rien. Elle
    /// avance donc sur place, et ce qui part au bout est une demande — l'hôte vérifie la portée
    /// avant de remettre debout, parce que rien de ce qui se compte chez un client ne fait foi.
    ///
    /// Elle ne compte que sur l'avatar qu'on pilote. Les copies des coéquipiers vivent sur cette
    /// machine et joueraient chacune leur propre décompte : quatre relèves pour un seul geste, et
    /// trois d'entre elles décidées par une machine qui n'a rien vu.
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
            // Rien ne se compte sur la copie d'un coéquipier : elle n'est ici que pour être vue.
            // Hors ligne, IsOwned rend vrai et le décompte se joue comme avant.
            if (!_health.IsOwned || _health.IsDowned)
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
                // Une demande, et non la relève elle-même : chez l'hôte elle est appliquée sur
                // place, chez un client elle part et c'est l'état redit qui remettra le coéquipier
                // debout sur les deux écrans à la fois.
                _target.RequestRevive();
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
