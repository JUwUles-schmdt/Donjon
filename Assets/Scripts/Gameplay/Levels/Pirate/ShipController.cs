using Donjon.Core.Levels;
using Donjon.Core.Net;
using Fusion;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Le bateau des joueurs : il avance, il tourne, il ne recule pas.
    ///
    /// L'absence de marche arrière n'est pas un oubli : un navire ne se manœuvre pas comme un
    /// personnage, et c'est ce qui oblige l'équipe à anticiper sa route plutôt qu'à corriger sa
    /// position au dernier moment.
    ///
    /// En partie, il n'avance que chez l'hôte, et sa position voyage par le NetworkTransform. C'est
    /// un objet du monde, pas un avatar : il ne pouvait pas rester simulé chacun dans son coin. Le
    /// pilote était le seul à le voir bouger, ses coéquipiers restaient sur une mer immobile et
    /// tombaient à l'eau à la première manœuvre, le pont qui les portait n'étant pas au même endroit
    /// chez eux.
    ///
    /// La manœuvre elle-même est jouée au pas de simulation, par <see cref="Simulate"/> — c'est la
    /// même cause que celle du rat de la cave : un <c>NetworkTransform</c> réécrit la pose à chaque
    /// image depuis l'état du tick, et un déplacement resté dans <c>Update</c> y était effacé avant
    /// d'être vu, y compris chez l'hôte qui le décide. <c>Update</c> ne garde que ce qui n'a rien à
    /// décider : la lecture de l'allure via <see cref="ObserveWay"/>, à la cadence de l'affichage.
    ///
    /// Il n'a pour cela ni état répliqué ni message à lui : ce qu'il lui faut du pilote — sa barre —
    /// arrive déjà chez l'hôte par le chemin ordinaire des intentions de jeu, et c'est le gouvernail
    /// qui le lui donne. Voir <see cref="ShipHelm"/>.
    /// </summary>
    public class ShipController : MonoBehaviour, ISimulatedBrain
    {
        [Header("Allure")]
        [SerializeField] private float _maxSpeed = 14f;

        [Tooltip("Vitesse gagnée ou perdue par seconde : c'est l'inertie du navire.")]
        [SerializeField] private float _acceleration = 5f;

        [SerializeField] private float _turnDegreesPerSecond = 30f;

        /// <summary>
        /// Vitesse à laquelle l'allure relevée sur la pose répliquée rejoint sa mesure.
        ///
        /// La pose n'arrive qu'au pas du simulateur, plus lent que l'image : mesurée brute, elle
        /// donne une allure qui saute d'une image à l'autre entre zéro et le double. Ce lissage la
        /// rend utilisable là où l'on n'a que la pose pour savoir que le navire fait route.
        /// </summary>
        private const float ObservedVelocityDamping = 8f;

        private NetworkObject _networkObject;

        /// <summary>Le pont de ce navire, qui emmène ce qui se tient dessus dès qu'il a bougé.</summary>
        private ShipDeck _deck;

        private float _speed;
        private float _throttle;
        private float _steer;
        private bool _isBoarded;

        private Vector3 _observedVelocity;
        private Vector3 _lastObservedPosition;
        private bool _hasObserved;

        /// <summary>
        /// Le déplacement du bateau, dont le pont se sert pour emmener ses passagers.
        ///
        /// Là où il est manœuvré, c'est l'allure qu'on lui a donnée ; ailleurs, celle qu'on relève
        /// sur sa pose. La seconde n'est pas un luxe : une machine qui ne manœuvre pas ne connaît
        /// du navire que là où il est, et un pont qui annoncerait une allure nulle à ses passagers
        /// se contredirait avec ce qu'ils voient défiler sous leurs pieds.
        /// </summary>
        public Vector3 Velocity => HasAuthority ? transform.forward * _speed : _observedVelocity;

        public float SpeedRatio => _maxSpeed <= 0f ? 0f : _speed / _maxSpeed;

        /// <summary>Vrai tant qu'un assaillant se tient sur le pont.</summary>
        public bool IsBoarded => _isBoarded;

        /// <summary>
        /// Vrai là où ce navire doit être simulé : hors ligne partout, en partie chez l'hôte seul.
        /// Ailleurs, sa position arrive toute faite et rien ne doit la contredire.
        /// </summary>
        public bool HasAuthority
        {
            get
            {
                if (_networkObject == null || !_networkObject.IsValid)
                {
                    return true;
                }

                return _networkObject.HasStateAuthority;
            }
        }

        /// <summary>
        /// Le point du bordé le plus proche d'un point du monde, pris à la ligne de flottaison.
        ///
        /// C'est ce qui manquait à tout ce qui manœuvre autour du navire. Chaloupes et vaisseau
        /// fantôme se tenaient à distance de son <b>centre</b> : sept unités pour la chaloupe, neuf
        /// pour le vaisseau, sur une coque qui en fait vingt de long. Ils s'arrêtaient donc à
        /// l'intérieur du bateau, et on les voyait le traverser de part en part.
        ///
        /// La coque est le cube même du navire : ses demi-côtés valent un demi dans son repère,
        /// quelle que soit son échelle, et le rabattement s'y fait donc en trois bornages. Rien
        /// n'est demandé à la physique — ces manœuvres sont jouées au pas de simulation, et une
        /// requête de collision y donnerait un résultat qui dépend de l'ordre des images.
        /// </summary>
        public Vector3 ClosestHullPoint(Vector3 world)
        {
            return HullBounds.ClosestPoint(transform.position, transform.rotation, transform.lossyScale, world);
        }

        /// <summary>
        /// La distance au bordé, au ras de l'eau. Nulle pour qui est dedans — c'est la distance à
        /// la coque, pas une mesure signée : ce qui manœuvre autour n'a jamais à y entrer.
        /// </summary>
        public float FlatDistanceToHull(Vector3 world)
        {
            return HullBounds.FlatDistance(transform.position, transform.rotation, transform.lossyScale, world);
        }

        /// <summary>
        /// La direction qui écarte du bordé, au ras de l'eau.
        ///
        /// Elle sert à repousser ce que le navire est venu chercher en virant : une chaloupe rangée
        /// à couple ne recule pas d'elle-même, et une manœuvre de barre suffisait à la faire entrer
        /// dans la coque par le travers.
        /// </summary>
        public Vector3 OutwardFromHull(Vector3 world)
        {
            return HullBounds.Outward(transform.position, transform.rotation, transform.lossyScale, world);
        }

        /// <summary>
        /// Reçoit la barre : la poussée en avant, la roue à gauche ou à droite. Une poussée
        /// négative est ignorée plutôt que rabattue sur zéro — c'est la même chose pour le navire,
        /// mais cela dit dans le code qu'il n'y a pas de marche arrière, et non qu'on l'a bornée.
        ///
        /// Sans effet là où le navire n'est qu'une copie : les contrôleurs de niveau tournent sur
        /// toutes les machines, et celui du convoi pousse sa charrette à chaque image.
        /// </summary>
        public void SetHelmInput(float throttle, float steer)
        {
            if (!HasAuthority)
            {
                return;
            }

            _throttle = Mathf.Clamp01(throttle);
            _steer = Mathf.Clamp(steer, -1f, 1f);
        }

        /// <summary>Lâche la barre : le navire garde son cap et perd son erre.</summary>
        public void ReleaseHelm()
        {
            SetHelmInput(0f, 0f);
        }

        /// <summary>
        /// Annonce qu'un assaillant a pris pied à bord, ou que le dernier est tombé.
        ///
        /// Un navire abordé n'avance plus. Sans cela, l'équipe n'avait aucune raison de se battre :
        /// la barre tenue, la route défilait, et les pirates montés à bord n'étaient qu'un décor
        /// qu'on pouvait ignorer jusqu'à l'arrivée. Repousser l'abordage devient la condition pour
        /// repartir, et non une corvée qu'on choisit de faire ou pas.
        /// </summary>
        public void SetBoarded(bool boarded)
        {
            if (!HasAuthority)
            {
                return;
            }

            _isBoarded = boarded;
        }

        private void Awake()
        {
            _networkObject = GetComponent<NetworkObject>();

            // Le pont est cherché plutôt que branché dans l'inspecteur. C'est un enfant du navire,
            // toujours, et une référence sérialisée de plus voudrait dire un montage à relancer pour
            // que ce correctif prenne effet — une occasion de plus de croire une correction en place
            // alors qu'elle dort dans le code.
            _deck = GetComponentInChildren<ShipDeck>();
        }

        /// <summary>
        /// Ce qui n'a rien à décider et reste donc à la cadence de l'affichage : relever l'allure
        /// du navire là où on ne le manœuvre pas. La manœuvre elle-même est jouée par
        /// <see cref="Simulate"/>, au pas de simulation.
        /// </summary>
        private void Update()
        {
            if (!HasAuthority)
            {
                ObserveWay();
            }
        }

        /// <summary>
        /// Le pas de la conduite, joué par <see cref="SimulationPump"/> — au tick réseau en partie,
        /// à l'image hors ligne. Sans effet là où le navire n'est qu'une copie : sa pose lui arrive
        /// toute faite par le <c>NetworkTransform</c>, et <see cref="HasAuthority"/> le dit déjà.
        /// </summary>
        public void Simulate(float delta)
        {
            if (!HasAuthority)
            {
                return;
            }

            // Abordé, il perd son erre comme si la barre était lâchée : l'inertie reste, ce qui
            // laisse au navire le temps de s'immobiliser plutôt que de se planter dans l'eau.
            float wanted = _isBoarded ? 0f : _maxSpeed * _throttle;
            _speed = Mathf.MoveTowards(_speed, wanted, _acceleration * delta);

            // D'où l'on part, avant toute manœuvre : c'est cette pose-là que le pont compare à la
            // suivante pour savoir de combien il a emmené ses passagers, virage compris.
            Vector3 previousPosition = transform.position;
            Quaternion previousRotation = transform.rotation;

            // La barre n'a de prise qu'en marche : un navire à l'arrêt qui pivoterait sur place
            // se piloterait comme un personnage, ce qu'il n'est pas.
            float turn = _steer * _turnDegreesPerSecond * SpeedRatio * delta;
            transform.Rotate(0f, turn, 0f);

            transform.position += transform.forward * (_speed * delta);

            // Le pont vient après le navire, et dans le même pas de simulation. C'est tout l'objet
            // de cet appel : laissé à sa propre cadence, il lisait un état qui n'était déjà plus
            // celui qu'on allait appliquer, et le navire filait sous des joueurs qu'il n'emmenait
            // pas. L'ordre ne se délègue donc pas à Unity — il s'écrit ici.
            if (_deck != null)
            {
                _deck.CarryAfterMove(previousPosition, previousRotation);
            }
        }

        /// <summary>
        /// Relève l'allure du navire sur sa pose, là où il n'est pas manœuvré. C'est tout ce qu'une
        /// machine qui ne fait que le regarder peut savoir de son erre — et c'est assez pour que son
        /// pont sache ce qu'il emmène.
        /// </summary>
        private void ObserveWay()
        {
            Vector3 position = transform.position;

            if (_hasObserved && Time.deltaTime > 0f)
            {
                Vector3 measured = (position - _lastObservedPosition) / Time.deltaTime;
                _observedVelocity = Vector3.Lerp(
                    _observedVelocity,
                    measured,
                    1f - Mathf.Exp(-ObservedVelocityDamping * Time.deltaTime));
            }

            _lastObservedPosition = position;
            _hasObserved = true;
        }
    }
}
