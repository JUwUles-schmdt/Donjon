using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Donjon.Core.Flow;
using Donjon.Core.Session;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

namespace Donjon.Core.Net
{
    /// <summary>
    /// La porte d'entrée du réseau : héberge une partie ou en rejoint une par son code, et relaie
    /// les arrivées et départs à <see cref="GameSession"/>.
    ///
    /// C'est le seul objet du jeu qui connaisse <see cref="NetworkRunner"/>. Tout le reste continue
    /// de raisonner en <see cref="SessionPlayer"/>, si bien que la session, l'économie et
    /// l'interface n'ont pas à savoir qu'il y a un réseau derrière.
    /// </summary>
    [RequireComponent(typeof(GameSession))]
    public class NetworkLauncher : MonoBehaviour, INetworkRunnerCallbacks
    {
        /// <summary>Longueur du code de salon tiré pour une partie hébergée.</summary>
        public const int CodeLength = 5;

        // Sans I, O, 0 ni 1 : un code se lit à voix haute ou se recopie d'une capture d'écran,
        // et ces quatre caractères se confondent deux à deux dans la plupart des polices.
        private const string CodeAlphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        [Tooltip("Ce qui relève les intentions de cette machine. Posé sur la même amorce.")]
        [SerializeField] private LocalInputSource _inputSource;

        [Tooltip("La scène où sont renvoyés les joueurs quand la partie se ferme sous eux.")]
        [SerializeField] private string _mainMenuSceneName = "MainMenu";

        [Tooltip("Ce qui fait naître les avatars. Posé sur la même amorce.")]
        [SerializeField] private PlayerSpawner _spawner;

        private NetworkRunner _runner;
        private bool _isStarting;

        /// <summary>Vrai une fois qu'une scène de jeu a été chargée pour toute la partie.</summary>
        private bool _hasEnteredPlay;

        /// <summary>Émis à chaque changement d'état de la connexion, avec un message affichable.</summary>
        public event Action<NetworkStatus, string> StatusChanged;

        public static NetworkLauncher Instance { get; private set; }

        public NetworkStatus Status { get; private set; } = NetworkStatus.Hors;

        /// <summary>Le code du salon en cours, vide tant qu'aucune partie n'est ouverte.</summary>
        public string SessionCode { get; private set; } = string.Empty;

        /// <summary>Vrai quand cette machine héberge la partie, et donc fait autorité.</summary>
        public bool IsHost => _runner != null && _runner.IsServer;

        /// <summary>
        /// Le simulateur en cours, ou null hors ligne. Exposé pour que le chargement de scène
        /// puisse passer par lui : en partie, c'est l'hôte qui emmène tout le monde, et Unity ne
        /// sait pas faire cela tout seul.
        /// </summary>
        public NetworkRunner Runner => _runner;

        public bool IsConnected => Status == NetworkStatus.Connecte;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }

            Instance = this;

            // Les deux vivent sur la même amorce : les retrouver ici évite de les câbler à la main
            // et de laisser la partie muette si le montage en oublie un.
            _inputSource ??= GetComponent<LocalInputSource>();
            _spawner ??= GetComponent<PlayerSpawner>();

