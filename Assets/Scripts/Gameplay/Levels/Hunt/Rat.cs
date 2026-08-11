using Donjon.Core.Combat;
using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Hunt
{
    /// <summary>
    /// Un rat de cave. Une seule conduite pour les quatre espèces : ce qui les distingue tient dans
    /// leurs chiffres, leur couleur et une question — celle-ci mord-elle ?
    ///
    /// Le rat commun détale dès qu'on l'approche et ne rend jamais un coup. C'est le premier ennemi
    /// du jeu qui s'éloigne au lieu de venir, et cela reste le sujet du niveau : tout le reste du
    /// bestiaire marche vers l'équipe, ce qui laissait le choix de l'arme sans conséquence — à
    /// portée de n'importe laquelle, la seule différence était le temps que la cible mettait à
    /// tomber. Une bête qui fuit inverse la question : il faut la rattraper avant de la frapper, et
    /// une massue qui frappe une fois toutes les deux secondes ne rattrape rien.
    ///
    /// Les trois autres espèces mordent, et elles existent parce qu'une cave où rien ne peut vous
    /// atteindre n'a qu'une façon d'être ratée : trop lentement. L'enragé vient de lui-même, le
    /// toxique laisse quelque chose derrière sa morsure, et l'alpha — rare — entraîne les communs
    /// qui l'entourent. Ce dernier est le seul qui change ce que font les autres, et donc le seul
    /// qui pose une question à l'équipe : le chercher d'abord dans une cave qui mord, ou vider la
    /// cave d'abord en se faisant mordre.
    ///
    /// <b>Un commun mené redevient un fuyard à la mort de son alpha.</b> C'est ce qui fait de
    /// l'alpha une cible et non un rat de plus : l'abattre désarme tout ce qui l'entourait, sans
    /// qu'aucun ordre n'ait à circuler — chaque rat regarde s'il en a un assez près, et la question
    /// suivante trouve « non ».
    ///
    /// En partie, rien de tout cela n'est décidé ailleurs que chez l'hôte. Ce n'est pas une question
    /// de latence mais de divergence : la fuite se calcule à partir du joueur le plus proche, et
    /// deux machines ne désignent pas le même — chacune verrait son rat partir dans une autre
    /// direction, et l'écart grandirait à chaque image. Ailleurs, sa pose arrive par la réplication
    /// de sa transformation, interpolée, et c'est exactement ce qu'on veut voir d'une bête qui
    /// court ; ce qu'elle s'apprête à faire arrive par sa posture, comme pour tout le bestiaire.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class Rat : MonoBehaviour, ISimulatedBrain
    {
        /// <summary>Ce que le rat est en train de faire.</summary>
        private enum Action
        {
            Trottine,
            Fuite,
            Traque,
            AnnonceMorsure
        }

        [Header("Espèce")]
        [Tooltip("Ce qu'est ce rat. Détermine s'il mord, et ce que sa morsure laisse.")]
        [SerializeField] private RatBreed _breed = RatBreed.Commun;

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

        [Header("Morsure")]
        [Tooltip("Allure de charge d'un rat qui vient mordre.")]
        [SerializeField] private float _chaseSpeed = 5.5f;

        [SerializeField] private float _damagePerBite = 6f;
        [SerializeField] private float _secondsBetweenBites = 1.4f;
        [SerializeField] private float _biteRange = 1.6f;

        [Tooltip("Temps pendant lequel il se ramasse avant de bondir. Court : c'est un rat.")]
        [SerializeField] private float _telegraphSeconds = 0.35f;

        [Header("Venin")]
        [Tooltip("Ce que le venin retire en tout, sur toute sa durée. Zéro pour une morsure propre.")]
        [SerializeField] private float _poisonDamage;

        [Tooltip("Durée du venin posé par une morsure.")]
        [SerializeField] private float _poisonSeconds = 6f;

        [Header("Ascendant")]
        [Tooltip("Portée à laquelle un alpha entraîne les rats communs. Sans effet sur les autres espèces.")]
        [SerializeField] private float _rallyRadius = 18f;

        private EnemyHealth _health;
        private EnemyTelegraph _telegraph;
        private NetworkedEnemy _enemy;
        private Vector3 _anchor;
        private Vector3 _wanderDirection;
        private float _nextWanderTime;
        private Action _action = Action.Trottine;
        private float _actionEndsAt;
        private float _nextBiteTime;

        /// <summary>
        /// Le temps écoulé pour ce rat depuis son éveil, accumulé pas de simulation après pas de
        /// simulation. C'est de ce compteur, et non de <c>Time.time</c>, que dépendent ses délais :
        /// <c>Time.time</c> ne bouge pas entre deux pas rejoués dans la même image de rattrapage, et
        /// un délai qui s'y fierait tournerait à la mauvaise cadence dès que le simulateur rattrape
        /// un retard.
        /// </summary>
        private float _simulatedTime;

        /// <summary>Ce qu'est ce rat.</summary>
        public RatBreed Breed => _breed;

        /// <summary>Portée de l'ascendant d'un alpha. Lue par <see cref="RatPack"/>, et par lui seul.</summary>
        public float RallyRadius => _rallyRadius;

        /// <summary>
        /// Vrai tant que la bête est debout. Un alpha mort ne mène plus personne, et c'est tout ce
        /// que <see cref="RatPack"/> lui demande.
        ///
        /// La réserve est résolue au premier accès plutôt qu'à l'éveil : l'ordre d'exécution entre
        /// composants n'est pas garanti, et un alpha interrogé par un rat réveillé avant lui aurait
        /// été compté pour mort à la première image de sa vie — c'est-à-dire que la meute aurait
        /// hésité un instant sans que rien ne l'explique.
        /// </summary>
        public bool IsAlive
        {
            get
            {
                if (_health == null)
                {
                    _health = GetComponent<EnemyHealth>();
                }

                return _health != null && _health.IsAlive;
            }
        }

        /// <summary>
        /// Vrai quand ce rat mord. Les trois espèces qui mordent le font toujours ; le commun ne le
        /// fait que mené, et cesse dès que l'alpha qui le menait tombe.
        /// </summary>
        public bool IsHostile => _breed != RatBreed.Commun || RatPack.IsLed(transform.position);

        /// <summary>
        /// Ce qu'il fait, dit dans les termes communs à tous les ennemis. C'est par là que les
        /// autres machines l'apprennent, et c'est ce qui donne au joueur la seule lecture qui
        /// compte : un rat bleu s'enfuit, un rat qui bat en orange va mordre.
        /// </summary>
        public EnemyStance Stance
        {
            get
            {
                switch (_action)
                {
                    case Action.AnnonceMorsure:
                        return EnemyStance.Annonce;
                    case Action.Traque:
                        return EnemyStance.Traque;
                    case Action.Fuite:
                        return EnemyStance.Fuite;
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

            // Le point d'ancrage est celui où il entre en jeu : le déplacement se fait au transform,
            // qui ne teste aucune collision, et sans lui un rat effrayé traverserait le mur de la
            // cave pour aller trottiner dans le vide.
            _anchor = transform.position;
            PickWanderDirection();
        }

        private void OnEnable()
        {
            // Le registre des alphas se tient partout, chez l'hôte comme chez les autres : il ne
            // coûte rien là où personne ne l'interroge, et une garde de plus ici aurait fait
            // dépendre l'inscription d'un état réseau qui n'est pas encore établi à cet instant.
            if (_breed == RatBreed.Alpha)
            {
                RatPack.Register(this);
            }
        }

        private void OnDisable()
        {
            RatPack.Forget(this);
        }

        /// <summary>
        /// Le pas de la conduite, joué par <see cref="SimulationPump"/> — au tick réseau en partie,
        /// à l'image hors ligne. Le rat ne sait pas lequel des deux le fait avancer.
        /// </summary>
        public void Simulate(float delta)
        {
            if (_health == null || !_health.IsAlive)
            {
                return;
            }

            // Chez qui ne le simule pas, il n'y a rien à décider : sa course arrive par la
            // réplication de sa pose, et ce qu'il s'apprête à faire par le canal. Il ne reste qu'à
            // porter cette posture à l'écran.
            if (!NetworkedEnemy.Simulates(_enemy))
            {
                _telegraph?.SetStance(Stance);
                return;
            }

            PlayerHealth cible = FindNearestPlayer();

            // Une morsure annoncée part toujours, même si l'alpha qui menait cette bête vient de
            // tomber pendant qu'elle se ramassait. Un coup annoncé qui ne vient pas est une annonce
            // mensongère, et une équipe qui en voit deux cesse de regarder les annonces — ce qui
            // coûterait bien plus cher que le coup qu'on lui aurait épargné.
            if (IsHostile || _action == Action.AnnonceMorsure)
            {
                Chasser(cible, delta);
            }
            else
            {
                Detaler(cible, delta);
            }

            _telegraph?.SetStance(Stance);
            _simulatedTime += delta;
        }

        /// <summary>
        /// La conduite d'un rat qui ne mord pas : il détale si quelque chose l'approche, il
        /// trottine sinon.
        /// </summary>
        private void Detaler(PlayerHealth menace, float delta)
        {
            if (menace != null && FlatDistanceTo(menace.transform.position) <= _fleeRadius)
            {
                // Il fuit à l'opposé de ce qui l'approche, et non vers un abri : un rat qui
                // choisirait un refuge finirait par s'y entasser avec les autres, et la chasse se
                // gagnerait en attendant au bon endroit.
                _action = Action.Fuite;
                Move(-FlatDirectionTo(menace.transform.position), _fleeSpeed, delta);
                return;
            }

            if (_simulatedTime >= _nextWanderTime)
            {
                PickWanderDirection();
            }

            _action = Action.Trottine;
            Move(_wanderDirection, _wanderSpeed, delta);
        }

        /// <summary>
        /// La conduite d'un rat qui mord : il vient, il se ramasse, il bondit.
        ///
        /// Il ne tient pas compte de son territoire, à la différence du fuyard. Un rat lancé après
        /// quelqu'un qui s'arrêterait net au bord de son secteur se laisserait semer en trois pas,
        /// et l'ascendant de l'alpha ne vaudrait rien dès que l'équipe recule d'une salle — ce qui
        /// est précisément ce qu'elle fait quand la cave se met à mordre.
        /// </summary>
        private void Chasser(PlayerHealth cible, float delta)
        {
            if (_action == Action.AnnonceMorsure)
            {
                if (_simulatedTime >= _actionEndsAt)
                {
                    Mordre();
                }

                return;
            }

            if (cible == null)
            {
                // Personne debout : il reprend sa ronde plutôt que de rester figé, ce qui arrive
                // pendant qu'une équipe entière attend d'être relevée.
                _action = Action.Trottine;

                if (_simulatedTime >= _nextWanderTime)
                {
                    PickWanderDirection();
                }

                Move(_wanderDirection, _wanderSpeed, delta);
                return;
            }

            _action = Action.Traque;
            float distance = FlatDistanceTo(cible.transform.position);

            if (distance <= _biteRange)
            {
                Regarder(cible.transform.position);

                if (_simulatedTime >= _nextBiteTime)
                {
                    _action = Action.AnnonceMorsure;
                    _actionEndsAt = _simulatedTime + _telegraphSeconds;
                }

                return;
            }

            // De biais et en s'écartant de ses semblables : une nuée qui converge par une seule
            // ligne arrive empilée dans un seul corps, et un coup de balai les balaie tous.
            Vector3 approche = EnemyNavigator.Approach(transform, cible.transform.position, _biteRange * 3f);
            EnemyNavigator.Advance(transform, approche, _chaseSpeed, delta, _bodyRadius);
        }

        /// <summary>
        /// La morsure. La portée est réévaluée au moment où elle part, jamais à celui où elle a été
        /// décidée : qui s'est écarté pendant que le rat se ramassait n'est plus là, et c'est tout
        /// ce que ce temps mort sert à permettre.
        /// </summary>
        private void Mordre()
        {
            _action = Action.Traque;
            _nextBiteTime = _simulatedTime + _secondsBetweenBites;

            PlayerHealth touche = FindPlayerWithin(_biteRange);

            if (touche == null)
            {
                return;
            }

            touche.TakeDamage(new DamageInfo(_damagePerBite, gameObject, false));

            if (_poisonDamage <= 0f)
            {
                return;
            }

            // Le venin est posé sur le porteur et non retenu par le rat : celui-ci peut tomber dans
            // la seconde qui suit, ce qui arrive constamment, et son venin doit continuer de courir.
            PlayerPoison poison = touche.GetComponent<PlayerPoison>();

            if (poison != null)
            {
                poison.Apply(_poisonDamage, _poisonSeconds);
            }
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

            // Le mur ne l'arrête plus net, il le longe. Le déplacement se fait au transform, qui ne
            // teste aucune collision : sans coup de sonde, un rat effrayé traversait la paroi de la
            // cave et allait trottiner dans le vide, hors d'atteinte. Mais le simple refus d'avancer
            // le faisait repartir dans une direction tirée au sort — et un rat acculé qui change de
            // cap au hasard à chaque image tremble sur place au lieu de détaler, c'est-à-dire qu'il
            // devient exactement la cible immobile que ce niveau ne veut pas offrir.
            //
            // L'éventail lui rend la seule chose qu'une bête traquée fait vraiment : suivre le mur.
            Vector3 chosen = EnemyNavigator.Choose(transform, direction, step, _bodyRadius);

            if (chosen == Vector3.zero)
            {
                // Coincé de tous les côtés — un angle de la cave, ou d'autres rats derrière lui.
                // Il retente ailleurs au pas suivant plutôt que de pousser contre la pierre.
                PickWanderDirection();
                return;
            }

            direction = chosen;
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

        private void Regarder(Vector3 destination)
        {
            Vector3 facing = FlatDirectionTo(destination);

            if (facing != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(facing);
            }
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
