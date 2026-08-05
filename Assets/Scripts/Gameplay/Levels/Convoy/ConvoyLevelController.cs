using Donjon.Core.Flow;
using Donjon.Core.Levels;
using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Levels.Pirate;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Convoy
{
    /// <summary>
    /// Niveau du pool moyen : tenir la charrette jusqu'au bout de la route.
    ///
    /// Elle avance seule et ne s'arrête jamais. C'est ce qui distingue ce niveau de la haute mer,
    /// dont il réemploie pourtant le véhicule : là-bas, l'équipe décide de l'allure et la route est
    /// le sujet ; ici l'allure est imposée, et le sujet est ce qui monte à bord en chemin. Personne
    /// n'a de poste à tenir — il n'y a que le plateau, et ce qui essaie d'y grimper.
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
        [SerializeField] private float _metersBetweenWaves = 45f;

        [Tooltip("Nombre d'assaillants de la première vague.")]
        [SerializeField] private int _firstWaveSize = 2;

        [Tooltip("Ce que chaque vague ajoute à la précédente.")]
        [SerializeField] private int _waveGrowth = 1;

        private Vector3 _lastWavePosition;
        private Vector3 _startPosition;
        private float _routeLength;
        private int _waveNumber;

        /// <summary>Numéro de la dernière vague lâchée, à partir de 1.</summary>
        public int WaveNumber => _waveNumber;

        /// <summary>
        /// Ce qui reste de la charrette, de 1 à 0. C'est la jauge que l'équipe surveille.
        /// </summary>
        public float StructureRatio => _cartStructure == null ? 1f : _cartStructure.Structure.Ratio;

        /// <summary>
        /// La part de route parcourue, de 0 à 1. Mesurée sur ce qui a été fait et non sur ce qui
        /// reste : la charrette n'a pas de marche arrière, et une jauge qui reculerait mentirait.
        /// </summary>
        public float Progress
        {
            get
            {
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

            if (_cartStructure != null)
            {
                _cartStructure.Broken += OnCartBroken;
            }
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            // La route finie, ce qui court encore derrière n'a plus lieu d'être : le niveau se
            // regarde pendant cinq secondes avant le retour au hub, et pas au milieu d'une mêlée.
            _spawner?.Clear();
            _cart?.ReleaseHelm();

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

            // Plein gaz, cap droit : la charrette n'a ni barre ni conducteur, et c'est le niveau
            // lui-même qui la pousse. Passer par la commande de barre plutôt que par le transform
            // lui laisse son inertie, et le plateau continue d'emporter ceux qui s'y tiennent.
            _cart.SetHelmInput(1f, 0f);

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
        /// Lâche la vague suivante, plus fournie que la précédente. Les vagues sont comptées à la
        /// distance et non au temps : une équipe qui se bat mal n'avance pas moins vite, mais elle
        /// se retrouve avec la vague d'avant encore sur le dos quand la suivante arrive.
        /// </summary>
        private void LaunchWave()
        {
            _waveNumber++;
            _spawner?.SpawnWave(_firstWaveSize + (_waveNumber - 1) * _waveGrowth);
        }
    }
}
