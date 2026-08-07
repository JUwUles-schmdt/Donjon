using System.Collections.Generic;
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
        [SerializeField] private float _metersBetweenWaves = 45f;

        [Tooltip("Nombre d'assaillants de la première vague.")]
        [SerializeField] private int _firstWaveSize = 2;

        [Tooltip("Ce que chaque vague ajoute à la précédente.")]
        [SerializeField] private int _waveGrowth = 1;

        [Tooltip("À quelle distance de la charrette un assaillant l'arrête. Mesurée depuis sa caisse.")]
        [SerializeField] private float _holdReach = 1f;

        private Vector3 _lastWavePosition;
        private Vector3 _startPosition;
        private Collider _cartBody;
        private float _routeLength;
        private int _waveNumber;
        private bool _isHeld;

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

            // Cap droit, et plein gaz tant que la voie est libre : la charrette n'a ni barre ni
            // conducteur, et c'est le niveau lui-même qui la pousse. Passer par la commande de barre
            // plutôt que par le transform lui laisse son inertie, et le plateau continue d'emporter
            // ceux qui s'y tiennent — y compris pendant qu'elle s'immobilise, ce qu'un arrêt sec
            // aurait fait glisser sous leurs pieds.
            _isHeld = IsHeldBack();
            _cart.SetHelmInput(_isHeld ? 0f : 1f, 0f);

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
