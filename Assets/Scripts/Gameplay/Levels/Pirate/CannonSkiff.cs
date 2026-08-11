using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// L'ennemi propre au niveau Pirate : une chaloupe qui canonne le bateau des joueurs à
    /// intervalle régulier tant qu'il est à portée.
    ///
    /// Elle vise avant de tirer, et pointe sa volée vers sa cible pendant qu'elle vise. C'est la
    /// seule chose qui rende son tir jouable : la coque encaisse pour toute l'équipe, et personne
    /// ne peut se garder de ce qu'il n'a pas vu venir. Voir un canon pivoter au loin, c'est savoir
    /// qu'il reste une seconde pour mettre de la distance ou lui passer devant.
    ///
    /// Elle tire un vrai boulet, et elle le tire mal. Un coup qui touchait par décret retirait à la
    /// barre toute raison d'exister : quelle que soit la route choisie, la coque encaissait. Un
    /// boulet qui voyage peut être esquivé par un navire qui a changé d'allure entre le départ du
    /// coup et son arrivée — et c'est le pilote, pas le hasard, qui décide de ce qui passe à côté.
    ///
    /// Elle vise devant le navire, jamais dessus, et sa correction n'est jamais entière : contre
    /// une cible qui file à quatorze mètres par seconde, viser où elle est reviendrait à ne jamais
    /// rien toucher, et viser exactement où elle sera à ne jamais rien manquer.
    ///
    /// Une seule machine la fait viser, et c'est ce que sa dispersion exige : deux tirages donnent
    /// deux écarts de pointage, donc deux boulets, dont l'un touche la coque là où l'autre passe à
    /// côté. Elle est semée dans sa scène et y reste d'un bout à l'autre du niveau — elle n'a donc
    /// pas à naître de l'hôte, seulement à recevoir de lui son identité et sa pose.
    /// </summary>
    public class CannonSkiff : MonoBehaviour, ISimulatedBrain
    {
        /// <summary>Ce que la chaloupe est en train de faire.</summary>
        public enum Action
        {
            Veille,
            Vise,
            Tir
        }

        [SerializeField] private PirateLevelController _level;
        [SerializeField] private Transform _target;

        [Header("Tir")]
        [SerializeField] private float _damagePerShot = 8f;
        [SerializeField] private float _secondsBetweenShots = 3f;
        [SerializeField] private float _range = 25f;

        [Header("Pièce")]
        [Tooltip("La volée, qui pivote vers là où le coup partira.")]
        [SerializeField] private Transform _barrel;

        [Tooltip("La bouche, d'où part le boulet.")]
        [SerializeField] private Transform _muzzle;

        [Tooltip("Le boulet, né de l'hôte. C'est un prefab du réseau, plus un modèle de scène.")]
        [SerializeField] private GameObject _ballTemplate;

        [SerializeField] private float _ballSpeed = 32f;

        [Header("Visée")]
        [Tooltip("Temps passé à viser, canon tourné vers la cible, avant que le coup ne parte.")]
        [SerializeField] private float _aimSeconds = 0.8f;

        [Tooltip("Vitesse à laquelle la chaloupe se tourne vers sa cible pendant qu'elle vise.")]
        [SerializeField] private float _turnSpeed = 120f;

        [Tooltip("Écart de pointage, en degrés. À zéro, la chaloupe ne manque jamais son coup.")]
        [SerializeField] private float _spreadDegrees = 11f;

        [Tooltip("Part du déplacement du navire dont elle corrige son tir, de 0 à 1.")]
        [SerializeField, Range(0f, 1f)] private float _leadAccuracy = 0.75f;

        /// <summary>Temps pendant lequel la chaloupe reste rouge après son tir, le temps qu'on le voie partir.</summary>
        private const float ShotSeconds = 0.25f;

        private EnemyTelegraph _telegraph;
        private NetworkedEnemy _enemy;
        private ShipController _targetShip;
        private Action _action = Action.Veille;
        private float _actionEndsAt;
        private float _nextShotTime;

        /// <summary>Ce qu'on a annoncé de son geste, pour ne reparler qu'à ses changements.</summary>
        private Action _announcedAction = Action.Veille;

        /// <summary>
        /// Le temps écoulé pour cette chaloupe depuis son éveil, en pas de simulation. Ses délais
        /// s'y fient plutôt qu'à <c>Time.time</c>, qui ne bouge pas entre deux pas rejoués dans la
        /// même image de rattrapage.
        /// </summary>
        private float _simulatedTime;

        /// <summary>Ce que fait la chaloupe, dans le détail.</summary>
        public Action CurrentAction => _action;

        /// <summary>Ce qu'elle fait, dit dans les termes communs à tous les ennemis.</summary>
        public EnemyStance Stance
        {
            get
            {
                switch (_action)
                {
                    case Action.Vise:
                        return EnemyStance.Annonce;

                    case Action.Tir:
                        return EnemyStance.Coup;

                    default:
                        return EnemyStance.Veille;
                }
            }
        }

        private void Awake()
        {
            _telegraph = GetComponent<EnemyTelegraph>();
            _enemy = GetComponent<NetworkedEnemy>();

            // La cible est le navire lui-même : c'est de lui qu'on tire son allure, dont dépend
            // l'avance à prendre sur le point visé.
            _targetShip = _target == null ? null : _target.GetComponent<ShipController>();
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
            // Chez qui ne la simule pas, la chaloupe ne vise ni ne tire : sa manœuvre arrive par la
            // réplication de sa pose, celle de sa volée avec, et ce qu'elle arme par le canal.
            if (!NetworkedEnemy.Simulates(_enemy))
            {
                _telegraph?.SetStance(Stance);
                return;
            }

            if (_level == null || !_level.IsRunning || _target == null)
            {
                // Hors course, la chaloupe ne vise plus : garder son annonce affichée pendant que
                // rien ne se passe apprendrait à ne plus la croire.
                _action = Action.Veille;
                _telegraph?.SetStance(Stance);
                AnnounceActionIfChanged();
                return;
            }

            switch (_action)
            {
                case Action.Veille:
                    Guetter();
                    break;

                case Action.Vise:
                    Viser(delta);
                    break;

                case Action.Tir:
                    if (_simulatedTime >= _actionEndsAt)
                    {
                        // Retour à la veille sans temps mort affiché : le délai avant le prochain
                        // tir est déjà tenu par _nextShotTime, et une chaloupe annoncée « à
                        // découvert » entre deux bordées inviterait à un abordage qu'on ne fait pas.
                        _action = Action.Veille;
                    }

                    break;
            }

            _telegraph?.SetStance(Stance);
            AnnounceActionIfChanged();
            _simulatedTime += delta;
        }

        /// <summary>
        /// Fait savoir ce qu'elle arme, et seulement quand cela change. Sa volée se voit déjà
        /// pivoter — sa pose voyage — mais la teinte qui distingue une pièce en joue d'une pièce au
        /// repos, non : elle est jouée localement à partir de ce qu'on annonce.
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

        /// <summary>Guette le bateau, et met en joue dès qu'il entre à portée.</summary>
        private void Guetter()
        {
            if (_simulatedTime < _nextShotTime || !IsTargetInRange())
            {
                return;
            }

            Begin(Action.Vise, _aimSeconds);
        }

        /// <summary>
        /// Présente le bord et pointe la volée le temps de la visée, puis tire. La portée est
        /// réévaluée au moment du coup : un bateau qui a pris le large pendant qu'on le visait ne
        /// doit rien recevoir, sans quoi accélérer ne servirait à rien.
        /// </summary>
        private void Viser(float delta)
        {
            Vector3 direction = _target.position - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    Quaternion.LookRotation(direction),
                    _turnSpeed * delta);
            }

            // La volée suit le point visé sans délai, elle : c'est elle qui annonce où le coup
            // partira, et une pièce qui tournerait aussi lentement que la coque mentirait sur sa
            // ligne de tir jusqu'au dernier instant.
            if (_barrel != null)
            {
                _barrel.rotation = Quaternion.LookRotation(AimDirection());
            }

            if (_simulatedTime < _actionEndsAt)
            {
                return;
            }

            _nextShotTime = _simulatedTime + _secondsBetweenShots;

            if (IsTargetInRange())
            {
                Tirer();
            }

            Begin(Action.Tir, ShotSeconds);
        }

        /// <summary>Lâche le boulet, du travers de son pointage.</summary>
        private void Tirer()
        {
            if (_ballTemplate == null || _muzzle == null)
            {
                Debug.LogWarning($"{nameof(CannonSkiff)} : {name} n'a pas de quoi tirer.", this);
                return;
            }

            GameObject ball = NetSpawner.Spawn(_ballTemplate, _muzzle.position, _muzzle.rotation);

            if (ball == null)
            {
                return;
            }

            ball.name = "SkiffCannonBall";

            // La chaloupe s'écarte du contact comme le navire : elle tire, elle aussi, depuis son
            // propre bord.
            ball.GetComponent<CannonBall>()?.Launch(Scatter(AimDirection()), gameObject, _damagePerShot, false, transform.root);
        }

        /// <summary>
        /// Où pointer : devant le navire, d'une avance calculée sur son allure et le temps de vol
        /// du boulet. La correction n'est appliquée qu'en partie, ce qui laisse au tir une erreur
        /// qui n'est pas aléatoire — elle grandit avec la vitesse de la cible, si bien que filer
        /// vite protège vraiment.
        /// </summary>
        private Vector3 AimDirection()
        {
            Vector3 muzzle = _muzzle != null ? _muzzle.position : transform.position;
            Vector3 aimed = _target.position;

            if (_targetShip != null && _ballSpeed > 0f)
            {
                float flightSeconds = Vector3.Distance(muzzle, aimed) / _ballSpeed;
                aimed += _targetShip.Velocity * (flightSeconds * _leadAccuracy);
            }

            Vector3 direction = aimed - muzzle;
            return direction.sqrMagnitude <= 0.0001f ? transform.forward : direction.normalized;
        }

        /// <summary>
        /// Disperse le coup autour de son pointage. L'écart est plus large en gisement qu'en site :
        /// une pièce de marine se pointe de travers bien plus facilement qu'elle ne se dérègle en
        /// hauteur, et un boulet parti trop haut ne raterait pas seulement sa cible, il quitterait
        /// le champ de vision de tout le monde.
        ///
        /// Le tirage reste celui du moteur, et non la suite commune du niveau : il n'a lieu que là
        /// où l'on tire, et son résultat part avec le boulet — dont la course, elle, est répliquée.
        /// Puiser dans la suite commune d'un seul côté la décalerait pour tout le reste du niveau.
        /// </summary>
        private Vector3 Scatter(Vector3 direction)
        {
            Quaternion error = Quaternion.Euler(
                Random.Range(-_spreadDegrees, _spreadDegrees) * 0.3f,
                Random.Range(-_spreadDegrees, _spreadDegrees),
                0f);

            return Quaternion.LookRotation(direction) * error * Vector3.forward;
        }

        private bool IsTargetInRange()
        {
            return Vector3.Distance(transform.position, _target.position) <= _range;
        }

        private void Begin(Action action, float duration)
        {
            _action = action;
            _actionEndsAt = _simulatedTime + duration;
        }
    }
}
