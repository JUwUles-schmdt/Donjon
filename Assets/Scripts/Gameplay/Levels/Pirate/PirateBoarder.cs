using Donjon.Core.Combat;
using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Un pirate monté à bord : il traverse le pont et frappe qui s'y trouve.
    ///
    /// C'est le seul ennemi du niveau qu'on affronte à l'arme plutôt qu'au canon, et c'est là son
    /// intérêt : tant qu'il n'y avait que des chaloupes, la traversée se jouait entièrement à
    /// distance et l'équipe n'avait aucune raison de descendre du poste où elle était. Un abordage
    /// oblige à lâcher la barre ou le canon, et c'est ce qui coûte.
    ///
    /// Il n'est pas rattaché au navire mais emporté par lui, comme les joueurs : accroché à la
    /// coque, il aurait hérité de son échelle et se serait retrouvé étiré au format du bateau.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class PirateBoarder : MonoBehaviour
    {
        /// <summary>Ce que le pirate est en train de faire.</summary>
        public enum Action
        {
            Traque,
            AnnonceFrappe
        }

        [Header("Navire")]
        [Tooltip("Le bateau dont il suit le déplacement, pour ne pas être laissé en poupe.")]
        [SerializeField] private ShipController _ship;

        [Tooltip("Ce qu'il vient casser, s'il vient casser quelque chose plutôt que quelqu'un.")]
        [SerializeField] private GameObject _objective;

        [Header("Marche")]
        [SerializeField] private float _moveSpeed = 3f;

        [Tooltip("Largeur du corps, dont il s'écarte des murs. À grandir avec le modèle qui la porte.")]
        [SerializeField] private float _bodyRadius = 0.5f;

        [Header("Coup")]
        [SerializeField] private float _damagePerHit = 9f;
        [SerializeField] private float _secondsBetweenHits = 1.8f;
        [SerializeField] private float _range = 2.2f;

        [Tooltip("Temps pendant lequel il arme son coup, immobile, avant qu'il ne parte.")]
        [SerializeField] private float _telegraphSeconds = 0.45f;

        private EnemyHealth _health;
        private EnemyTelegraph _telegraph;
        private IDamageable _objectiveHealth;
        private Action _action = Action.Traque;
        private float _actionEndsAt;
        private float _nextHitTime;

        /// <summary>Ce qu'il fait, dans le détail.</summary>
        public Action CurrentAction => _action;

        /// <summary>Ce qu'il fait, dit dans les termes communs à tous les ennemis.</summary>
        public EnemyStance Stance => _action == Action.AnnonceFrappe ? EnemyStance.Annonce : EnemyStance.Traque;

        /// <summary>
        /// Rattache le pirate au navire qu'il vient d'aborder. Appelé par ce qui le débarque :
        /// une chaloupe d'abordage comme un vaisseau fantôme, qui n'ont rien d'autre en commun.
        /// </summary>
        public void Board(ShipController ship)
        {
            _ship = ship;
        }

        /// <summary>
        /// Lui donne un objectif à casser plutôt que des joueurs à poursuivre. Appelée par ce qui
        /// le débarque, quand ce qu'il vient attaquer n'est pas l'équipe.
        /// </summary>
        public void SetObjective(GameObject objective)
        {
            _objective = objective;
            _objectiveHealth = objective == null ? null : objective.GetComponentInParent<IDamageable>();
        }

        /// <summary>Vrai quand il a un objectif encore debout, qu'il préfère à n'importe quel joueur.</summary>
        private bool HasObjective => _objectiveHealth != null && _objectiveHealth.IsAlive;

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            _telegraph = GetComponent<EnemyTelegraph>();
            SetObjective(_objective);
        }

        private void Update()
        {
            if (_health == null || !_health.IsAlive)
            {
                return;
            }

            // Le pont file sous ses pieds : sans cet emport, un pirate posé à bord serait laissé
            // sur place par le navire et regarderait sa proie s'éloigner.
            if (_ship != null)
            {
                transform.position += _ship.Velocity * Time.deltaTime;
            }

            switch (_action)
            {
                case Action.AnnonceFrappe:
                    if (Time.time >= _actionEndsAt)
                    {
                        Frapper();
                    }

                    break;

                default:
                    Traquer();
                    break;
            }

            _telegraph?.SetStance(Stance);
        }

        private void Traquer()
        {
            // L'objectif passe avant tout le monde : un brigand qui s'arrêterait au premier joueur
            // croisé ne menacerait plus ce qu'on lui a demandé de casser, et il suffirait de se
            // mettre en travers de son chemin pour le neutraliser.
            Transform cible = HasObjective ? _objective.transform : FindNearestPlayer()?.transform;

            if (cible == null)
            {
                return;
            }

            Vector3 delta = cible.position - transform.position;
            delta.y = 0f;

            if (delta.magnitude <= _range)
            {
                if (delta.sqrMagnitude > 0.0001f)
                {
                    transform.rotation = Quaternion.LookRotation(delta.normalized);
                }

                if (Time.time >= _nextHitTime)
                {
                    _action = Action.AnnonceFrappe;
                    _actionEndsAt = Time.time + _telegraphSeconds;
                }

                return;
            }

            if (delta.sqrMagnitude > 0.0001f)
            {
                Vector3 direction = delta.normalized;
                float step = _moveSpeed * Time.deltaTime;

                // Le décor l'arrête : sur un pont il n'y en a guère, mais le même pirate sert de
                // brigand au convoi, de spadassin dans l'arène et de géant dans le dédale, où les
                // murs comptent. Le géant s'en écarte de plus loin : à la largeur d'un homme, il
                // aurait enfoncé les épaules dans la pierre à chaque virage d'un couloir.
                if (!ObstacleProbe.IsBlocked(transform, direction, step, _bodyRadius))
                {
                    transform.position += direction * step;
                }

                transform.rotation = Quaternion.LookRotation(direction);
            }
        }

        private void Frapper()
        {
            _action = Action.Traque;
            _nextHitTime = Time.time + _secondsBetweenHits;

            // Un objectif ne s'écarte pas : s'il est encore à portée, le coup porte sur lui.
            if (HasObjective && FlatDistanceTo(_objective.transform.position) <= _range)
            {
                _objectiveHealth.TakeDamage(new DamageInfo(_damagePerHit, gameObject, false));
                return;
            }

            // Qui s'est écarté pendant l'annonce n'est plus là : la portée est réévaluée au moment
            // du coup, jamais à celui où il a été décidé.
            PlayerHealth touche = FindPlayerWithin(_range);
            touche?.TakeDamage(new DamageInfo(_damagePerHit, gameObject, false));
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

        private float FlatDistanceTo(Vector3 position)
        {
            Vector3 delta = position - transform.position;
            delta.y = 0f;
            return delta.magnitude;
        }
    }
}