            NetMessageRelay.Listen(NetMessageKind.Graine, OnSeedReceived);
        }

        private void OnDestroy()
        {
            NetMessageRelay.Forget(NetMessageKind.Graine, OnSeedReceived);

            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>
        /// La fin de l'image, où tout ce que le jeu a produit part en un seul envoi par destinataire.
        ///
        /// Ici et pas ailleurs : c'est le dernier moment où l'on est sûr que le pas de simulation et
        /// les composants d'affichage ont dit tout ce qu'ils avaient à dire. Vider plus tôt scinderait
        /// une même image en deux paquets, ce que tout le groupement cherche à éviter ; le faire dans
        /// chaque producteur reviendrait à ne pas grouper du tout.
        /// </summary>
        private void LateUpdate()
        {
            NetMessageRelay.Flush();
        }

        /// <summary>
        /// La graine de la partie arrive de l'hôte. Elle est adoptée telle quelle : c'est elle qui
        /// rend identiques, sur toutes les machines, le tracé du dédale, la composition des vagues et
        /// l'offre de niveaux, sans que rien de tout cela n'ait à voyager.
        /// </summary>
        private void OnSeedReceived(NetMessage message)
        {
            NetReader reader = message.OpenPayload();
            int seed = reader.ReadInt();

            if (reader.IsIntact)
            {
                GameSession.Instance?.ApplySeed(seed);
            }
        }

        /// <summary>
        /// Ouvre une partie et rend le code que les autres devront saisir. Le code est tiré ici et
        /// non demandé au joueur : deux hôtes qui choisiraient le même mot se retrouveraient dans
        /// la même partie sans l'avoir voulu.
        /// </summary>
        public async Task<string> Heberger()
        {
            string code = GenerateCode();
            bool started = await StartRunner(GameMode.Host, code);
            return started ? code : string.Empty;
        }

        /// <summary>Rejoint la partie portant ce code. Un code inconnu échoue sans rien casser.</summary>
        public async Task<bool> Rejoindre(string code)
        {
            if (string.IsNullOrWhiteSpace(code))
            {
                SetStatus(NetworkStatus.Echec, "Entre le code de la partie.");
                return false;
            }

            return await StartRunner(GameMode.Client, code.Trim().ToUpperInvariant());
        }

        /// <summary>Quitte la partie et remet la session à zéro.</summary>
        public async Task Quitter()
        {
            if (_runner == null)
            {
                return;
            }

            // false, et surtout pas le défaut : Shutdown() détruit sinon le GameObject qui porte
            // le runner — ici l'amorce, avec la session et la boucle de jeu dessus. Quitter une
            // partie emporterait le jeu entier.
            await _runner.Shutdown(false);
            AbandonRunner(GetComponent<NetworkSceneManagerDefault>());
            _hasEnteredPlay = false;
            SessionCode = string.Empty;
            SetStatus(NetworkStatus.Hors, string.Empty);
        }

        private async Task<bool> StartRunner(GameMode mode, string sessionName)
        {
            if (_isStarting || _runner != null)
            {
                SetStatus(Status, "Une partie est déjà en cours.");
                return false;
            }

            _isStarting = true;
            SetStatus(NetworkStatus.Connexion, mode == GameMode.Host ? "Ouverture de la partie…" : "Connexion…");

            // L'amorce est nettoyée de ce qu'une tentative précédente y a laissé, et tout de suite
            // plutôt qu'à la fin de l'image : la destruction ordinaire d'Unity est différée, et un
            // code mal recopié laissait donc son simulateur mort en place. La tentative suivante en
            // ajoutait un second par-dessus, Fusion refusait de démarrer sur une machine qui en
            // portait déjà un, et l'écran donnait l'impression de ne plus lire le champ.
            CleanUpRunnerComponents();

            _runner = gameObject.AddComponent<NetworkRunner>();
            _runner.AddCallbacks(this);

            // Chaque machine fournit les entrées de son propre avatar ; l'hôte simule le reste.
            _runner.ProvideInput = true;

            NetworkSceneManagerDefault sceneManager = gameObject.AddComponent<NetworkSceneManagerDefault>();

            // Avant StartGame, et non après : Fusion signale l'arrivée du joueur hôte sans
            // attendre que l'appel rende la main, et la session doit déjà être en mode réseau
            // pour l'accueillir — sinon le premier connecté est perdu.
            GameSession.Instance?.BeginNetworkSession(mode == GameMode.Host);

            StartGameResult result;

            try
            {
                result = await _runner.StartGame(new StartGameArgs
                {
                    GameMode = mode,
                    SessionName = sessionName,
                    PlayerCount = GameSession.MaxPlayers,
                    SceneManager = sceneManager,

                    // Un client ne doit jamais créer la partie qu'il croit rejoindre : sans ce garde,
                    // un code mal recopié ouvrirait un salon vide au lieu de signaler l'erreur.
                    EnableClientSessionCreation = false
                });
            }
            catch (Exception exception)
            {
                // Une exception laissée passer ne remonterait nulle part : l'appelant est un
                // gestionnaire de clic, et l'écran resterait bloqué sur « Connexion… » avec ses
                // deux boutons éteints. Elle vaut un échec ordinaire, dont on peut se relever.
                Debug.LogError($"{nameof(NetworkLauncher)} : démarrage interrompu — {exception}");
                AbandonRunner(sceneManager);
                SetStatus(NetworkStatus.Echec, "Connexion impossible.");
                return false;
            }
            finally
            {
                _isStarting = false;
            }

            if (!result.Ok)
            {
                AbandonRunner(sceneManager);
                SetStatus(NetworkStatus.Echec, TranslateFailure(mode, result));
                return false;
            }

            SessionCode = sessionName;
            SetStatus(
                NetworkStatus.Connecte,
                mode == GameMode.Host
                    ? $"Partie ouverte — code {sessionName}"
                    : "Connecté — l'hôte lance la partie.");
            return true;
        }

        /// <summary>
        /// Défait ce qu'un démarrage raté a laissé derrière lui. La session repasse en solo :
        /// sans ça elle resterait en mode réseau sans réseau, composition vide et sans autorité,
        /// et le joueur ne pourrait plus rien lancer après un simple code mal recopié.
        /// </summary>
        private void AbandonRunner(NetworkSceneManagerDefault sceneManager)
        {
            GameSession.Instance?.EndNetworkSession();
            _runner = null;
            CleanUpRunnerComponents();
        }

        /// <summary>
        /// Retire de l'amorce les simulateurs morts qu'une tentative précédente y a laissés.
        ///
        /// Sur-le-champ et non à la fin de l'image : c'est la seule façon de garantir qu'une
        /// nouvelle tentative parte d'une amorce vierge, quel que soit l'ordre dans lequel Fusion a
        /// annoncé l'arrêt de la précédente.
        ///
        /// Un simulateur encore en marche n'y touche pas, et le garde est indispensable : détruire
        /// un <see cref="NetworkRunner"/> vivant lui fait fermer sa connexion — c'est le
        /// « DisconnectByClientLogic » du journal — et coupe la partie sous les joueurs.
        /// </summary>
        private void CleanUpRunnerComponents()
        {
            foreach (NetworkRunner runner in GetComponents<NetworkRunner>())
            {
                if (runner == null || runner.IsRunning || runner == _runner)
                {
                    continue;
                }

                DestroyImmediate(runner);
            }

            // Le gestionnaire de scènes ne part qu'avec le dernier simulateur : c'est lui qui porte
            // le chargement en cours, et le retirer sous une partie vivante laisserait les clients
            // sans moyen de suivre l'hôte.
            if (GetComponent<NetworkRunner>() != null)
            {
                return;
            }

            foreach (NetworkSceneManagerDefault manager in GetComponents<NetworkSceneManagerDefault>())
            {
                DestroyImmediate(manager);
            }
        }

        /// <summary>
        /// Traduit un échec de démarrage. Le message de Fusion est technique et en anglais ;
        /// le joueur, lui, a besoin de savoir s'il doit vérifier son code ou sa connexion.
        /// </summary>
        private static string TranslateFailure(GameMode mode, StartGameResult result)
        {
            if (mode == GameMode.Client && result.ShutdownReason == ShutdownReason.GameNotFound)
            {
                return "Aucune partie avec ce code.";
            }

            if (result.ShutdownReason == ShutdownReason.GameIsFull)
            {
                return $"Cette partie est complète ({GameSession.MaxPlayers} joueurs).";
            }

            // Un App Id vide n'a pas de code d'arrêt à lui : Photon le refuse à l'authentification,
            // comme une clé invalide. C'est de loin la cause la plus probable en développement.
            if (result.ShutdownReason == ShutdownReason.InvalidAuthentication)
            {
                return "App Id Photon absent ou invalide : renseigne-le dans le Fusion Hub.";
            }

            Debug.LogError($"{nameof(NetworkLauncher)} : démarrage refusé ({result.ShutdownReason}) — {result.ErrorMessage}");
            return "Connexion impossible.";
        }

        private static string GenerateCode()
        {
            char[] code = new char[CodeLength];

            for (int i = 0; i < CodeLength; i++)
            {
                code[i] = CodeAlphabet[UnityEngine.Random.Range(0, CodeAlphabet.Length)];
            }

            return new string(code);
        }

        private void SetStatus(NetworkStatus status, string message)
        {
            Status = status;
            StatusChanged?.Invoke(status, message);
        }

        // --- INetworkRunnerCallbacks -------------------------------------------------------

        /// <summary>
        /// Un joueur rejoint. C'est ici, et nulle part ailleurs, que la composition de la session
        /// est décidée : la liste locale des joueurs n'est plus fabriquée par l'interface, elle
        /// reflète les connectés.
        /// </summary>
        public void OnPlayerJoined(NetworkRunner runner, PlayerRef player)
        {
            GameSession.Instance?.OnNetworkPlayerJoined(player.PlayerId, player == runner.LocalPlayer);

            // La graine part dès l'arrivée, bien avant le premier niveau : un client doit l'avoir en
            // main au moment où il bâtira son dédale, et ce moment-là ne se rattrape pas.
            SendSeedTo(runner, player);

            // Les pseudos se croisent ici : celui qui vient d'arriver dit le sien à la table, et
            // l'hôte lui remet ceux qu'il connaît déjà. Rien ne redit un nom qui n'a pas changé, et
            // c'est donc le seul moment où les deux sens ont lieu.
            if (player == runner.LocalPlayer)
            {
                GameSession.Instance?.AnnounceLocalName();
            }
            else if (runner.IsServer)
            {
                GameSession.Instance?.SendRosterTo(player);
            }

            // Puis ce que la boucle tient déjà : l'offre du hub, la cagnotte, les paliers. Rien de
            // tout cela ne se redit ensuite de soi-même — l'offre au retour d'un niveau, l'économie
            // au premier gain — et un arrivant resterait donc devant un tableau de quêtes vide et
            // une cagnotte à zéro jusque-là.
            if (runner.IsServer && player != runner.LocalPlayer)
            {
                GameFlowController.Instance?.SendSessionStateTo(player);
            }

            // Un avatar n'est posé qu'une fois la partie entrée dans une scène jouable. Avant, il
            // naîtrait sur l'écran de session, et serait emporté par le premier chargement.
            if (_hasEnteredPlay)
            {
                _spawner?.SpawnFor(runner, player);
            }
        }

        /// <summary>
        /// Remet à un arrivant la graine de la partie. À lui seul, et non à la table : les autres
        /// l'ont déjà, et la répéter les ferait repartir à zéro dans leurs suites de tirages.
        /// </summary>
        private void SendSeedTo(NetworkRunner runner, PlayerRef player)
        {
            GameSession session = GameSession.Instance;

            if (session == null || !runner.IsServer || player == runner.LocalPlayer)
            {
                return;
            }

            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteInt(session.Seed);
            NetMessageRelay.SendTo(player, NetMessageKind.Graine, 0u, writer);
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            GameSession.Instance?.OnNetworkPlayerLeft(player.PlayerId);
            _spawner?.DespawnFor(runner, player);
        }

        /// <summary>
        /// L'hôte a fermé la partie, ou la connexion est tombée.
        ///
        /// La partie s'arrête pour tout le monde, et il n'y a pas moyen de faire autrement en l'état :
        /// c'est l'hôte qui simule, et son départ emporte le monde avec lui. Ce qu'on peut faire, et
        /// qui n'était pas fait, c'est de raccompagner proprement — le niveau est abandonné, le menu
        /// principal se charge, et l'écran dit pourquoi. Sans cela l'équipe restait dans un niveau
        /// mort, à jouer contre des ennemis que plus personne ne simulait.
        /// </summary>
        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
        {
            Debug.LogWarning($"{nameof(NetworkLauncher)} : déconnecté de l'hôte ({reason}).");

            GameSession.Instance?.EndNetworkSession();
            Flow.GameFlowController.Instance?.AbandonLevel();
            SetStatus(NetworkStatus.Hors, "L'hôte a quitté la partie.");

            // Le retour au menu ne vaut que pour qui était en jeu. Une déconnexion survenue avant
            // d'y entrer — un salon quitté depuis l'écran de session — n'a aucune raison de recharger
            // une scène : celle où l'on se trouve est déjà la bonne, et la recharger sous une partie
            // qui démarre est le meilleur moyen d'en casser une deuxième.
            if (_hasEnteredPlay && !string.IsNullOrEmpty(_mainMenuSceneName))
            {
                UnityEngine.SceneManagement.SceneManager.LoadScene(_mainMenuSceneName);
            }
        }

        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            Debug.LogWarning($"{nameof(NetworkLauncher)} : simulateur arrêté ({shutdownReason}).");

            // L'arrêt d'un simulateur qui n'est plus le nôtre ne regarde plus personne : celui d'une
            // tentative ratée peut être annoncé après qu'une nouvelle a démarré, et il emporterait
            // alors la partie qui vient de s'ouvrir.
            if (_runner != null && runner != _runner)
            {
                return;
            }

            GameSession.Instance?.EndNetworkSession();

            // Le simulateur et son gestionnaire de scènes sont retirés de l'amorce, et pas seulement
            // oubliés. Un arrêt qui ne vient pas de nous — l'hôte qui ferme, une connexion perdue —
            // les laissait accrochés là, morts, et la partie suivante en ajoutait un second.
            _runner = null;
            CleanUpRunnerComponents();

            // La partie suivante repart de l'écran de session : sans cette remise à zéro, le premier
            // joueur à rejoindre recevrait un avatar posé sur cet écran-là, qu'aucun niveau n'a
            // encore remplacé.
            _hasEnteredPlay = false;
            SessionCode = string.Empty;

            // Un échec déjà annoncé garde son message : c'est lui qui dit au joueur que son code
            // n'existe pas. L'arrêt qui suit le remplaçait par du vide, et l'écran redevenait muet
            // au moment précis où il avait quelque chose à dire.
            if (Status != NetworkStatus.Echec)
            {
                SetStatus(NetworkStatus.Hors, string.Empty);
            }
        }

        public void OnConnectFailed(NetworkRunner runner, NetAddress remoteAddress, NetConnectFailedReason reason)
        {
            GameSession.Instance?.EndNetworkSession();
            SetStatus(NetworkStatus.Echec, "Connexion refusée.");
        }

        public void OnConnectedToServer(NetworkRunner runner)
        {
        }

        /// <summary>
        /// Le simulateur réclame les intentions de cette machine. Il les réclame à sa cadence et
        /// non à celle de l'affichage : c'est pour cela que la source les cumule au lieu de les
        /// lire à l'instant.
        /// </summary>
        public void OnInput(NetworkRunner runner, NetworkInput input)
        {
            if (_inputSource != null)
            {
                input.Set(_inputSource.Read());
            }
        }

        public void OnInputMissing(NetworkRunner runner, PlayerRef player, NetworkInput input)
        {
        }

        public void OnConnectRequest(NetworkRunner runner, NetworkRunnerCallbackArgs.ConnectRequest request, byte[] token)
        {
        }

        public void OnUserSimulationMessage(NetworkRunner runner, SimulationMessagePtr message)
        {
        }

        public void OnSessionListUpdated(NetworkRunner runner, List<SessionInfo> sessionList)
        {
        }

        public void OnCustomAuthenticationResponse(NetworkRunner runner, Dictionary<string, object> data)
        {
        }

        public void OnHostMigration(NetworkRunner runner, HostMigrationToken hostMigrationToken)
        {
        }

        /// <summary>
        /// Un paquet hors simulation arrive. C'est par là que passe tout ce que les machines d'une
        /// partie ont à se dire : le lanceur n'en comprend rien, il le remet au canal, qui saura à
        /// quelle famille de jeu revient chaque message qu'il y trouve.
        /// </summary>
        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data)
        {
            NetMessageRelay.Dispatch(runner, player, key, data);
        }

        public void OnReliableDataProgress(NetworkRunner runner, PlayerRef player, ReliableKey key, float progress)
        {
        }

        /// <summary>
        /// La scène est chargée sur toutes les machines. C'est le seul moment sûr pour poser les
        /// avatars : plus tôt, une machine encore en chargement les recevrait dans la scène
        /// qu'elle est en train de quitter.
        /// </summary>
        public void OnSceneLoadDone(NetworkRunner runner)
        {
            _hasEnteredPlay = true;
            _spawner?.RespawnAll(runner);
        }

        public void OnSceneLoadStart(NetworkRunner runner)
        {
        }

        public void OnObjectEnterAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
        {
        }

        public void OnObjectExitAOI(NetworkRunner runner, NetworkObject obj, PlayerRef player)
        {
        }
    }
}
