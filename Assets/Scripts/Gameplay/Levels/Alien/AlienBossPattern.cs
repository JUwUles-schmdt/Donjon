using Donjon.Core.Combat;
using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Alien
{
    /// <summary>
    /// La conduite du combat contre l'alien : trois capacités, et rien d'autre.
    ///
    /// Une frappe au corps à corps, un bond sur un joueur, et un recul suivi d'une ruée en ligne
    /// droite. Les trois sont disponibles dès le début du combat : elles se relaient par leurs
    /// seuls délais de réemploi, sans qu'un palier de vie en tienne aucune en réserve.
    ///
    /// Aucun dégât ne vient du simple contact. Se tenir à côté de lui ne coûte rien : tout ce
    /// qu'il inflige part d'une capacité annoncée, et une capacité annoncée s'évite. C'est ce qui
    /// fait la différence entre un boss qu'on affronte et un obstacle qu'on contourne — sans cela,
    /// la meilleure façon de jouer serait de rester loin et d'attendre.
    ///
    /// Il ne s'arrête pas entre deux coups : sa capacité passée, il reprend sa traque sur-le-champ.
    /// L'ouverture qu'il laissait autrefois désignait le moment de frapper ; ce moment se trouve
    /// désormais dans le délai de réemploi de ses capacités, qu'on apprend en le combattant plutôt
    /// qu'en lisant qu'il est à découvert.
    ///
    /// Une seule machine mène ce combat. Chacune de ces trois capacités choisit sa cible et son
    /// point d'impact au joueur le plus proche : deux machines ne désignent pas le même, et le bond
    /// tomberait chez l'une là où la ruée part chez l'autre. Ce n'est pas rattrapable après coup,
    /// d'où la règle — l'hôte joue, sa pose voyage par la réplication de sa transformation, et ce
    /// qu'il arme part par le canal pour que les deux joueurs voient venir le même coup.
    /// </summary>
    [RequireComponent(typeof(AdaptiveAlien))]
    public class AlienBossPattern : MonoBehaviour, ISimulatedBrain
    {
        /// <summary>Ce que l'alien est en train de faire. L'ATH s'en sert pour l'annoncer.</summary>
        public enum Action
        {
            Traque,
            AnnonceFrappe,
            Frappe,
            AnnonceBond,
            Bond,
            Piquee,
            AnnonceRuee,
            Recul,
            Suspens,
            Ruee,
            AnnonceCoupBas
        }

        [Header("Déplacement")]
        [SerializeField] private float _moveSpeed = 3.5f;

        [Header("Frappe au corps à corps")]
        [SerializeField] private float _meleeTelegraphSeconds = 0.7f;
        [SerializeField] private float _meleeDamage = 18f;
        [SerializeField] private float _meleeRange = 4f;
        [SerializeField] private float _secondsBetweenMelee = 3f;

        [Header("Coup au sol")]
        [Tooltip("Enchaîne un coup au sol quand la frappe est passée dans le vide.")]
        [SerializeField] private bool _slamOnMiss;

        [SerializeField] private float _slamTelegraphSeconds = 0.5f;
        [SerializeField] private float _slamDamage = 20f;
        [SerializeField] private float _slamRadius = 6.5f;
        [SerializeField] private float _slamKnockback = 12f;

        [Header("Bond")]
        [Tooltip("Décocher pour un boss qui ne saute pas : il n'aura que sa frappe et sa ruée.")]
        [SerializeField] private bool _canLeap = true;

        [SerializeField] private float _leapTelegraphSeconds = 1.1f;

        [Tooltip("Temps de la montée, pendant lequel il n'a encore choisi personne.")]
        [SerializeField] private float _leapRiseSeconds = 0.75f;

        [Tooltip("Temps de la chute sur la cible choisie en l'air.")]
        [SerializeField] private float _leapDiveSeconds = 0.45f;

        [SerializeField] private float _leapHeight = 6f;
        [SerializeField] private float _leapDamage = 26f;
        [SerializeField] private float _leapImpactRadius = 5.5f;

        [Tooltip("Force avec laquelle l'onde de choc écarte ceux qu'elle rattrape.")]
        [SerializeField] private float _leapKnockback = 14f;

        [SerializeField] private float _secondsBetweenLeaps = 9f;

        [Tooltip("L'onde de choc à l'impact. Facultative : sans elle, le coup porte sans se voir.")]
        [SerializeField] private RingVfx _shockwave;

        [Header("Recul puis ruée")]
        [SerializeField] private float _rushTelegraphSeconds = 0.6f;
        [SerializeField] private float _backdashSpeed = 14f;
        [SerializeField] private float _backdashSeconds = 0.45f;

        [Tooltip("Temps suspendu entre le recul et la ruée : c'est la fenêtre pour s'écarter.")]
        [SerializeField] private float _suspenseSeconds = 0.7f;

        [SerializeField] private float _rushSpeed = 26f;
        [SerializeField] private float _rushSeconds = 1.1f;
        [SerializeField] private float _rushDamage = 34f;
        [SerializeField] private float _rushContactRadius = 2.5f;
        [SerializeField] private float _secondsBetweenRushes = 11f;

        private AdaptiveAlien _alien;
        private EnemyTelegraph _telegraph;
        private NetworkedEnemy _enemy;
        private bool _isHiding;

        /// <summary>Ce qu'on a annoncé de son geste, pour ne reparler qu'à ses changements.</summary>
        private Action _announcedAction = Action.Traque;

        private Action _action = Action.Traque;
        private float _actionEndsAt;
        private float _actionDuration;

        private float _nextMeleeTime;
        private float _nextLeapTime;
        private float _nextRushTime;

        private Vector3 _rushDirection;
        private bool _abilityHasHit;

        private Vector3 _leapFrom;
        private Vector3 _leapTo;

        /// <summary>
        /// Le temps écoulé pour cet alien depuis son éveil, en pas de simulation. Ses délais s'y
        /// fient plutôt qu'à <c>Time.time</c>, qui ne bouge pas entre deux pas rejoués dans la même
        /// image de rattrapage.
        /// </summary>
        private float _simulatedTime;

        public Action CurrentAction => _action;

        /// <summary>
        /// Ce que fait l'alien, dit dans les termes communs à tous les ennemis. Son détail à lui
        /// reste dans <see cref="CurrentAction"/> : l'ATH annonce un bond ou une ruée, mais la
        /// couleur qu'il prend doit vouloir dire la même chose que celle d'une pièce d'échecs.
        /// </summary>
        public EnemyStance Stance
        {
            get
            {
                switch (_action)
                {
                    case Action.AnnonceFrappe:
                    case Action.AnnonceBond:
                    case Action.AnnonceCoupBas:
                    case Action.AnnonceRuee:
                    case Action.Recul:
                    case Action.Suspens:
                        return EnemyStance.Annonce;

                    case Action.Frappe:
                    case Action.Bond:
                    case Action.Piquee:
                    case Action.Ruee:
                        return EnemyStance.Coup;

                    default:
                        return EnemyStance.Traque;
                }
            }
        }

        /// <summary>
        /// Met l'alien en fuite, ou le remet au combat.
        ///
        /// En fuite, il ne fait plus rien : il ne poursuit pas, ne frappe pas, et attend là où il
        /// s'est réfugié. Le dédale n'est pas une salle de combat — un adversaire qui y traquerait
        /// l'équipe dans des couloirs de six mètres la prendrait de face sans qu'elle puisse
        /// l'éviter ni le voir venir, et traverser deviendrait affaire de chance plutôt que
        /// d'orientation. Ce qui est demandé là est de trouver la sortie, rien d'autre.
        /// </summary>
        public void SetHiding(bool hiding)
        {
            _isHiding = hiding;
            Begin(Action.Traque, 0f);

            if (!hiding)
            {
                // Les capacités reviennent armées : elles repartiraient sinon toutes ensemble à
                // l'instant où le combat final s'ouvre.
                _nextMeleeTime = _simulatedTime + _secondsBetweenMelee;
                _nextLeapTime = _simulatedTime + _secondsBetweenLeaps;
                _nextRushTime = _simulatedTime + _secondsBetweenRushes;
            }
        }

        private void Awake()
        {
            _alien = GetComponent<AdaptiveAlien>();
            _telegraph = GetComponent<EnemyTelegraph>();
            _enemy = GetComponent<NetworkedEnemy>();

            // Les capacités sont armées avec un délai : sans lui, la première ruée partirait
            // avant que l'équipe ait eu le temps d'entrer dans la salle.
            _nextLeapTime = _simulatedTime + _secondsBetweenLeaps;
            _nextRushTime = _simulatedTime + _secondsBetweenRushes;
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
            if (_alien == null || !_alien.IsAlive)
            {
                return;
            }

            // Terré, il ne joue rien : ni traque, ni capacité en cours. Il attend d'être retrouvé.
            if (_isHiding)
            {
                _telegraph?.SetStance(EnemyStance.Veille);
                return;
            }

            // Chez qui ne le simule pas, il n'y a rien à mener : sa course arrive par la
            // réplication de sa transformation, et ce qu'il arme par le canal. Il ne reste qu'à
            // porter cette posture à l'écran — c'est elle qui donne à voir le coup qui vient.
            if (!NetworkedEnemy.Simulates(_enemy))
            {
                _telegraph?.SetStance(Stance);
                return;
            }

            switch (_action)
            {
                case Action.Traque:
                    Traquer(delta);
                    break;

                case Action.AnnonceFrappe:
                    if (Annonce())
                    {
                        Frapper();
                    }

                    break;

                case Action.AnnonceBond:
                    if (Annonce())
                    {
                        StartLeap();
                    }

                    break;

                case Action.AnnonceCoupBas:
                    if (Annonce())
                    {
                        FrapperLeSol();
                    }

                    break;

                case Action.Bond:
                    Bondir();
                    break;

                case Action.Piquee:
                    Piquer();
                    break;

                case Action.AnnonceRuee:
                    if (Annonce())
                    {
                        Begin(Action.Recul, _backdashSeconds);
                    }

                    break;

                case Action.Recul:
                    Reculer(delta);
                    break;

                case Action.Suspens:
                    Viser();
                    break;

                case Action.Ruee:
                    Ruer(delta);
                    break;

            }

            // L'annonce se fait ici, une fois, plutôt qu'à chaque changement d'état : c'était
            // autrefois cinq teintes posées au fil des méthodes, et une capacité ajoutée oubliait
            // toujours la sienne — l'alien restait alors de sa couleur de repos en plein coup.
            _telegraph?.SetStance(Stance);
            AnnounceActionIfChanged();
            _simulatedTime += delta;
        }

        /// <summary>
        /// Fait savoir ce qu'il arme, et seulement quand cela change. Sa course se lit déjà dans sa
        /// pose ; ce qui ne s'en lit pas, c'est le temps mort de l'annonce, et c'est justement lui
        /// que tout ce boss demande de voir venir. Une équipe dont la moitié ne verrait pas la ruée
        /// se préparer se disperserait à moitié.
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

            if (!reader.IsIntact)
            {
                return;
            }

            Action previous = _action;
            _action = (Action)action;

            // L'onde de choc est jouée à la sortie du piqué ou du coup au sol, là où celui qui mène
            // le combat la joue au moment de l'impact. Elle ne voyage pas d'elle-même — rien
            // n'emporte un effet visuel — et sans cette ligne, la moitié de l'équipe verrait un
            // boss qui atterrit sans que rien ne parte de ses pieds.
            if (previous != _action && (previous == Action.Piquee || previous == Action.AnnonceCoupBas))
            {
                _shockwave?.Play();
            }
        }

        /// <summary>
        /// Choisit la prochaine capacité, ou se rapproche à défaut. Les capacités sont essayées de
        /// la plus lointaine à la plus proche : la frappe passant en dernier, l'alien ne reste pas
        /// collé à sa cible à marteler pendant que ses deux autres coups sont prêts.
        /// </summary>
        private void Traquer(float delta)
        {
            PlayerHealth cible = FindNearestPlayer();

            if (cible == null)
            {
                return;
            }

            float distance = FlatDistanceTo(cible.transform.position);

            if (_simulatedTime >= _nextRushTime)
            {
                _rushDirection = FlatDirectionTo(cible.transform.position);
                Begin(Action.AnnonceRuee, _rushTelegraphSeconds);
                return;
            }

            if (_canLeap && _simulatedTime >= _nextLeapTime)
            {
                _leapFrom = transform.position;
                _leapTo = cible.transform.position;
                Begin(Action.AnnonceBond, _leapTelegraphSeconds);
                return;
            }

            if (distance <= _meleeRange && _simulatedTime >= _nextMeleeTime)
            {
                Begin(Action.AnnonceFrappe, _meleeTelegraphSeconds);
                return;
            }

            Avancer(cible.transform.position, _moveSpeed, delta);
        }

        /// <summary>
        /// Tient l'annonce en cours et dit si elle est terminée. L'alien s'y fige : c'est ce temps
        /// mort qui donne à l'équipe de quoi s'écarter, et qui rend le coup évitable plutôt que subi.
        /// </summary>
        private bool Annonce()
        {
            return _simulatedTime >= _actionEndsAt;
        }

        private void Frapper()
        {
            _nextMeleeTime = _simulatedTime + _secondsBetweenMelee;

            // Ceux qui se sont écartés pendant l'annonce ne sont plus là : la portée est
            // réévaluée au moment du coup, jamais à celui où il a été décidé.
            PlayerHealth touche = FindPlayerWithin(_meleeRange);
            touche?.TakeDamage(new DamageInfo(_meleeDamage, gameObject, false));

            // Le coup passé dans le vide se rattrape par un coup au sol. S'écarter d'une frappe
            // annoncée rendait l'esquive gratuite : on reculait d'un pas au dernier moment, et il
            // ne restait qu'à revenir taper. La riposte fait payer le pas de recul lui-même, et
            // déplace la question — non plus « quand s'écarter », mais « jusqu'où ».
            if (touche == null && _slamOnMiss)
            {
                Begin(Action.AnnonceCoupBas, _slamTelegraphSeconds);
                return;
            }

            Begin(Action.Traque, 0f);
        }

        /// <summary>
        /// Le coup au sol : une onde qui part de ses pieds et balaie ce qui l'entoure. Plus large
        /// que sa frappe et bien plus lente à venir — c'est le prix de sa portée.
        /// </summary>
        private void FrapperLeSol()
        {
            Ecraser(_slamDamage, _slamRadius, _slamKnockback);
            Begin(Action.Traque, 0f);
        }

        private void StartLeap()
        {
            _abilityHasHit = false;
            _leapFrom = transform.position;
            Begin(Action.Bond, _leapRiseSeconds);
        }

        /// <summary>
        /// La montée : il s'élève sur place, sans avancer.
        ///
        /// Il ne choisit personne en montant, et c'est ce qui fait tout le coup : tant qu'il est en
        /// l'air, personne ne sait encore sur qui il va tomber, et l'équipe doit se disperser au
        /// lieu de s'écarter d'un point connu d'avance.
        /// </summary>
        private void Bondir()
        {
            float progress = Progress();

            // Une montée qui ralentit en haut : elle marque le sommet, qui est l'instant où la
            // cible se décide, et donne le temps de le voir.
            transform.position = _leapFrom + Vector3.up * (_leapHeight * Mathf.Sin(progress * Mathf.PI * 0.5f));

            if (progress < 1f)
            {
                return;
            }

            PlayerHealth cible = FindNearestPlayer();

            // Le point visé est pris au sommet, et à la hauteur d'où il est parti : le viser à la
            // hauteur du joueur le ferait atterrir enfoncé dans le sol.
            _leapTo = cible == null ? _leapFrom : cible.transform.position;
            _leapTo.y = _leapFrom.y;

            _leapFrom = transform.position;
            Begin(Action.Piquee, _leapDiveSeconds);
        }

        /// <summary>
        /// Le piqué : il tombe sur celui qu'il a choisi, de plus en plus vite. Rapide à dessein —
        /// c'est la dispersion pendant la montée qui sauve, pas la course pendant la chute.
        /// </summary>
        private void Piquer()
        {
            float progress = Progress();
            transform.position = Vector3.Lerp(_leapFrom, _leapTo, progress * progress);

            if (progress < 1f)
            {
                return;
            }

            Ecraser(_leapDamage, _leapImpactRadius, _leapKnockback);
            _nextLeapTime = _simulatedTime + _secondsBetweenLeaps;
            Begin(Action.Traque, 0f);
        }

        /// <summary>
        /// L'impact : une onde qui part de ses pieds, frappe et repousse tout ce qu'elle rencontre.
        /// La projection compte autant que les dégâts — elle défait le rassemblement de l'équipe
        /// autour du boss, qui est précisément la position d'où elle le frappait.
        ///
        /// Les chiffres sont reçus plutôt que lus sur place : la même onde sert à la chute du bond
        /// et au coup au sol, qui ne portent ni aussi loin ni aussi fort.
        /// </summary>
        private void Ecraser(float damage, float radius, float knockback)
        {
            _shockwave?.Play();

            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player == null || player.IsDowned)
                {
                    continue;
                }

                Vector3 delta = player.transform.position - transform.position;
                delta.y = 0f;

                if (delta.magnitude > radius)
                {
                    continue;
                }

                player.TakeDamage(new DamageInfo(damage, gameObject, false));

                Vector3 push = delta.sqrMagnitude <= 0.0001f ? transform.forward : delta.normalized;
                player.GetComponent<PlayerMovement>()?.ApplyKnockback(push * knockback);
            }
        }

        /// <summary>L'avancement de l'action en cours, de 0 à 1.</summary>
        private float Progress()
        {
            return _actionDuration <= 0f ? 1f : 1f - Mathf.Clamp01((_actionEndsAt - _simulatedTime) / _actionDuration);
        }

        private void Reculer(float delta)
        {

            // Il recule sans se retourner, face à sa cible : c'est ce qui annonce la ruée, et non
            // une fuite. Le sens de la ruée est déjà fixé.
            transform.position -= _rushDirection * (_backdashSpeed * delta);

            if (_simulatedTime >= _actionEndsAt)
            {
                Begin(Action.Suspens, _suspenseSeconds);
            }
        }

        private void Viser()
        {

            if (_simulatedTime < _actionEndsAt)
            {
                return;
            }

            _abilityHasHit = false;
            Begin(Action.Ruee, _rushSeconds);
        }

        private void Ruer(float delta)
        {
            float step = _rushSpeed * delta;

            // Une ruée qui rencontre une cloison s'y arrête net. C'est la récompense de qui s'est
            // écarté à temps : elle passe, elle percute le mur, et il reste une ouverture.
            if (ObstacleProbe.IsBlocked(transform, _rushDirection, step, 1.2f))
            {
                _nextRushTime = _simulatedTime + _secondsBetweenRushes;
                Begin(Action.Traque, 0f);
                return;
            }

            transform.position += _rushDirection * step;

            // Une ruée ne touche qu'une fois : sans ce garde, elle infligerait ses dégâts à
            // chaque image passée au contact.
            if (!_abilityHasHit)
            {
                PlayerHealth heurte = FindPlayerWithin(_rushContactRadius);

                if (heurte != null)
                {
                    _abilityHasHit = true;
                    heurte.TakeDamage(new DamageInfo(_rushDamage, gameObject, false));
                }
            }

            if (_simulatedTime < _actionEndsAt)
            {
                return;
            }

            _nextRushTime = _simulatedTime + _secondsBetweenRushes;
            Begin(Action.Traque, 0f);
        }

        private void Begin(Action action, float duration)
        {
            _action = action;
            _actionDuration = duration;
            _actionEndsAt = _simulatedTime + duration;
        }

        private void Avancer(Vector3 destination, float speed, float delta)
        {
            Vector3 direction = FlatDirectionTo(destination);
            float step = speed * delta;

            // Les cloisons du vaisseau l'arrêtent : sans quoi il traversait la paroi de son arène
            // pour rejoindre l'équipe en ligne droite, par où elle ne pouvait pas le suivre.
            if (!ObstacleProbe.IsBlocked(transform, direction, step, 1.2f))
            {
                transform.position += direction * step;
            }

            if (direction != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }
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
    }
}
