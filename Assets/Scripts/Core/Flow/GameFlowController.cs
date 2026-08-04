using System;
using Donjon.Core.Economy;
using Donjon.Core.Levels;
using Donjon.Core.Save;
using Donjon.Core.Session;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Core.Flow
{
    /// <summary>
    /// Le chef d'orchestre de la boucle : hub, lancement d'un niveau, issue, récompense, retour au hub.
    /// C'est le seul endroit où l'autorité de l'hôte s'applique au choix du niveau, et le seul
    /// qui déclenche l'écriture de la sauvegarde. La boucle n'a pas de fin.
    /// </summary>
    public class GameFlowController : MonoBehaviour
    {
        [Header("Catalogues")]
        [SerializeField] private LevelCatalog _levelCatalog;
        [SerializeField] private UpgradeCatalog _upgradeCatalog;

        // Table de consultation de l'armurerie, sans effet sur la boucle : d'où son absence de
        // Configure, qui ne prend que ce dont le déroulement d'une partie dépend.
        [SerializeField] private WeaponCatalog _weaponCatalog;

        [Header("Scènes")]
        [SerializeField] private string _hubSceneName = "Hub";

        private static GameFlowController s_instance;

        private ISceneLoader _sceneLoader;
        private LevelOfferGenerator _offerGenerator;
        private SaveRepository _saveRepository;
        private LevelDefinition _currentLevel;
        private LevelController _currentController;
        private bool _isConfigured;

        /// <summary>Émis à chaque nouvelle offre, c'est-à-dire à chaque arrivée au hub.</summary>
        public event Action<LevelOffer> OfferChanged;

        /// <summary>Émis à l'issue d'un niveau, avec son issue et le montant effectivement versé.</summary>
        public event Action<LevelOutcome, int> LevelCompleted;

        public ProgressionState Progression { get; private set; }

        /// <summary>Le catalogue d'améliorations en vigueur, dont le shop tire ses lignes.</summary>
        public UpgradeCatalog UpgradeCatalog => _upgradeCatalog;

        /// <summary>Le catalogue de niveaux en vigueur, dont sont tirées les propositions.</summary>
        public LevelCatalog LevelCatalog => _levelCatalog;

        /// <summary>Le catalogue d'armes en vigueur, dont l'armurerie tire ses lignes.</summary>
        public WeaponCatalog WeaponCatalog => _weaponCatalog;

        public LevelOffer CurrentOffer { get; private set; }

        public LevelDefinition CurrentLevel => _currentLevel;

        public bool IsInLevel => _currentLevel != null;

        /// <summary>La boucle vivante, ou null tant que la partie n'a pas démarré.</summary>
        public static GameFlowController Instance => s_instance;

        private void Awake()
        {
            if (s_instance != null && s_instance != this)
            {
                Destroy(gameObject);
                return;
            }

            s_instance = this;

            if (Application.isPlaying)
            {
                DontDestroyOnLoad(gameObject);
            }

            EnsureConfigured();
        }

        private void OnDestroy()
        {
            if (s_instance == this)
            {
                s_instance = null;
            }

            if (Progression != null)
            {
                Progression.UpgradePurchased -= OnProgressionChanged;
                Progression.RewardGranted -= OnRewardGranted;
            }
        }

        /// <summary>
        /// Câble la boucle. Appelée par le montage et par les tests, qui fournissent un chargeur de
        /// scène factice et une graine fixe pour rendre le tirage reproductible.
        /// </summary>
        public void Configure(
            LevelCatalog levelCatalog,
            UpgradeCatalog upgradeCatalog,
            ISceneLoader sceneLoader,
            SaveRepository saveRepository = null,
            Func<bool> hasHostAuthority = null,
            System.Random random = null)
        {
            _levelCatalog = levelCatalog;
            _upgradeCatalog = upgradeCatalog;
            _sceneLoader = sceneLoader;
            _saveRepository = saveRepository;
            _offerGenerator = new LevelOfferGenerator(_levelCatalog, random);

            // Un catalogue absent ne fait rien tomber, il vide la boucle : trois propositions
            // sans niveau au hub, un shop sans ligne, une armurerie sans arme. Le dire ici évite
            // de chercher la panne dans l'interface, qui ne fait qu'afficher ce qu'elle reçoit.
            if (_levelCatalog == null)
            {
                Debug.LogError($"{nameof(GameFlowController)} : aucun catalogue de niveaux, l'offre du hub restera vide.");
            }

            if (_upgradeCatalog == null)
            {
                Debug.LogError($"{nameof(GameFlowController)} : aucun catalogue d'améliorations, le shop restera vide.");
            }

            Progression = new ProgressionState(_upgradeCatalog, hasHostAuthority ?? DefaultHostAuthority);
            Progression.UpgradePurchased += OnProgressionChanged;
            Progression.RewardGranted += OnRewardGranted;

            LoadProgression();
            _isConfigured = true;
            RollNewOffer();
        }

        /// <summary>
        /// Lance un niveau de l'offre courante. Réservé à l'hôte : une demande d'un client est
        /// ignorée et signalée, sans qu'aucune scène ne soit chargée.
        /// </summary>
        public bool TryStartLevel(Difficulty difficulty)
        {
            EnsureConfigured();

            if (!Progression.HasHostAuthority)
            {
                Debug.LogWarning("GameFlowController : seul l'hôte peut lancer un niveau, demande ignorée.");
                return false;
            }

            if (IsInLevel)
            {
                Debug.LogWarning("GameFlowController : un niveau est déjà en cours, demande ignorée.");
                return false;
            }

            if (CurrentOffer == null || !CurrentOffer.TryGet(difficulty, out LevelDefinition level))
            {
                Debug.LogWarning($"GameFlowController : aucune proposition pour le pool {difficulty}.");
                return false;
            }

            _currentLevel = level;
            _sceneLoader?.LoadScene(level.SceneName);
            return true;
        }

        /// <summary>
        /// Rattache le niveau chargé à la boucle et le démarre. Appelée par le niveau lui-même
        /// quand sa scène est prête.
        /// </summary>
        public void RegisterLevelController(LevelController controller)
        {
            if (controller == null)
            {
                return;
            }

            if (_currentController != null)
            {
                _currentController.Finished -= OnLevelFinished;
            }

            _currentController = controller;
            _currentController.Finished += OnLevelFinished;
            _currentController.BeginLevel(_currentLevel);
        }

        /// <summary>
        /// Traite l'issue d'un niveau : verse la récompense sur une réussite, ne verse rien sur un
        /// échec, puis ramène l'équipe au hub dans les deux cas.
        /// </summary>
        public void HandleLevelOutcome(LevelOutcome outcome)
        {
            EnsureConfigured();

            if (!IsInLevel)
            {
                return;
            }

            int granted = 0;

            if (outcome == LevelOutcome.Reussite)
            {
                int reward = LevelReward.ForDifficulty(_currentLevel.Difficulty);

                if (Progression.TryGrantReward(reward))
                {
                    granted = reward;
                }
            }

            _currentLevel = null;

            if (_currentController != null)
            {
                _currentController.Finished -= OnLevelFinished;
                _currentController = null;
            }

            LevelCompleted?.Invoke(outcome, granted);
            ReturnToHub();
        }

        /// <summary>
        /// Entre dans le hub et y retire une offre. Appelé par l'écran de session au démarrage,
        /// et à chaque retour de niveau.
        /// </summary>
        public void LoadHub()
        {
            EnsureConfigured();
            _sceneLoader?.LoadScene(_hubSceneName);
            RollNewOffer();
        }

        private void ReturnToHub()
        {
            // Le hub remet l'équipe debout : un échec ne coûte ni argent ni progression,
            // et la run repart sans condition de fin.
            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player != null)
                {
                    player.ResetForHub();
                }
            }

            LoadHub();
        }

        /// <summary>Retire trois propositions, une par pool. Appelé à chaque arrivée au hub.</summary>
        public void RollNewOffer()
        {
            if (_offerGenerator == null)
            {
                return;
            }

            CurrentOffer = _offerGenerator.Generate();
            OfferChanged?.Invoke(CurrentOffer);
        }

        private void EnsureConfigured()
        {
            if (_isConfigured)
            {
                return;
            }

            Configure(_levelCatalog, _upgradeCatalog, new SceneLoader(), new SaveRepository());
        }

        private void OnLevelFinished(LevelController controller, LevelOutcome outcome)
        {
            HandleLevelOutcome(outcome);
        }

        private void OnProgressionChanged(UpgradeKey key) => SaveProgression();

        private void OnRewardGranted(int amount) => SaveProgression();

        private void SaveProgression()
        {
            // Écriture après un versement ou un achat, jamais à chaque image.
            _saveRepository?.TrySave(SaveData.From(Progression, _upgradeCatalog));
        }

        private void LoadProgression()
        {
            if (_saveRepository == null || !_saveRepository.TryLoad(out SaveData data))
            {
                return;
            }

            data.ApplyTo(Progression);
        }

        private static bool DefaultHostAuthority()
        {
            GameSession session = GameSession.Instance;

            // Hors session, typiquement au montage dans l'éditeur, la machine fait autorité :
            // sinon rien ne serait jouable tant que l'écran de session n'a pas tourné.
            return session == null || session.HasHostAuthority;
        }
    }
}
