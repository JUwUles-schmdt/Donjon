using Donjon.Core.Combat;
using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Le mégalodon : il tourne autour du navire, se met en ligne, puis le percute.
    ///
    /// C'est le gardien qui se combat au canon. Il ne monte jamais à bord et reste hors de portée
    /// des lames : tant qu'il tourne, l'équipe n'a rien d'autre à faire que de le suivre dans sa
    /// visée, et la seule chose qui le blesse est un boulet bien mené sur une cible qui se déplace.
    ///
    /// Sa charge s'annonce longuement, et elle s'esquive à la barre. C'est le seul moment du niveau
    /// où piloter sert à autre chose qu'à avancer : le pilote doit dégager la ligne pendant que le
    /// servant garde son pointage. Un équipage qui ne se parle pas prend la charge de plein fouet.
    ///
    /// Une seule machine mène sa ronde. Elle avance d'un angle par seconde écoulée, et deux
    /// horloges ne comptent jamais les mêmes secondes : au bout d'une minute, les deux équipiers
    /// l'auraient vu de deux côtés du navire, et la charge serait partie d'un bord chez l'un et de
    /// l'autre chez son coéquipier. Sa course voyage donc par sa pose, et sa mise en ligne par le
    /// canal — c'est elle qu'il faut voir venir pour l'esquiver à la barre.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class MegalodonBoss : PirateBoss, ISimulatedBrain
    {
        /// <summary>Ce que le mégalodon est en train de faire.</summary>
        public enum Action
        {
            Cercle,
            Annonce,
            Charge,
            Plonge
        }

        [Header("Ronde")]
        [Tooltip("Distance à laquelle il tourne autour du navire, hors de portée des lames.")]
        [SerializeField] private float _circleRadius = 22f;

        [SerializeField] private float _circleSpeed = 14f;

        [Header("Charge")]
        [Tooltip("Temps pendant lequel il se met en ligne, museau vers le navire.")]
        [SerializeField] private float _telegraphSeconds = 1.4f;

        [SerializeField] private float _chargeSpeed = 34f;
        [SerializeField] private float _chargeSeconds = 1.6f;
        [SerializeField] private float _hullDamage = 25f;
        [SerializeField] private float _crewDamage = 18f;

        [Tooltip("Rayon de contact de la charge, autour de sa gueule.")]
        [SerializeField] private float _contactRadius = 5f;

        [SerializeField] private float _knockback = 12f;
        [SerializeField] private float _secondsBetweenCharges = 5f;

        [Tooltip("Temps qu'il passe à replonger avant de reprendre sa ronde : l'accalmie.")]
        [SerializeField] private float _diveSeconds = 1.2f;

        private EnemyHealth _health;
        private EnemyTelegraph _telegraph;
        private NetworkedEnemy _enemy;
        private Action _action = Action.Cercle;
        private float _actionEndsAt;

        /// <summary>Ce qu'on a annoncé de son geste, pour ne reparler qu'à ses changements.</summary>
        private Action _announcedAction = Action.Cercle;
        private float _nextChargeTime;
        private float _angle;
        private Vector3 _chargeDirection;
        private bool _hasHit;

        /// <summary>
        /// Le temps écoulé pour ce mégalodon depuis le début du combat, en pas de simulation. Ses
        /// délais s'y fient plutôt qu'à <c>Time.time</c>, qui ne bouge pas entre deux pas rejoués
        /// dans la même image de rattrapage.
        /// </summary>
        private float _simulatedTime;

        public override string DisplayName => "LE MÉGALODON";

        /// <summary>Ce qu'il fait, dans le détail.</summary>
        public Action CurrentAction => _action;

        /// <summary>Ce qu'il fait, dit dans les termes communs à tous les ennemis.</summary>
        public EnemyStance Stance
        {
            get
            {
                switch (_action)
                {
                    case Action.Annonce:
                        return EnemyStance.Annonce;

                    case Action.Charge:
                        return EnemyStance.Coup;

                    default:
                        return EnemyStance.Traque;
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
            NetMessageRelay.Listen(NetMessageKind.EtatEnnemi, OnStateReceived);
        }

        private void OnDisable()
        {
            NetMessageRelay.Forget(NetMessageKind.EtatEnnemi, OnStateReceived);
        }

        protected override void OnFightBegan()
        {
            if (_health != null)
            {
                _health.Defeated += OnHealthDefeated;
            }

            _nextChargeTime = _simulatedTime + _secondsBetweenCharges;

            // Il entre en scène par le travers : posé devant l'étrave, sa première ronde
            // ressemblerait à une charge qu'on n'a pas annoncée. Sa place de départ n'est prise que
            // là où on le mène : ailleurs, elle arrivera par la réplication de sa pose.
            if (!NetworkedEnemy.Simulates(_enemy))
            {
                return;
            }

            _angle = 90f;
            transform.position = CirclePosition();
        }

        private void OnDestroy()
        {
            if (_health != null)
            {
                _health.Defeated -= OnHealthDefeated;
            }
        }

        /// <summary>
        /// Le pas de la conduite, joué par <see cref="Donjon.Core.Net.SimulationPump"/> — au tick
        /// réseau en partie, à l'image hors ligne.
        /// </summary>
        public void Simulate(float delta)
        {
            if (!IsFighting)
            {
                return;
            }

            // Chez qui ne le simule pas, il ne tourne ni ne charge : sa course arrive par la
            // réplication de sa pose, et sa mise en ligne par le canal.
            if (!NetworkedEnemy.Simulates(_enemy))
            {
                _telegraph?.SetStance(Stance);
                return;
            }

            switch (_action)
            {
                case Action.Cercle:
                    Tourner(delta);
                    break;

                case Action.Annonce:
                    Viser();
                    break;

                case Action.Charge:
                    Charger(delta);
                    break;

                case Action.Plonge:
                    if (_simulatedTime >= _actionEndsAt)
                    {
                        // Il reprend sa ronde là où il a fini sa course, et non à son ancien poste :
                        // réapparaître d'un bond de l'autre côté du navire se lirait comme un défaut.
                        _angle = AngleFromShip();
                        Begin(Action.Cercle, 0f);
                    }

                    break;
            }

            _telegraph?.SetStance(Stance);
            AnnounceActionIfChanged();
            _simulatedTime += delta;
        }

        /// <summary>
        /// Fait savoir ce qu'il arme, et seulement quand cela change. Sa ronde se lit dans sa pose ;
        /// le museau qui se fige vers le navire, non — c'est une teinte et un temps mort, et c'est
        /// tout ce que le pilote a pour dégager la ligne à temps.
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

        private void Tourner(float delta)
        {
            // La ronde est calculée autour du navire plutôt que suivie en ligne droite : le bateau
            // avance, et un requin qui tournerait autour d'un point fixe serait vite distancé.
            _angle += _circleSpeed / Mathf.Max(1f, _circleRadius) * Mathf.Rad2Deg * delta;
            transform.position = CirclePosition();
            LookAt(ShipPositionFlat());

            if (_simulatedTime >= _nextChargeTime)
            {
                Begin(Action.Annonce, _telegraphSeconds);
            }
        }

        /// <summary>
        /// Se met en ligne. Le sens de la charge n'est arrêté qu'au dernier instant de l'annonce :
        /// fixé plus tôt, il suffirait de mettre la barre à l'instant où le museau se tourne.
        /// </summary>
        private void Viser()
        {
            LookAt(ShipPositionFlat());

            if (_simulatedTime < _actionEndsAt)
            {
                return;
            }

            Vector3 delta = ShipPositionFlat() - FlatPosition();
            _chargeDirection = delta.sqrMagnitude <= 0.0001f ? transform.forward : delta.normalized;
            _hasHit = false;
            Begin(Action.Charge, _chargeSeconds);
        }

        private void Charger(float delta)
        {
            transform.position += _chargeDirection * (_chargeSpeed * delta);

            if (!_hasHit && Vector3.Distance(FlatPosition(), ShipPositionFlat()) <= _contactRadius)
            {
                _hasHit = true;
                Percuter();
            }

            if (_simulatedTime >= _actionEndsAt)
            {
                _nextChargeTime = _simulatedTime + _secondsBetweenCharges;
                Begin(Action.Plonge, _diveSeconds);
            }
        }

        /// <summary>Le choc : la coque encaisse, et l'équipage part avec le roulis.</summary>
        private void Percuter()
        {
            Level?.DamageHull(_hullDamage);

            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player == null || player.IsDowned)
                {
                    continue;
                }

                player.TakeDamage(new DamageInfo(_crewDamage, gameObject, false));
                player.GetComponent<PlayerMovement>()?.ApplyKnockback(_chargeDirection * _knockback);
            }
        }

        private void OnHealthDefeated(EnemyHealth health)
        {
            ReportDefeated();
        }

        private Vector3 CirclePosition()
        {
            float radians = _angle * Mathf.Deg2Rad;
            Vector3 offset = new Vector3(Mathf.Cos(radians), 0f, Mathf.Sin(radians)) * _circleRadius;
            return ShipPositionFlat() + offset;
        }

        private float AngleFromShip()
        {
            Vector3 delta = FlatPosition() - ShipPositionFlat();
            return Mathf.Atan2(delta.z, delta.x) * Mathf.Rad2Deg;
        }

        private Vector3 FlatPosition()
        {
            Vector3 position = transform.position;
            position.y = 0f;
            return position;
        }

        private void LookAt(Vector3 target)
        {
            Vector3 delta = target - FlatPosition();
            delta.y = 0f;

            if (delta.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(delta.normalized);
            }
        }

        private void Begin(Action action, float duration)
        {
            _action = action;
            _actionEndsAt = _simulatedTime + duration;
        }
    }
}
