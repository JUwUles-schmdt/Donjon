using System;
using System.Collections.Generic;
using System.Threading.Tasks;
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
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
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
            Destroy(sceneManager);
            Destroy(_runner);
            _runner = null;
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

            // Un avatar n'est posé qu'une fois la partie entrée dans une scène jouable. Avant, il
            // naîtrait sur l'écran de session, et serait emporté par le premier chargement.
            if (_hasEnteredPlay)
            {
                _spawner?.SpawnFor(runner, player);
            }
        }

        public void OnPlayerLeft(NetworkRunner runner, PlayerRef player)
        {
            GameSession.Instance?.OnNetworkPlayerLeft(player.PlayerId);
            _spawner?.DespawnFor(runner, player);
        }

        public void OnDisconnectedFromServer(NetworkRunner runner, NetDisconnectReason reason)
        {
            GameSession.Instance?.EndNetworkSession();
            SetStatus(NetworkStatus.Hors, "L'hôte a quitté la partie.");
        }

        public void OnShutdown(NetworkRunner runner, ShutdownReason shutdownReason)
        {
            GameSession.Instance?.EndNetworkSession();
            _runner = null;
            SessionCode = string.Empty;
            SetStatus(NetworkStatus.Hors, string.Empty);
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

        public void OnReliableDataReceived(NetworkRunner runner, PlayerRef player, ReliableKey key, ArraySegment<byte> data)
        {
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
