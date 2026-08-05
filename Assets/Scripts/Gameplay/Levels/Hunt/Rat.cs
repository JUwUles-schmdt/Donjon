using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Hunt
{
    /// <summary>
    /// Un rat de cave : il détale dès qu'on l'approche, et ne rend jamais un coup.
    ///
    /// C'est le premier ennemi du jeu qui s'éloigne au lieu de venir. Tout le reste du bestiaire
    /// marche vers l'équipe, ce qui laissait le choix de l'arme sans conséquence : à portée de
    /// n'importe laquelle, la seule différence était le temps que la cible mettait à tomber. Une
    /// bête qui fuit inverse la question — il faut la rattraper avant de la frapper, et une massue
    /// qui frappe une fois toutes les deux secondes ne rattrape rien.
    ///
    /// Il ne mord pas. Un niveau facile doit pouvoir se rater par maladresse et non par usure, et
    /// des rats qui grignoteraient l'équipe pendant qu'elle court après eux ajouteraient une
    /// difficulté qui n'est pas celle qu'on veut poser.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class Rat : MonoBehaviour
    {
        [Header("Fuite")]
        [Tooltip("Distance à laquelle il détecte une menace et détale.")]
        [SerializeField] private float _fleeRadius = 7f;

        [SerializeField] private float _fleeSpeed = 6.5f;

        [Tooltip("Allure de trottinement quand personne ne l'approche.")]
        [SerializeField] private float _wanderSpeed = 1.8f;

        [Tooltip("Temps entre deux changements de direction quand il trottine.")]
        [SerializeField] private float _wanderSeconds = 1.6f;

        [Header("Territoire")]
        [Tooltip("Distance maximale à laquelle il s'écarte de son point de départ.")]
        [SerializeField] private float _roamRadius = 12f;

        [Tooltip("Largeur du rat, dont il tient compte pour ne pas entrer dans un mur.")]
        [SerializeField] private float _bodyRadius = 0.4f;

        /// <summary>
        /// Le tampon du coup de sonde, partagé par tous les rats : ils s'en servent chacun leur
        /// tour dans la même image, et un tableau par bête serait autant d'allocations pour rien.
        /// </summary>
        private static readonly RaycastHit[] s_probe = new RaycastHit[8];

        private EnemyHealth _health;
        private Vector3 _anchor;
        private Vector3 _wanderDirection;
        private float _nextWanderTime;

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();

            // Le point d'ancrage est celui où il entre en jeu : le déplacement se fait au transform,
            // qui ne teste aucune collision, et sans lui un rat effrayé traverserait le mur de la
            // cave pour aller trottiner dans le vide.
            _anchor = transform.position;
            PickWanderDirection();
        }

        private void Update()
        {
            if (_health == null || !_health.IsAlive)
            {
                return;
            }

            PlayerHealth menace = FindNearestPlayer();
            Vector3 direction;
            float speed;

            if (menace != null && FlatDistanceTo(menace.transform.position) <= _fleeRadius)
            {
                // Il fuit à l'opposé de ce qui l'approche, et non vers un abri : un rat qui
                // choisirait un refuge finirait par s'y entasser avec les autres, et la chasse se
                // gagnerait en attendant au bon endroit.
                direction = -FlatDirectionTo(menace.transform.position);
                speed = _fleeSpeed;
            }
            else
            {
                if (Time.time >= _nextWanderTime)
                {
                    PickWanderDirection();
                }

                direction = _wanderDirection;
                speed = _wanderSpeed;
            }

            Move(direction, speed);
        }

        /// <summary>
        /// Avance, sans quitter son territoire. Contre le bord, il longe au lieu de s'arrêter net :
        /// un rat coincé dans un coin serait une cible immobile, ce qui retirerait au niveau la
        /// seule chose qu'il demande.
        /// </summary>
        private void Move(Vector3 direction, float speed)
        {
            if (direction == Vector3.zero)
            {
                return;
            }

            float step = speed * Time.deltaTime;

            // Un mur devant, et il ne va pas plus loin : le déplacement se fait au transform, qui
            // ne teste aucune collision — sans ce coup de sonde, un rat effrayé traversait le mur
            // de la cave et allait trottiner dans le vide, hors d'atteinte.
            if (IsBlocked(direction, step))
            {
                PickWanderDirection();
                return;
            }

            Vector3 candidate = transform.position + direction * step;
            Vector3 fromAnchor = candidate - _anchor;
            fromAnchor.y = 0f;

            if (fromAnchor.magnitude > _roamRadius)
            {
                // Ramené dans le cercle, puis relancé le long de son bord.
                candidate = _anchor + fromAnchor.normalized * _roamRadius;
                _wanderDirection = Vector3.Cross(fromAnchor.normalized, Vector3.up);
                _nextWanderTime = Time.time + _wanderSeconds;
            }

            transform.position = new Vector3(candidate.x, transform.position.y, candidate.z);
            transform.rotation = Quaternion.LookRotation(direction);
        }

        /// <summary>
        /// Vrai quand quelque chose de solide barre le pas suivant.
        ///
        /// Les joueurs et les autres rats ne comptent pas : sans cela, une bête acculée par
        /// l'équipe se croirait bloquée de tous les côtés et s'arrêterait net, ce qui en ferait
        /// une cible immobile au moment précis où elle devrait détaler. Ne barrent la route que
        /// les murs, les piliers et le décor.
        /// </summary>
        private bool IsBlocked(Vector3 direction, float step)
        {
            // Le rayon part à hauteur de corps et non des pieds : au ras du sol il rencontrerait
            // le plancher au premier faux plat.
            Vector3 origin = transform.position + Vector3.up * 0.3f;
            int count = Physics.RaycastNonAlloc(origin, direction, s_probe, step + _bodyRadius, ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider hit = s_probe[i].collider;

                if (hit == null || hit.transform.IsChildOf(transform))
                {
                    continue;
                }

                if (hit.GetComponentInParent<PlayerHealth>() != null || hit.GetComponentInParent<Rat>() != null)
                {
                    continue;
                }

                return true;
            }

            return false;
        }

        private void PickWanderDirection()
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            _wanderDirection = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            _nextWanderTime = Time.time + _wanderSeconds;
        }

        private PlayerHealth FindNearestPlayer()
        {
            PlayerHealth nearest = null;
            float best = float.MaxValue;

            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player == null || player.IsDowned)
                {
                    continue;
                }

                float distance = FlatDistanceTo(player.transform.position);

                if (distance < best)
                {
                    best = distance;
                    nearest = player;
                }
            }

            return nearest;
        }

        private Vector3 FlatDirectionTo(Vector3 destination)
        {
            Vector3 delta = destination - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= 0.0001f ? Vector3.zero : delta.normalized;
        }

        private float FlatDistanceTo(Vector3 position)
        {
            Vector3 delta = position - transform.position;
            delta.y = 0f;
            return delta.magnitude;
        }
    }
}
