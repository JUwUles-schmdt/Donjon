using Donjon.Core.Net;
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
    ///
    /// En partie, il ne détale que chez l'hôte. Ce n'est pas une question de latence mais de
    /// divergence : la fuite se calcule à partir du joueur le plus proche, et deux machines ne
    /// désignent pas le même — chacune verrait donc son rat partir dans une autre direction, et
    /// l'écart grandirait à chaque image. Ailleurs, sa pose arrive par la réplication de sa
    /// transformation, interpolée, et c'est exactement ce qu'on veut voir d'une bête qui court.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class Rat : MonoBehaviour, ISimulatedBrain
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

        private EnemyHealth _health;
        private NetworkedEnemy _enemy;
        private Vector3 _anchor;
        private Vector3 _wanderDirection;
        private float _nextWanderTime;

        /// <summary>
        /// Le temps écoulé pour ce rat depuis son éveil, accumulé pas de simulation après pas de
        /// simulation. C'est de ce compteur, et non de <c>Time.time</c>, que dépendent ses délais :
        /// <c>Time.time</c> ne bouge pas entre deux pas rejoués dans la même image de rattrapage, et
        /// un délai qui s'y fierait tournerait à la mauvaise cadence dès que le simulateur rattrape
        /// un retard.
        /// </summary>
        private float _simulatedTime;

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            _enemy = GetComponent<NetworkedEnemy>();

            // Le point d'ancrage est celui où il entre en jeu : le déplacement se fait au transform,
            // qui ne teste aucune collision, et sans lui un rat effrayé traverserait le mur de la
            // cave pour aller trottiner dans le vide.
            _anchor = transform.position;
            PickWanderDirection();
        }

        /// <summary>
        /// Le pas de la conduite, joué par <see cref="SimulationPump"/> — au tick réseau en partie,
        /// à l'image hors ligne. Le rat ne sait pas lequel des deux le fait avancer.
        /// </summary>
        public void Simulate(float delta)
        {
            if (!NetworkedEnemy.Simulates(_enemy) || _health == null || !_health.IsAlive)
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
                if (_simulatedTime >= _nextWanderTime)
                {
                    PickWanderDirection();
                }

                direction = _wanderDirection;
                speed = _wanderSpeed;
            }

            Move(direction, speed, delta);
            _simulatedTime += delta;
        }

        /// <summary>
        /// Avance, sans quitter son territoire. Contre le bord, il longe au lieu de s'arrêter net :
        /// un rat coincé dans un coin serait une cible immobile, ce qui retirerait au niveau la
        /// seule chose qu'il demande.
        /// </summary>
        private void Move(Vector3 direction, float speed, float delta)
        {
            if (direction == Vector3.zero)
            {
                return;
            }

            float step = speed * delta;

            // Un mur devant, et il ne va pas plus loin : le déplacement se fait au transform, qui
            // ne teste aucune collision — sans ce coup de sonde, un rat effrayé traversait le mur
            // de la cave et allait trottiner dans le vide, hors d'atteinte.
            if (ObstacleProbe.IsBlocked(transform, direction, step, _bodyRadius))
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
                _nextWanderTime = _simulatedTime + _wanderSeconds;
            }

            transform.position = new Vector3(candidate.x, transform.position.y, candidate.z);
            transform.rotation = Quaternion.LookRotation(direction);
        }

        private void PickWanderDirection()
        {
            float angle = Random.Range(0f, 360f) * Mathf.Deg2Rad;
            _wanderDirection = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
            _nextWanderTime = _simulatedTime + _wanderSeconds;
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
