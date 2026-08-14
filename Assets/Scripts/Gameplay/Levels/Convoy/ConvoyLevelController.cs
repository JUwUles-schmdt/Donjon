using System.Collections.Generic;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Levels.Pirate;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Convoy
{
    /// <summary>
    /// Niveau du pool moyen : tenir la charrette jusqu'au bout de la route.
    ///
    /// Elle avance seule, et ne s'arrête que pour une raison : ce qui la touche. Les brigands
    /// barrent la route au lieu de la harceler — tant qu'il en reste un au contact, l'attelage
    /// piétine, et c'est en dégageant le passage qu'on avance. L'équipe n'a donc pas à choisir
    /// entre défendre et progresser : c'est la même chose, et perdre une mêlée ne coûte pas la
    /// charrette, cela coûte du temps.
    ///
    /// C'est la charrette qu'on peut perdre, et non l'équipe seule. Les brigands s'en prennent à
    /// elle : une mêlée ordinaire se gagne en reculant, alors qu'un chargement à couvrir oblige à
    /// revenir vers lui, à le tenir des deux côtés, et à choisir qui l'on abandonne quand ils
    /// arrivent en nombre.
    /// </summary>
    public class ConvoyLevelController : LevelController
    {
        [Header("Charrette")]
        [SerializeField] private ShipController _cart;

        [Tooltip("Les points de structure de la charrette. Sa chute perd le niveau.")]
        [SerializeField] private ConvoyCart _cartStructure;

        [Tooltip("Le bout de la route. L'atteindre achève le niveau.")]
        [SerializeField] private Transform _finish;

        [SerializeField] private float _finishRadius = 6f;

        [Header("Assaillants")]
        [SerializeField] private WaveSpawner _spawner;

        [Tooltip("Distance parcourue entre deux vagues.")]
        [SerializeField] private float _metersBetweenWaves = 22.5f;

        [Tooltip("Nombre d'assaillants de la première vague.")]
        [SerializeField] private int _firstWaveSize = 2;

        [Tooltip("Ce que chaque vague ajoute à la précédente.")]
        [SerializeField] private int _waveGrowth = 1;

        [Tooltip("À quelle distance de la charrette un assaillant l'arrête. Mesurée depuis sa caisse.")]
        [SerializeField] private float _holdReach = 1f;

        /// <summary>Ce qu'un pas de progression doit valoir pour mériter d'être annoncé.</summary>
        private const float ProgressStep = 0.005f;

        /// <summary>Ce par quoi la progression est multipliée pour tenir dans deux octets.</summary>
        private const float ProgressScale = 10000f;

        private Vector3 _lastWavePosition;
        private Vector3 _startPosition;
        private Collider _cartBody;
        private float _routeLength;
        private int _waveNumber;
        private bool _isHeld;

        /// <summary>La progression reçue de l'hôte, sans objet chez lui.</summary>
        private float _reportedProgress;

        /// <summary>La dernière progression annoncée, pour ne reparler qu'à ses pas.</summary>
        private float _announcedProgress = -1f;

        /// <summary>L'immobilisation telle qu'annoncée : elle vaut un message même sans avancer.</summary>
        private bool _wasHeldAnnounced;

        /// <summary>Numéro de la dernière vague lâchée, à partir de 1.</summary>
        public int WaveNumber => _waveNumber;

        /// <summary>Vrai tant qu'un assaillant tient la charrette à l'arrêt.</summary>
        public bool IsHeld => _isHeld;

        /// <summary>
        /// Ce qui reste de la charrette, de 1 à 0. C'est la jauge que l'équipe surveille.
        /// </summary>
        public float StructureRatio => _cartStructure == null ? 1f : _cartStructure.Structure.Ratio;

        /// <summary>
        /// La part de route parcourue, de 0 à 1. Mesurée sur ce qui a été fait et non sur ce qui
        /// reste : la charrette n'a pas de marche arrière, et une jauge qui reculerait mentirait.
        ///
        /// Chez un client, c'est celle que l'hôte annonce, et non celle qu'on déduirait de la pose
        /// répliquée. La déduction demanderait que les deux machines aient relevé le même point de
        /// départ, or celui-ci est pris au démarrage du niveau : une machine qui démarre son niveau
        /// une seconde après l'autre relèverait une charrette déjà partie, et sa jauge serait fausse
        /// pour tout le reste de la route.
        /// </summary>
        public float Progress
        {
            get
            {
                if (!NetworkAuthority.IsHost)
                {
                    return _reportedProgress;
                }

                if (_cart == null || _routeLength <= 0f)
                {
                    return 0f;
                }

                return Mathf.Clamp01(Vector3.Distance(_startPosition, _cart.transform.position) / _routeLength);
            }
        }

        protected override void OnLevelStarted()
        {
            if (_cart == null || _finish == null)
            {
                Debug.LogWarning($"{nameof(ConvoyLevelController)} : charrette ou arrivée non assignée.");
                ReportFailure();
                return;
            }

            _waveNumber = 0;
            _startPosition = _cart.transform.position;
            _routeLength = Vector3.Distance(_startPosition, _finish.position);
            _lastWavePosition = _startPosition;
            _announcedProgress = -1f;

            // La suite de hasard du niveau est ouverte avant tout tirage, pour qu'une route reprise
            // ne relâche pas exactement les mêmes assauts aux mêmes endroits.
            SessionRandom.BeginLevel(Definition != null ? Definition.Id : gameObject.scene.name);

            if (_cartStructure != null)
            {
                _cartStructure.Broken += OnCartBroken;
            }
        }

        protected override void OnEnable()
        {
            base.OnEnable();

            NetMessageRelay.Listen(NetMessageKind.EtatNiveau, OnLevelStateReceived);

            // Les brigands naissent chez l'hôte et arrivent chez les autres par le simulateur : les
            // raccorder à la charrette au moment où ils paraissent, des deux côtés, est le seul
            // moyen qu'un prefab — qui ne peut porter aucune référence à un objet de scène — sache
            // ce qu'il vient casser et sur quoi il est monté.
            NetworkedEnemy.Appeared += OnEnemyAppeared;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            NetMessageRelay.Forget(NetMessageKind.EtatNiveau, OnLevelStateReceived);
            NetworkedEnemy.Appeared -= OnEnemyAppeared;
        }

        private void OnEnemyAppeared(NetworkedEnemy enemy)
        {
            PirateBoarder brigand = enemy == null ? null : enemy.GetComponent<PirateBoarder>();

            if (brigand == null || _cart == null)
            {
                return;
            }

            brigand.Board(_cart);
            brigand.SetObjective(_cart.gameObject);
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            // La route finie, ce qui court encore derrière n'a plus lieu d'être : le niveau se
            // regarde pendant cinq secondes avant le retour au hub, et pas au milieu d'une mêlée.
            _spawner?.Clear();
            _cart?.ReleaseHelm();
            _isHeld = false;

            if (_cartStructure != null)
            {
                _cartStructure.Broken -= OnCartBroken;
            }
        }

        private void OnCartBroken(ConvoyCart cart)
        {
            ReportFailure();
        }

        private void Update()
        {
            if (!IsRunning || _cart == null || _finish == null)
            {
                return;
            }

            // Tout ce qui suit est une décision : où en est la route, qui la retient, quand tombe
            // l'assaut suivant, et si le niveau est gagné. Chez un client, rien de cela ne se décide
            // — sa liste d'assaillants est vide par construction, il n'arbitrerait donc rien de juste,
            // et lâcher une vague de son côté décalerait la suite de hasard du niveau pour de bon.
            if (!NetworkAuthority.IsHost)
            {
                return;
            }

            // Cap droit, et plein gaz tant que la voie est libre : la charrette n'a ni barre ni
            // conducteur, et c'est le niveau lui-même qui la pousse. Passer par la commande de barre
            // plutôt que par le transform lui laisse son inertie, et le plateau continue d'emporter
            // ceux qui s'y tiennent — y compris pendant qu'elle s'immobilise, ce qu'un arrêt sec
            // aurait fait glisser sous leurs pieds.
            _isHeld = IsHeldBack();
            _cart.SetHelmInput(_isHeld ? 0f : 1f, 0f);

            AnnounceProgressIfMoved();

            if (Vector3.Distance(_cart.transform.position, _finish.position) <= _finishRadius)
            {
                ReportSuccess();
                return;
            }

            if (Vector3.Distance(_cart.transform.position, _lastWavePosition) >= _metersBetweenWaves)
            {
                _lastWavePosition = _cart.transform.position;
                LaunchWave();
            }
        }

        /// <summary>
        /// La route parcourue et ce qui la retient, annoncées par pas plutôt qu'à chaque image.
        ///
        /// Une progression continue est exactement ce qu'un canal de messages fiables ne sait pas
        /// porter : au demi-pour-cent, la route entière tient en deux cents messages, ce qui se perd
        /// dans les envois groupés d'une image. Le fait qu'un assaillant retienne la charrette
        /// voyage avec, parce qu'il explique pourquoi la jauge n'avance plus.
        /// </summary>
        private void AnnounceProgressIfMoved()
        {
            float progress = Progress;
            bool held = _isHeld;

            if (_announcedProgress >= 0f
                && Mathf.Abs(progress - _announcedProgress) < ProgressStep
                && held == _wasHeldAnnounced)
            {
                return;
            }

            _announcedProgress = progress;
            _wasHeldAnnounced = held;

            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)LevelStateAspect.ProgressionRoute);
            writer.WriteQuantized(progress, ProgressScale);
            writer.WriteBool(held);
            writer.WriteByte((byte)Mathf.Clamp(_waveNumber, 0, 255));
            NetMessageRelay.Announce(NetMessageKind.EtatNiveau, 0u, writer);
        }

        /// <summary>
        /// Ce que l'hôte annonce de sa route. Un aspect qu'on ne connaît pas est simplement passé :
        /// sa longueur est écrite devant lui par le canal, et l'ignorer ne décale rien des messages
        /// qui le suivent dans le même paquet.
        /// </summary>
        private void OnLevelStateReceived(NetMessage message)
        {
            if (NetworkAuthority.IsHost)
            {
                return;
            }

            NetReader reader = message.OpenPayload();

            if ((LevelStateAspect)reader.ReadByte() != LevelStateAspect.ProgressionRoute)
            {
                return;
            }

            float progress = reader.ReadQuantized(ProgressScale);
            bool held = reader.ReadBool();
            int wave = reader.ReadByte();

            if (!reader.IsIntact)
            {
                return;
            }

            // WaveSpawner tire un modèle et une position par assaillant même quand il ne fait rien
            // naître chez un client — c'est ce qui garde la suite de hasard du niveau au même pas
            // des deux côtés. Mais le tirage n'a lieu que là où il est appelé, et Update() ne
            // l'appelle plus ici : c'était le contresens qui décalait la suite du client pour de bon
            // dès la première vague. On rattrape donc ici chaque vague que l'hôte vient d'annoncer,
            // dans l'ordre, avec la même taille que la sienne — _firstWaveSize et _waveGrowth sont
            // les mêmes valeurs sur les deux scènes, il n'y a rien à faire voyager de plus.
            for (int missed = _waveNumber + 1; missed <= wave; missed++)
            {
                _spawner?.SpawnWave(_firstWaveSize + (missed - 1) * _waveGrowth);
            }

            _reportedProgress = progress;
            _isHeld = held;
            _waveNumber = wave;
        }

        /// <summary>
        /// Vrai dès qu'un assaillant touche la charrette. La distance se mesure à la caisse et non
        /// à son centre : elle fait dix unités de long, et un brigand posté devant l'attelage est à
        /// cinq unités d'un centre dont il barre pourtant la route.
        ///
        /// Un assaillant monté sur le plateau compte comme les autres. C'est voulu : celui qui a
        /// grimpé est le plus difficile à déloger, et ce serait le seul à ne rien coûter.
        /// </summary>
        private bool IsHeldBack()
        {
            if (_spawner == null)
            {
                return false;
            }

            if (_cartBody == null)
            {
                _cartBody = _cart.GetComponent<Collider>();
            }

            IReadOnlyList<GameObject> attackers = _spawner.Alive;

            for (int i = 0; i < attackers.Count; i++)
            {
                GameObject attacker = attackers[i];

                if (attacker == null || !attacker.activeInHierarchy)
                {
                    continue;
                }

                Vector3 position = attacker.transform.position;

                float distance = _cartBody != null
                    ? Mathf.Sqrt(_cartBody.bounds.SqrDistance(position))
                    : Vector3.Distance(_cart.transform.position, position);

                if (distance <= _holdReach)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Lâche la vague suivante, plus fournie que la précédente. Les vagues sont comptées à la
        /// distance et non au temps : une équipe qui se bat mal n'avance pas moins vite, mais elle
        /// se retrouve avec la vague d'avant encore sur le dos quand la suivante arrive.
        ///
        /// Une charrette tenue à l'arrêt n'en appelle donc aucune : le compteur avance avec elle,
        /// et une équipe débordée n'a pas à se défendre d'un renfort de plus pendant qu'elle dégage
        /// le passage.
        /// </summary>
        private void LaunchWave()
        {
            _waveNumber++;
            _spawner?.SpawnWave(_firstWaveSize + (_waveNumber - 1) * _waveGrowth);
        }
    }
}
