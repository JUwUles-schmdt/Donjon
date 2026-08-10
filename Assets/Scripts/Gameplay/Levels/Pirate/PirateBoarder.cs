using Donjon.Core.Combat;
using Donjon.Core.Net;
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
    ///
    /// Il naissait déjà de l'hôte, mais il faisait encore sa conduite sur chaque machine, et c'est
    /// la dette que ce niveau referme. La pose répliquée imposait bien celle de l'hôte, si bien que
    /// les deux joueurs le voyaient au même endroit ; mais la copie d'un client choisissait sa
    /// propre cible et portait ses propres coups, si bien qu'un même pirate frappait deux joueurs
    /// différents en même temps — l'un chez l'un, l'autre chez l'autre. Il ne mène donc plus rien
    /// là où on ne le simule pas : il ne lui reste qu'à porter sa posture à l'écran, celle-là même
    /// qui annonce le coup qui vient.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class PirateBoarder : MonoBehaviour, ISimulatedBrain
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
        private NetworkedEnemy _enemy;
        private IDamageable _objectiveHealth;
        private Action _action = Action.Traque;
        private float _actionEndsAt;
        private float _nextHitTime;

        /// <summary>Ce qu'on a annoncé de son geste, pour ne reparler qu'à ses changements.</summary>
        private Action _announcedAction = Action.Traque;

        /// <summary>
        /// Le temps écoulé pour ce pirate depuis son éveil, en pas de simulation. Ses délais s'y
        /// fient plutôt qu'à <c>Time.time</c>, qui ne bouge pas entre deux pas rejoués dans la même
        /// image de rattrapage.
        /// </summary>
        private float _simulatedTime;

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
            _enemy = GetComponent<NetworkedEnemy>();
            SetObjective(_objective);
        }

        private void OnEnable()
        {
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

            // Chez qui ne le simule pas, il n'y a rien à mener : sa marche arrive par la
            // réplication de sa pose, et ce qu'il arme par le canal. Il ne reste qu'à porter cette
            // posture à l'écran — c'est elle qui donne à voir le coup qui vient.
            if (!NetworkedEnemy.Simulates(_enemy))
            {
                _telegraph?.SetStance(Stance);
                return;
            }

            // Le pont file sous ses pieds : sans cet emport, un pirate posé à bord serait laissé
            // sur place par le navire et regarderait sa proie s'éloigner.
            if (_ship != null)
            {
                transform.position += _ship.Velocity * delta;
            }

            switch (_action)
            {
                case Action.AnnonceFrappe:
                    if (_simulatedTime >= _actionEndsAt)
                    {
                        Frapper();
                    }

                    break;

                default:
                    Traquer(delta);
                    break;
            }

            _telegraph?.SetStance(Stance);
            AnnounceActionIfChanged();
            _simulatedTime += delta;
        }

        /// <summary>
        /// Fait savoir ce qu'il arme, et seulement quand cela change. Sa marche se lit déjà dans sa
        /// pose ; ce qui ne s'en lit pas, c'est le temps mort de l'annonce — et c'est justement lui
        /// qui rend le coup évitable. Un pont dont la moitié de l'équipe ne verrait pas les bras se
        /// lever ne se défendrait qu'à moitié.
        /// </summary>
        private void AnnounceActionIfChanged()
        {
            if (_action == _announcedAction || _enemy == null)
            {
                return;
            }

            if (!_enemy.TryCompose(NetworkedEnemy.AspectPosture, out NetWriter writer))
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

            if (reader.ReadByte() != NetworkedEnemy.AspectPosture)
            {
                return;
            }

            byte action = reader.ReadByte();

            if (reader.IsIntact)
            {
                _action = (Action)action;
            }
        }

        private void Traquer(float delta)
        {
            // L'objectif passe avant tout le monde : un brigand qui s'arrêterait au premier joueur
            // croisé ne menacerait plus ce qu'on lui a demandé de casser, et il suffirait de se
            // mettre en travers de son chemin pour le neutraliser.
            Transform cible = HasObjective ? _objective.transform : FindNearestPlayer()?.transform;

            if (cible == null)
            {
                return;
            }

            Vector3 toTarget = cible.position - transform.position;
            toTarget.y = 0f;

            if (toTarget.magnitude <= _range)
            {
                if (toTarget.sqrMagnitude > 0.0001f)
                {
                    transform.rotation = Quaternion.LookRotation(toTarget.normalized);
                }

                if (_simulatedTime >= _nextHitTime)
                {
                    _action = Action.AnnonceFrappe;
                    _actionEndsAt = _simulatedTime + _telegraphSeconds;
                }

                return;
            }

            if (toTarget.sqrMagnitude > 0.0001f)
            {
                Vector3 direction = toTarget.normalized;
                float step = _moveSpeed * delta;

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
            _nextHitTime = _simulatedTime + _secondsBetweenHits;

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
