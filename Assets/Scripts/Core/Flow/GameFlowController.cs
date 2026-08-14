using System;
using System.Collections.Generic;
using Donjon.Core.Economy;
using Donjon.Core.Levels;
using Donjon.Core.Net;
using Donjon.Core.Save;
using Donjon.Core.Session;
using Donjon.Gameplay.Player;
using Fusion;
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

        [Tooltip("Délai au-delà duquel un niveau démarre malgré un joueur qui n'a pas répondu.")]
        [SerializeField] private float _readinessTimeoutSeconds = 20f;

        [Tooltip("Temps laissé à l'équipe devant l'issue du niveau avant que le hub ne se charge.")]
        [SerializeField] private float _returnDelaySeconds = 5f;

        private static GameFlowController s_instance;

        private ISceneLoader _sceneLoader;
        private LevelOfferGenerator _offerGenerator;
        private SaveRepository _saveRepository;
        private LevelDefinition _currentLevel;
        private LevelController _currentController;
        private bool _isConfigured;

        private readonly LevelReadiness _readiness = new LevelReadiness();
        private float _waitDeadline;
        private float _returnAtTime;
        private bool _isReturning;

        /// <summary>
        /// Les rangs tirés pour l'offre courante, tels qu'ils sont partis sur le réseau. Retenus
        /// plutôt que recalculés : l'hôte doit pouvoir redire à un arrivant l'offre déjà affichée
        /// aux autres, et une offre retirée pour l'occasion en serait une autre.
        /// </summary>
        private readonly List<int> _offerPicks = new List<int>();

        /// <summary>Émis à chaque nouvelle offre, c'est-à-dire à chaque arrivée au hub.</summary>
        public event Action<LevelOffer> OfferChanged;

        /// <summary>
        /// Émis pendant l'attente des joueurs, avec le nombre de prêts puis l'effectif attendu.
        /// De quoi afficher « 2/4 » plutôt que de laisser croire à un blocage.
        /// </summary>
        public event Action<int, int> LevelReadinessChanged;

        /// <summary>Émis à l'issue d'un niveau, avec son issue et le montant effectivement versé.</summary>
        public event Action<LevelOutcome, int> LevelCompleted;

        public ProgressionState Progression { get; private set; }

        /// <summary>
        /// Le bilan de la partie en cours : ce qu'on aura tenté, tenu et gagné depuis qu'elle est
        /// ouverte. Il vit ici parce que la boucle est ce qui traverse les scènes — un compteur posé
        /// dans un niveau repartirait à zéro au premier retour au hub.
        /// </summary>
        public SessionTally Tally { get; } = new SessionTally();

        /// <summary>
        /// Ce qui fait voyager la cagnotte et les paliers. Exposé parce que le shop y passe : c'est
        /// par lui qu'un client demande un achat, et par lui qu'il apprend un refus.
        /// </summary>
        public ProgressionRelay ProgressionRelay { get; private set; }

        /// <summary>Le catalogue d'améliorations en vigueur, dont le shop tire ses lignes.</summary>
        public UpgradeCatalog UpgradeCatalog => _upgradeCatalog;

        /// <summary>Le catalogue de niveaux en vigueur, dont sont tirées les propositions.</summary>
        public LevelCatalog LevelCatalog => _levelCatalog;

        /// <summary>Le catalogue d'armes en vigueur, dont l'armurerie tire ses lignes.</summary>
        public WeaponCatalog WeaponCatalog => _weaponCatalog;

        public LevelOffer CurrentOffer { get; private set; }

        public LevelDefinition CurrentLevel => _currentLevel;

        public bool IsInLevel => _currentLevel != null;

        /// <summary>Vrai pendant le temps laissé devant l'issue, avant que le hub ne se charge.</summary>
        public bool IsReturningToHub => _isReturning;

        /// <summary>Secondes restantes avant le retour au hub, pour qui veut les afficher.</summary>
        public float ReturnCountdown => _isReturning ? Mathf.Max(0f, _returnAtTime - Time.time) : 0f;

        /// <summary>
        /// L'issue du dernier niveau et ce qu'elle a rapporté. Retenues en plus d'être émises :
        /// un affichage posé dans la scène du niveau n'existe pas encore quand la boucle démarre,
        /// et s'abonner à un événement déjà passé ne rattrape rien. Il lit, il ne guette pas.
        /// </summary>
        public LevelOutcome LastOutcome { get; private set; }

        public int LastReward { get; private set; }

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

            // La boucle écoute avant même d'être configurée : ces deux annonces peuvent arriver dès
            // la jonction, bien avant le premier niveau, et un abonnement pris plus tard les
            // manquerait sans que rien ne le signale.
            NetMessageRelay.Listen(NetMessageKind.IssueNiveau, OnOutcomeAnnounced);
            NetMessageRelay.Listen(NetMessageKind.OffreDuHub, OnOfferAnnounced);

            EnsureConfigured();
        }

        private void OnDestroy()
        {
            NetMessageRelay.Forget(NetMessageKind.IssueNiveau, OnOutcomeAnnounced);
            NetMessageRelay.Forget(NetMessageKind.OffreDuHub, OnOfferAnnounced);

            if (s_instance == this)
            {
                s_instance = null;
            }

            if (Progression != null)
            {
                Progression.UpgradePurchased -= OnProgressionChanged;
                Progression.RewardGranted -= OnRewardGranted;
            }

            ProgressionRelay?.Dispose();
            ProgressionRelay = null;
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

            ProgressionRelay?.Dispose();
            ProgressionRelay = new ProgressionRelay(Progression, _upgradeCatalog);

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

            // L'autorité se vérifie avant l'offre, et non après. Un client n'a rien à demander au
            // tableau de quêtes : le laisser y chercher d'abord lui faisait traverser un chemin qui
            // ne le concerne pas, et se plaindre d'une proposition manquante au lieu de se voir
            // rappeler que ce n'est pas lui qui lance.
            if (!Progression.HasHostAuthority)
            {
                Debug.LogWarning("GameFlowController : seul l'hôte peut lancer un niveau, demande ignorée.");
                return false;
            }

            if (CurrentOffer == null || !CurrentOffer.TryGet(difficulty, out LevelDefinition level))
            {
                Debug.LogWarning($"GameFlowController : aucune proposition pour le pool {difficulty}.");
                return false;
            }

            return TryStartLevel(level);
        }

        /// <summary>
        /// Lance un niveau nommé, sans passer par le tableau de quêtes.
        ///
        /// C'est le chemin qu'emprunte la fenêtre d'essai (F1). Il ne contourne aucune des gardes du
        /// chemin ordinaire — l'autorité de l'hôte, le niveau déjà en cours, l'attente de l'équipe —
        /// il contourne seulement le <b>tirage</b>, qui est précisément ce qui rend un défaut long à
        /// reproduire : le niveau qu'on veut voir n'est pas toujours celui que l'offre propose.
        /// </summary>
        public bool TryStartLevel(LevelDefinition level)
        {
            EnsureConfigured();

            if (level == null)
            {
                Debug.LogWarning("GameFlowController : aucun niveau à lancer.");
                return false;
            }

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

            _currentLevel = level;

            // L'attente s'ouvre avant le chargement : la scène peut être prête avant que l'appel
            // rende la main, et la première annonce de présence tomberait dans le vide.
            _readiness.BeginWait(level.SceneName);
            _waitDeadline = Time.time + _readinessTimeoutSeconds;

            _sceneLoader?.LoadScene(level.SceneName);
            return true;
        }

        /// <summary>
        /// Rattache le niveau chargé à la boucle. Appelée par le niveau lui-même quand sa scène
        /// est prête — ce qui signale du même coup que cette machine a fini de charger.
        ///
        /// Le niveau ne démarre pas pour autant : il attend que toute l'équipe y soit. Sans cela,
        /// le premier arrivé affronte seul les premières secondes pendant que les autres chargent
        /// encore, et un minuteur de niveau tourne déjà pour des joueurs qui ne voient rien.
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

            // Un client n'a jamais demandé ce niveau : c'est l'hôte qui l'a lancé, et sa boucle à
            // lui ne sait donc pas dans quoi elle vient d'entrer. Elle le reconnaît à la scène.
            // Sans cela, le niveau démarrait sans définition chez tout le monde sauf l'hôte : ni
            // bandeau d'issue, ni décompte de retour, et une machine qui se croyait au hub.
            _currentLevel ??= FindLevelByScene(_sceneLoader?.CurrentSceneName);

            GameSession session = GameSession.Instance;
            ReportPlayerReady(session?.LocalPlayer?.Id ?? "local");
        }

        /// <summary>
        /// Enregistre qu'un joueur a fini de charger le niveau, et le démarre quand tous y sont.
        ///
        /// Publique parce que le réseau devra l'appeler pour les joueurs distants : chaque machine
        /// signale son propre chargement, aucune ne peut le deviner pour une autre.
        /// </summary>
        public void ReportPlayerReady(string playerId)
        {
            if (!_readiness.IsWaiting)
            {
                // Hors attente, typiquement une scène de niveau ouverte directement dans
                // l'éditeur : le niveau démarre sans cérémonie plutôt que de rester inerte.
                _currentController?.BeginLevel(_currentLevel);
                return;
            }

            _readiness.Report(playerId);
            LevelReadinessChanged?.Invoke(_readiness.ReadyCount, ExpectedPlayerCount());
            TryBeginLevel();
        }

        private void TryBeginLevel()
        {
            if (_currentController == null || !_readiness.IsEveryoneReady(ExpectedPlayerCount()))
            {
                return;
            }

            _readiness.Clear();
            _currentController.BeginLevel(_currentLevel);
        }

        /// <summary>
        /// Combien de joueurs doivent répondre : cette machine, et elle seule.
        ///
        /// L'attente comptait les connectés, et c'était une attente qu'aucune réponse ne pouvait
        /// satisfaire : chaque machine ne signale son chargement qu'à sa propre boucle, et rien ne
        /// porte encore ce signal sur le réseau. L'hôte restait donc devant un niveau figé pendant
        /// les vingt secondes du garde-fou, à chaque lancement, avant de démarrer sans les autres.
        ///
        /// Attendre cette seule machine n'est pas un pis-aller : le changement de scène passe déjà
        /// par le simulateur, qui emmène tout le monde. Le jour où le chargement des uns devra
        /// vraiment retenir les autres, c'est un RPC qu'il faudra, et <see cref="ReportPlayerReady"/>
        /// est déjà écrite pour le recevoir.
        /// </summary>
        private static int ExpectedPlayerCount()
        {
            return 1;
        }

        private void Update()
        {
            if (_isReturning)
            {
                if (Time.time >= _returnAtTime)
                {
                    _isReturning = false;
                    ReturnToHub();
                }

                return;
            }

            if (!_readiness.IsWaiting || _currentController == null || Time.time < _waitDeadline)
            {
                return;
            }

            // Un joueur qui ne répond pas ne doit pas retenir les autres indéfiniment : mieux vaut
            // un niveau commencé sans lui qu'une équipe bloquée sur un écran vide.
            Debug.LogWarning(
                $"{nameof(GameFlowController)} : {_readiness.ReadyCount}/{ExpectedPlayerCount()} joueurs prêts "
                + $"après {_readinessTimeoutSeconds:0} s, le niveau démarre sans attendre les autres.");

            _readiness.Clear();
            _currentController.BeginLevel(_currentLevel);
        }

        /// <summary>
        /// Traite l'issue d'un niveau : verse la récompense sur une réussite, ne verse rien sur un
        /// échec, puis ramène l'équipe au hub dans les deux cas.
        ///
        /// Réservée à l'hôte. Une partie n'a qu'une issue, et deux machines qui la prononcent
        /// chacune de leur côté n'en prononcent pas la même : l'une voit tomber le dernier ennemi
        /// une image avant l'autre, l'une a son minuteur à zéro quand l'autre l'a encore à un
        /// dixième. Ce qui est décidé ici part par le canal, et les autres l'adoptent tel quel.
        /// </summary>
        public void HandleLevelOutcome(LevelOutcome outcome)
        {
            EnsureConfigured();

            if (!IsInLevel || !Progression.HasHostAuthority)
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

            AnnounceOutcome(outcome, granted);
            ApplyOutcome(outcome, granted);
        }

        /// <summary>
        /// Adopte l'issue que l'hôte vient de prononcer, et le montant qu'il dit avoir versé.
        ///
        /// Le montant n'est pas crédité ici : il ne sert qu'à écrire « +150 pièces » sous le
        /// bandeau. La cagnotte de cette machine est un reflet de celle de l'hôte, et c'est
        /// l'annonce d'économie qui la met à jour — une pièce ne doit avoir qu'une seule source,
        /// sinon elle finit comptée deux fois.
        /// </summary>
        public void AdoptOutcome(LevelOutcome outcome, int granted)
        {
            EnsureConfigured();

            if (!IsInLevel)
            {
                return;
            }

            ApplyOutcome(outcome, granted);
        }

        private void ApplyOutcome(LevelOutcome outcome, int granted)
        {
            ClearLevelState();

            LastOutcome = outcome;
            LastReward = granted;

            // Inscrit ici et non chez l'hôte : c'est le seul point que les deux empruntent — il
            // décide chez lui, l'adopte chez l'autre — et c'est donc le seul d'où le bilan sorte
            // identique sur les quatre écrans. Le compter côté hôte seul donnerait à un client un
            // récapitulatif vide au moment de quitter.
            Tally.Record(outcome, granted);

            LevelCompleted?.Invoke(outcome, granted);

            // Le hub ne se charge pas dans la seconde : une victoire qui coupe au noir à l'instant
            // où le dernier ennemi tombe se lit comme un plantage, et une équipe qui vient
            // d'échouer n'a jamais vu ce qui l'a tuée. Ces quelques secondes sont le seul moment où
            // le niveau se regarde plutôt qu'il ne se joue.
            if (_returnDelaySeconds <= 0f)
            {
                ReturnToHub();
                return;
            }

            _isReturning = true;
            _returnAtTime = Time.time + _returnDelaySeconds;
        }

        private void AnnounceOutcome(LevelOutcome outcome, int granted)
        {
            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)outcome);
            writer.WriteInt(granted);
            NetMessageRelay.Announce(NetMessageKind.IssueNiveau, 0u, writer);
        }

        private void OnOutcomeAnnounced(NetMessage message)
        {
            // L'hôte vient d'appliquer l'issue en la prononçant : la rejouer verserait son bandeau
            // deux fois et relancerait le décompte de retour.
            if (Progression != null && Progression.HasHostAuthority)
            {
                return;
            }

            NetReader reader = message.OpenPayload();
            byte outcome = reader.ReadByte();
            int granted = reader.ReadInt();

            if (!reader.IsIntact || !Enum.IsDefined(typeof(LevelOutcome), (int)outcome))
            {
                return;
            }

            AdoptOutcome((LevelOutcome)outcome, granted);
        }

        /// <summary>
        /// Referme la partie. Le niveau en cours est abandonné sans issue ni récompense — ni
        /// réussite, ni échec, il n'a pas eu lieu — et le relevé de la traversée repart de zéro.
        ///
        /// C'est ce que font les trois chemins qui ramènent au menu principal : le départ depuis le
        /// menu d'échappement, celui depuis le bilan, et la déconnexion d'un hôte qui s'en va. La
        /// boucle, elle, survit aux changements de scène — sans cette clôture, le niveau qu'on
        /// venait de quitter restait le niveau en cours, et le tableau de quêtes de la partie
        /// suivante refusait tout, « un niveau est déjà en cours », jusqu'à ce qu'on ferme le jeu.
        ///
        /// Le relevé s'efface ici et nulle part ailleurs, pour la même raison : la boucle ne meurt
        /// pas au retour au menu, et une deuxième traversée s'annoncerait avec les niveaux de la
        /// première sans que personne sache d'où viennent les chiffres.
        /// </summary>
        public void EndRun()
        {
            ClearLevelState();
            Tally.Reset();
        }

        /// <summary>
        /// Entre dans le hub et y retire une offre. Appelé par l'écran de session au démarrage,
        /// et à chaque retour de niveau.
        ///
        /// Le niveau en cours y est oublié quoi qu'il arrive : être au hub, c'est n'être dans aucun
        /// niveau. Le dire ici plutôt que sur chaque chemin qui y mène est ce qui garantit qu'aucun
        /// détour — un abandon, une reprise, un chemin qu'on n'a pas encore écrit — ne puisse
        /// ramener l'équipe au hub en lui laissant un niveau sur les bras.
        /// </summary>
        public void LoadHub()
        {
            EnsureConfigured();
            ClearLevelState();
            _sceneLoader?.LoadScene(_hubSceneName);
            RollNewOffer();
        }

        private void ClearLevelState()
        {
            _currentLevel = null;
            _readiness.Clear();
            _isReturning = false;

            if (_currentController != null)
            {
                _currentController.Finished -= OnLevelFinished;
                _currentController = null;
            }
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

        /// <summary>
        /// Retire trois propositions, une par pool. Appelé à chaque arrivée au hub.
        ///
        /// Un client ne tire rien : il attend celles de l'hôte, quitte à montrer un instant de plus
        /// celles d'avant. Le tableau de quêtes est ce qu'on regarde ensemble pour décider où aller,
        /// et deux tableaux différents font une conversation impossible — chacun nommant un niveau
        /// que l'autre ne voit pas. Il ne peut pas non plus s'en tirer un identique tout seul :
        /// l'offre se retire au retour d'un niveau, instant qu'aucune machine n'atteint en même
        /// temps que sa voisine.
        /// </summary>
        public void RollNewOffer()
        {
            if (_offerGenerator == null || Progression == null || !Progression.HasHostAuthority)
            {
                return;
            }

            CurrentOffer = _offerGenerator.Generate(_offerPicks);
            AnnounceOffer(PlayerRef.None);
            OfferChanged?.Invoke(CurrentOffer);
        }

        /// <summary>Adopte les propositions que l'hôte vient de tirer, désignées par leur rang.</summary>
        public void AdoptOffer(IReadOnlyList<int> picks)
        {
            if (_offerGenerator == null)
            {
                return;
            }

            CurrentOffer = _offerGenerator.Compose(picks);
            OfferChanged?.Invoke(CurrentOffer);
        }

        /// <summary>
        /// Remet à un arrivant l'état que la boucle tient déjà : l'offre affichée aux autres, la
        /// cagnotte et les paliers de l'équipe. Sans cela, celui qui rejoint une partie posée au hub
        /// y voit un tableau de quêtes vide et l'argent de sa dernière partie solo — jusqu'au retour
        /// du niveau suivant, c'est-à-dire jusqu'après en avoir manqué un.
        ///
        /// Appelée par le lanceur, seul objet du jeu à voir arriver quelqu'un.
        /// </summary>
        public void SendSessionStateTo(PlayerRef player)
        {
            if (Progression == null || !Progression.HasHostAuthority)
            {
                return;
            }

            AnnounceOffer(player);
            ProgressionRelay?.AnnounceStateTo(player);
        }

        /// <summary>
        /// Dit l'offre courante — à toute la table, ou au seul arrivant quand un joueur est nommé.
        /// </summary>
        private void AnnounceOffer(PlayerRef player)
        {
            if (_offerPicks.Count == 0)
            {
                return;
            }

            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)_offerPicks.Count);

            foreach (int pick in _offerPicks)
            {
                // Un pool vide voyage comme le rang qu'aucun catalogue n'a : c'est la place dans la
                // liste qui dit de quel pool il s'agit, et un pool sauté décalerait les suivants.
                writer.WriteByte(pick < 0 || pick > byte.MaxValue - 1 ? byte.MaxValue : (byte)pick);
            }

            if (player == PlayerRef.None)
            {
                NetMessageRelay.Announce(NetMessageKind.OffreDuHub, 0u, writer);
                return;
            }

            NetMessageRelay.SendTo(player, NetMessageKind.OffreDuHub, 0u, writer);
        }

        private void OnOfferAnnounced(NetMessage message)
        {
            if (Progression != null && Progression.HasHostAuthority)
            {
                return;
            }

            NetReader reader = message.OpenPayload();
            int count = reader.ReadByte();
            _offerPicks.Clear();

            for (int i = 0; i < count; i++)
            {
                byte pick = reader.ReadByte();
                _offerPicks.Add(pick == byte.MaxValue ? LevelOfferGenerator.NoPick : pick);
            }

            if (!reader.IsIntact)
            {
                return;
            }

            AdoptOffer(_offerPicks);
        }

        /// <summary>
        /// Retrouve dans le catalogue le niveau qui se joue dans cette scène. Rend null pour le hub
        /// et pour toute scène qui n'est pas un niveau, ce qui est la bonne réponse : on n'y est
        /// dans aucun.
        /// </summary>
        private LevelDefinition FindLevelByScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName) || _levelCatalog == null)
            {
                return null;
            }

            foreach (LevelDefinition level in _levelCatalog.Levels)
            {
                if (level != null && level.SceneName == sceneName)
                {
                    return level;
                }
            }

            return null;
        }

        private void EnsureConfigured()
        {
            if (_isConfigured)
            {
                return;
            }

            // L'emplacement ouvert au menu principal décide du fichier lu : la boucle ne connaît
            // qu'une progression à la fois, celle qu'on a choisi de reprendre.
            Configure(_levelCatalog, _upgradeCatalog, new SceneLoader(), SaveSlots.OpenActive());
        }

        private void OnLevelFinished(LevelController controller, LevelOutcome outcome)
        {
            HandleLevelOutcome(outcome);
        }

        private void OnProgressionChanged(UpgradeKey key) => SaveProgression();

        private void OnRewardGranted(int amount) => SaveProgression();

        private void SaveProgression()
        {
            // La sauvegarde est celle de l'hôte, et de lui seul : la progression d'un client est le
            // reflet de la sienne, et l'écrire sur le disque remplacerait la partie solo de celui
            // qui vient jouer chez un ami par l'avancement de son ami. Ce garde ne fait aujourd'hui
            // que redire ce que ProgressionState refuse déjà — les deux événements qui mènent ici
            // ne partent que chez l'hôte — mais c'est le genre de règle qui doit être écrite là où
            // elle s'applique.
            if (Progression == null || !Progression.HasHostAuthority)
            {
                return;
            }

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
