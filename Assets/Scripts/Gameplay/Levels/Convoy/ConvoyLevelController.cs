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
    /// La charrette est increvable, et c'est délibéré. Une charrette à points de structure aurait
    /// demandé à l'équipe de la défendre elle plutôt que de se défendre soi, et le niveau se serait
    /// joué en cercle autour d'un objet immobile. Ce qu'on peut perdre ici, c'est l'équipe.
    /// </summary>
    public class ConvoyLevelController : LevelController
    {
        [Header("Charrette")]
        [SerializeField] private ShipController _cart;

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
        private int _waveNumber;

        /// <summary>Numéro de la dernière vague lâchée, à partir de 1.</summary>
        public int WaveNumber => _waveNumber;

        protected override void OnLevelStarted()
        {
            if (_cart == null || _finish == null)
            {
                Debug.LogWarning($"{nameof(ConvoyLevelController)} : charrette ou arrivée non assignée.");
                ReportFailure();
                return;
            }

            _waveNumber = 0;
            _lastWavePosition = _cart.transform.position;
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            // La route finie, ce qui court encore derrière n'a plus lieu d'être : le niveau se
            // regarde pendant cinq secondes avant le retour au hub, et pas au milieu d'une mêlée.
            _spawner?.Clear();
            _cart?.ReleaseHelm();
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
