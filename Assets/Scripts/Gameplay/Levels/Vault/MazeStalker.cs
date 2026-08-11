using Donjon.Core.Combat;
using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Vault
{
    /// <summary>
    /// La conduite d'un géant du dédale : il arpente les couloirs, et charge ce qu'il aperçoit.
    ///
    /// Il marchait jusqu'ici droit sur le joueur le plus proche, comme les brigands d'un pont de
    /// navire. En terrain découvert cela suffit ; dans un dédale, cela donnait une bête collée à un
    /// mur qui poussait dessus pour rejoindre quelqu'un qui se trouvait deux couloirs plus loin —
    /// jamais un adversaire, tout au plus un décor qui frémit.
    ///
    /// Il se déplace donc de case en case, et choisit sa direction à chaque centre. Il ne connaît
    /// pourtant rien du plan : il tâte les quatre côtés d'un coup de sonde et retient ceux qui sont
    /// ouverts. C'est ce qui lui permet de vivre dans un dédale creusé après lui, tiré différemment
    /// à chaque visite — et de fonctionner tel quel dans n'importe quel couloir d'un autre niveau.
    ///
    /// Il ne fait jamais demi-tour tant qu'il a le choix. Une bête qui repart en arrière au moindre
    /// carrefour fait du surplace, et l'équipe qui la fuit la retrouve derrière elle sans savoir
    /// pourquoi ; celle-ci s'enfonce, ce qui la rend prévisible sur le moment et imprévisible à
    /// l'échelle du niveau.
    ///
    /// Sa ronde n'a lieu que chez l'hôte, et c'est ici que cela compte plus qu'ailleurs : son
    /// couloir se choisit à la note la plus haute d'un tirage, si bien que deux machines qui
    /// décideraient chacune de leur côté le feraient tourner à gauche chez l'une et à droite chez
    /// l'autre dès le premier carrefour — sans rattrapage possible, un dédale n'ayant qu'un chemin
    /// entre deux points. Ailleurs, sa pose arrive par la réplication de sa transformation, et une
    /// équipe qui le fuit fuit bien la même masse au même tournant.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class MazeStalker : MonoBehaviour, ISimulatedBrain
    {
        /// <summary>Ce que le géant est en train de faire.</summary>
        public enum Action
        {
            Ronde,
            Poursuite,
            AnnonceFrappe
        }

        [Header("Dédale")]
        [Tooltip("Côté d'une case. C'est le pas que fait le géant d'un centre au suivant.")]
        [SerializeField] private float _cellSize = 6f;

        [Header("Marche")]
        [SerializeField] private float _patrolSpeed = 2.2f;
        [SerializeField] private float _chaseSpeed = 3.4f;

        [Tooltip("Largeur du corps, dont il s'écarte des murs.")]
        [SerializeField] private float _bodyRadius = 1.4f;

        [Header("Vue")]
        [Tooltip("Distance à laquelle il repère un joueur, s'il n'a pas de mur devant lui.")]
        [SerializeField] private float _sightRange = 22f;

        [Tooltip("Temps pendant lequel il continue vers le dernier endroit vu après l'avoir perdu.")]
        [SerializeField] private float _memorySeconds = 3f;

        [Header("Coup")]
        [SerializeField] private float _damagePerHit = 22f;
        [SerializeField] private float _secondsBetweenHits = 2.2f;
        [SerializeField] private float _range = 3.6f;
        [SerializeField] private float _telegraphSeconds = 0.8f;

        private static readonly Vector3[] s_directions =
        {
            Vector3.forward,
            Vector3.back,
            Vector3.right,
            Vector3.left
        };

        private EnemyHealth _health;
        private EnemyTelegraph _telegraph;
        private NetworkedEnemy _enemy;

        /// <summary>Ce qu'on a annoncé de sa posture, pour ne reparler qu'à ses changements.</summary>
        private Action _announcedAction = Action.Ronde;

        private Action _action = Action.Ronde;
        private Vector3 _heading = Vector3.forward;
        private Vector3 _waypoint;
        private Vector3 _lastSeen;
        private float _forgetsAt;
        private float _actionEndsAt;
        private float _nextHitTime;

        /// <summary>
        /// Le temps écoulé pour ce géant depuis son éveil, en pas de simulation. Ses délais s'y
        /// fient plutôt qu'à <c>Time.time</c>, qui ne bouge pas entre deux pas rejoués dans la même
        /// image de rattrapage.
        /// </summary>
        private float _simulatedTime;

        public Action CurrentAction => _action;

        /// <summary>Ce qu'il fait, dit dans les termes communs à tous les ennemis.</summary>
        public EnemyStance Stance
        {
            get
            {
                switch (_action)
                {
                    case Action.AnnonceFrappe:
                        return EnemyStance.Annonce;
                    case Action.Poursuite:
                        return EnemyStance.Traque;
                    default:
                        return EnemyStance.Veille;
                }
            }
        }

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            _telegraph = GetComponent<EnemyTelegraph>();
            _enemy = GetComponent<NetworkedEnemy>();
        }

        private void OnEnable()
        {
            // La ronde repart de là où on le pose : les géants sont semés dans des cases tirées au
            // sort, et chacun doit trouver son couloir tout seul.
            _waypoint = transform.position;
            _action = Action.Ronde;

            NetMessageRelay.Listen(NetMessageKind.EtatEnnemi, OnStateReceived);
        }

        private void OnDisable()
        {
            NetMessageRelay.Forget(NetMessageKind.EtatEnnemi, OnStateReceived);
        }

        /// <summary>
        /// Le pas de la conduite, joué par <see cref="Donjon.Core.Net.SimulationPump"/> — au tick
        /// réseau en partie, à l'image hors ligne.
        /// </summary>
        public void Simulate(float delta)
        {
            if (_health == null || !_health.IsAlive)
            {
                return;
            }

            // Chez qui ne le simule pas, il n'y a rien à décider : sa marche arrive par la
            // réplication de sa transformation, et sa posture par le canal. Le seul travail qui
            // reste est de la porter à l'écran, ce que fait la dernière ligne de cette méthode.
            if (!NetworkedEnemy.Simulates(_enemy))
            {
                _telegraph?.SetStance(Stance);
                return;
            }

            switch (_action)
            {
                case Action.AnnonceFrappe:
                    if (_simulatedTime >= _actionEndsAt)
                    {
                        Frapper();
                    }

                    break;

                case Action.Poursuite:
                    Poursuivre(delta);
                    break;

                default:
                    Ronder(delta);
                    break;
            }

            _telegraph?.SetStance(Stance);
            AnnounceActionIfChanged();
            _simulatedTime += delta;
        }

        /// <summary>
        /// Fait savoir ce qu'il s'apprête à faire, et seulement quand cela change. Sa marche se lit
        /// déjà dans sa pose ; ce qui ne s'en lit pas, c'est le temps mort où il arme son coup — et
        /// c'est précisément ce qu'un joueur doit voir venir pour reculer d'un couloir.
        /// </summary>
        private void AnnounceActionIfChanged()
        {
            if (_action == _announcedAction || _enemy == null)
            {
                return;
            }

            if (!_enemy.TryCompose(NetworkedEnemy.AspectConduite, out NetWriter writer))
            {
                return;
            }

            _announcedAction = _action;
            writer.WriteByte((byte)_action);
            NetMessageRelay.Announce(NetMessageKind.EtatEnnemi, _enemy.NetId, writer);
        }

        private void OnStateReceived(NetMessage message)
        {
            if (_enemy == null || !_enemy.IsAbout(message) || _enemy.IsSimulated)
            {
                return;
            }

            NetReader reader = message.OpenPayload();

            if (reader.ReadByte() != NetworkedEnemy.AspectConduite)
            {
                return;
            }

            byte action = reader.ReadByte();

            if (reader.IsIntact)
            {
                _action = (Action)action;
            }
        }

        /// <summary>
        /// La ronde : il avance jusqu'au centre de la case suivante, puis en choisit une autre.
        /// Tant qu'il marche, il regarde devant lui — c'est en marchant qu'il repère l'équipe, et
        /// non en s'arrêtant pour chercher.
        /// </summary>
        private void Ronder(float delta)
        {
            if (Voir(out PlayerHealth vu))
            {
                _lastSeen = vu.transform.position;
                _forgetsAt = _simulatedTime + _memorySeconds;
                _action = Action.Poursuite;
                return;
            }

            Vector3 toWaypoint = _waypoint - transform.position;
            toWaypoint.y = 0f;

            if (toWaypoint.magnitude <= 0.35f)
            {
                ChoisirCouloir();
                return;
            }

            if (!Avancer(toWaypoint.normalized, _patrolSpeed, delta))
            {
                // Un pas bloqué alors qu'il se croyait en chemin : le couloir n'est pas celui qu'il
                // pensait. Il redemande sa direction plutôt que de pousser contre la pierre.
                ChoisirCouloir();
            }
        }

        /// <summary>
        /// Tire un couloir parmi ceux qui s'ouvrent, en préférant continuer tout droit et en
        /// s'interdisant le demi-tour tant qu'un autre choix existe.
        /// </summary>
        private void ChoisirCouloir()
        {
            Vector3 best = Vector3.zero;
            float bestScore = float.MinValue;

            foreach (Vector3 direction in s_directions)
            {
                if (ObstacleProbe.IsBlocked(transform, direction, _cellSize * 0.6f, _bodyRadius))
                {
                    continue;
                }

                // Une note tirée au sort, relevée pour la direction suivie : le géant garde son cap
                // dans un couloir droit, et hésite vraiment aux carrefours.
                float score = Random.value + (direction == _heading ? 1.2f : 0f);

                // Le demi-tour ne se prend qu'en cul-de-sac, faute d'autre chose à noter.
                if (direction == -_heading)
                {
                    score -= 3f;
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    best = direction;
                }
            }

            if (best == Vector3.zero)
            {
                // Enfermé de tous les côtés : il attend là. Le cas ne devrait pas exister dans un
                // dédale creusé d'un seul tenant, mais un géant figé vaut mieux qu'un géant qui
                // traverse un mur parce qu'il n'avait rien d'autre à faire.
                _waypoint = transform.position;
                return;
            }

            _heading = best;
            _waypoint = transform.position + best * _cellSize;
        }

        /// <summary>
        /// La poursuite : il va droit sur le dernier endroit où il a vu quelqu'un. En vue directe
        /// c'est une ligne droite, donc un couloir — la seule situation où marcher droit sur sa
        /// cible a un sens dans un dédale.
        /// </summary>
        private void Poursuivre(float delta)
        {
            if (Voir(out PlayerHealth vu))
            {
                _lastSeen = vu.transform.position;
                _forgetsAt = _simulatedTime + _memorySeconds;

                if (FlatDistanceTo(vu.transform.position) <= _range)
                {
                    if (_simulatedTime >= _nextHitTime)
                    {
                        _action = Action.AnnonceFrappe;
                        _actionEndsAt = _simulatedTime + _telegraphSeconds;
                    }

                    return;
                }
            }
            else if (_simulatedTime >= _forgetsAt)
            {
                // Perdu de vue depuis assez longtemps : il reprend sa ronde là où il se trouve.
                _action = Action.Ronde;
                ChoisirCouloir();
                return;
            }

            Vector3 toTarget = _lastSeen - transform.position;
            toTarget.y = 0f;

            if (toTarget.magnitude <= 0.5f || !Avancer(toTarget.normalized, _chaseSpeed, delta))
            {
                _action = Action.Ronde;
                ChoisirCouloir();
            }
        }

        private void Frapper()
        {
            _nextHitTime = _simulatedTime + _secondsBetweenHits;
            _action = Action.Poursuite;

            // La portée est réévaluée au moment du coup : qui s'est écarté pendant l'annonce n'est
            // plus là, et c'est tout ce que l'annonce sert à permettre.
            PlayerHealth touche = FindPlayerWithin(_range);
            touche?.TakeDamage(new DamageInfo(_damagePerHit, gameObject, false));
        }

        /// <summary>
        /// Cherche un joueur en vue : à portée de regard, et sans mur entre eux. C'est ce dernier
        /// point qui fait toute la différence dans un dédale — deux cases voisines y sont souvent
        /// à deux tournants l'une de l'autre.
        /// </summary>
        private bool Voir(out PlayerHealth cible)
        {
            cible = null;
            float best = float.MaxValue;

            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player == null || player.IsDowned)
                {
                    continue;
                }

                float distance = FlatDistanceTo(player.transform.position);

                if (distance > _sightRange || distance >= best)
                {
                    continue;
                }

                Vector3 direction = player.transform.position - transform.position;
                direction.y = 0f;

                if (direction.sqrMagnitude <= 0.0001f)
                {
                    continue;
                }

                // La sonde s'arrête sur le décor et ignore ce qui a des points de vie : la cible
                // elle-même ne se cache donc pas derrière son propre corps.
                if (ObstacleProbe.IsBlocked(transform, direction.normalized, distance, 0f))
                {
                    continue;
                }

                best = distance;
                cible = player;
            }

            return cible != null;
        }

        /// <summary>Avance d'un pas, et dit si le pas a pu se faire.</summary>
        private bool Avancer(Vector3 direction, float speed, float delta)
        {
            float step = speed * delta;

            if (ObstacleProbe.IsBlocked(transform, direction, step, _bodyRadius))
            {
                return false;
            }

            transform.position += direction * step;
            transform.rotation = Quaternion.LookRotation(direction);
            return true;
        }

        private float FlatDistanceTo(Vector3 position)
        {
            Vector3 delta = position - transform.position;
            delta.y = 0f;
            return delta.magnitude;
        }

        private PlayerHealth FindPlayerWithin(float radius)
        {
            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player != null && !player.IsDowned && FlatDistanceTo(player.transform.position) <= radius)
                {
                    return player;
                }
            }

            return null;
        }
    }
}
