using System;
using System.Collections.Generic;
using Donjon.Core.Economy;
using Donjon.Core.Net;
using UnityEngine;

namespace Donjon.Core.Session
{
    /// <summary>
    /// La session en cours : sa composition, son hôte et l'équipement de chacun.
    /// C'est le point d'autorité du jeu. Tout ce qui mute l'état commun passe par une
    /// vérification d'autorité ici, si bien que brancher Photon Fusion plus tard consistera
    /// à remplacer <see cref="HasHostAuthority"/> par l'autorité réseau, sans toucher à l'économie.
    /// </summary>
    public class GameSession : MonoBehaviour
    {
        /// <summary>Plafond de joueurs d'une session, imposé par le spec.</summary>
        public const int MaxPlayers = 4;

        private static GameSession s_instance;

        private readonly List<SessionPlayer> _players = new List<SessionPlayer>();

        /// <summary>
        /// Les pseudos reçus, rangés par index réseau.
        ///
        /// Tenus à part de la composition plutôt que posés directement sur les joueurs, et pour une
        /// raison de calendrier : un nom peut arriver avant celui qui le porte. Le canal écoute dès
        /// l'ouverture de la partie, alors que l'arrivée d'un joueur est signalée par le simulateur
        /// à son propre rythme — un nom posé sur une composition qui ne connaît pas encore son
        /// homme serait perdu, et le joueur resterait « Joueur 3 » pour le reste de la partie.
        /// </summary>
        private readonly Dictionary<int, string> _networkNames = new Dictionary<int, string>();

        private SessionPlayer _localPlayer;
        private int _nextPlayerNumber = 1;
        private bool _isNetworked;
        private bool _isNetworkHost;

        /// <summary>La session vivante, ou null tant qu'aucune n'a démarré.</summary>
        public static GameSession Instance => s_instance;

        public IReadOnlyList<SessionPlayer> Players => _players;

        /// <summary>Le joueur piloté sur cette machine.</summary>
        public SessionPlayer LocalPlayer => _localPlayer;

        public SessionPlayer Host
        {
            get
            {
                foreach (SessionPlayer player in _players)
                {
                    if (player.IsHost)
                    {
                        return player;
                    }
                }

                return null;
            }
        }

        /// <summary>Vrai dès qu'une partie en ligne est ouverte, hôte ou client.</summary>
        public bool IsNetworked => _isNetworked;

        /// <summary>
        /// Vrai quand cette machine héberge la partie. C'est la condition à laquelle sont
        /// subordonnés le lancement d'un niveau et toute mutation de la progression.
        ///
        /// En ligne, l'autorité ne se déduit plus de la composition : c'est Fusion qui désigne
        /// le serveur, et un roster local en cours de remplissage n'a pas à en décider.
        /// </summary>
        public bool HasHostAuthority => _isNetworked
            ? _isNetworkHost
            : _localPlayer != null && _localPlayer.IsHost;

        public bool IsFull => _players.Count >= MaxPlayers;

        /// <summary>
        /// La graine dont descendent tous les tirages au sort de la partie : le tracé du dédale, la
        /// composition des vagues, l'offre de niveaux.
        ///
        /// Elle est portée ici parce qu'elle appartient à la partie et non au réseau : hors ligne
        /// elle vient de l'horloge et personne ne la transmet, en ligne elle est tirée par l'hôte et
        /// remise à chaque arrivant. Dans les deux cas c'est la même valeur qui alimente
        /// <see cref="SessionRandom"/>, et le jeu n'a pas à savoir laquelle des deux il joue.
        /// </summary>
        public int Seed { get; private set; }

        /// <summary>
        /// Vrai quand cette machine connaît la graine de la partie. Faux pour un client entre sa
        /// connexion et l'instant où l'hôte la lui remet : c'est le seul moment où un tirage donnerait
        /// autre chose que chez les autres.
        /// </summary>
        public bool HasSeed { get; private set; }

        /// <summary>Émis quand la graine change, à l'ouverture d'une partie ou à sa réception.</summary>
        public event Action SeedChanged;

        /// <summary>Émis à chaque ajout, retrait ou changement d'hôte.</summary>
        public event Action RosterChanged;

        /// <summary>Émis quand un joueur change de type d'arme.</summary>
        public event Action<SessionPlayer> PlayerEquipmentChanged;

        private void Awake()
        {
            if (s_instance != null && s_instance != this)
            {
                Destroy(gameObject);
                return;
            }

            s_instance = this;

            // DontDestroyOnLoad n'a de sens qu'en cours de partie ; l'appeler hors mode Play
            // (tests EditMode, montage par script) produirait une erreur inutile.
            if (Application.isPlaying)
            {
                DontDestroyOnLoad(gameObject);
                EnsureLocalPlayer();

                // Une graine dès le départ, avant même qu'une partie soit ouverte : c'est ce qui
                // permet à une scène de niveau lancée seule dans l'éditeur de tirer au sort comme
                // avant, sans rien attendre de personne.
                DrawSeed();
            }
        }

        private void OnEnable()
        {
            NetMessageRelay.Listen(NetMessageKind.Roster, OnRosterMessage);
        }

        private void OnDisable()
        {
            NetMessageRelay.Forget(NetMessageKind.Roster, OnRosterMessage);
        }

        private void OnDestroy()
        {
            if (s_instance == this)
            {
                s_instance = null;
            }
        }

        /// <summary>
        /// Garantit qu'il y a un joueur local. Sans elle, une scène lancée directement depuis
        /// l'éditeur — le hub, un niveau — tournerait sans autorité hôte : plus rien n'y serait
        /// lançable ni achetable, alors que rien n'est cassé.
        /// </summary>
        public SessionPlayer EnsureLocalPlayer()
        {
            // En ligne, la composition vient des connectés et d'eux seuls : poser un joueur de
            // secours ici ferait apparaître un coéquipier fantôme sur une machine.
            if (_isNetworked)
            {
                return _localPlayer;
            }

            if (_players.Count == 0)
            {
                TryAddPlayer(out _);
            }

            return _localPlayer;
        }

        /// <summary>
        /// Ajoute un joueur en lui attribuant le prochain identifiant libre et son numéro
        /// d'arrivée comme nom.
        /// </summary>
        public bool TryAddPlayer(out SessionPlayer player)
        {
            // Un identifiant libéré par un départ ne doit pas être repris : deux joueurs
            // successifs porteraient le même nom dans la même session.
            while (FindPlayer($"p{_nextPlayerNumber}") != null)
            {
                _nextPlayerNumber++;
            }

            int number = _nextPlayerNumber;

            // Le premier joueur posé est celui de cette machine : il porte le pseudo saisi au menu,
            // et « Joueur 1 » ne lui sert que s'il n'en a pas choisi.
            string displayName = _players.Count == 0
                ? PlayerIdentity.NameOr($"Joueur {number}")
                : $"Joueur {number}";

            if (!TryAddPlayer($"p{number}", displayName, out player))
            {
                return false;
            }

            _nextPlayerNumber++;
            return true;
        }

        /// <summary>
        /// Ajoute un joueur. Refusé au-delà du plafond ou sur un identifiant déjà pris.
        /// Le premier joueur ajouté devient l'hôte et le joueur local.
        /// </summary>
        public bool TryAddPlayer(string id, string displayName, out SessionPlayer player)
        {
            bool isFirstPlayer = _players.Count == 0;

            if (!TryCreatePlayer(id, displayName, out player))
            {
                return false;
            }

            if (isFirstPlayer)
            {
                player.IsHost = true;
                _localPlayer = player;
            }

            RosterChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Valide et insère un joueur, sans rien décider de son rôle : c'est à l'appelant de
        /// dire qui est l'hôte, la règle n'étant pas la même en solo et en ligne.
        /// </summary>
        private bool TryCreatePlayer(string id, string displayName, out SessionPlayer player)
        {
            player = null;

            if (string.IsNullOrEmpty(id))
            {
                Debug.LogWarning("GameSession : identifiant de joueur vide, ajout refusé.");
                return false;
            }

            if (IsFull)
            {
                Debug.LogWarning($"GameSession : session déjà complète ({MaxPlayers} joueurs), ajout de {id} refusé.");
                return false;
            }

            if (FindPlayer(id) != null)
            {
                Debug.LogWarning($"GameSession : l'identifiant {id} est déjà pris, ajout refusé.");
                return false;
            }

            player = new SessionPlayer(id, displayName);
            _players.Add(player);
            return true;
        }

        /// <summary>
        /// Retire un joueur. Retirer l'hôte en promeut exactement un autre, pour qu'une session
        /// ne se retrouve jamais sans autorité tant qu'il reste quelqu'un.
        /// </summary>
        public bool RemovePlayer(string id)
        {
            // En ligne, on ne retire pas un joueur en le rayant d'une liste : il part quand sa
            // machine se déconnecte, et c'est le réseau qui le signale.
            if (_isNetworked)
            {
                Debug.LogWarning($"GameSession : retrait de {id} refusé, la composition est celle de la partie en ligne.");
                return false;
            }

            SessionPlayer player = FindPlayer(id);

            if (player == null)
            {
                return false;
            }

            _players.Remove(player);

            if (_localPlayer == player)
            {
                _localPlayer = null;
            }

            if (player.IsHost && _players.Count > 0)
            {
                _players[0].IsHost = true;
            }

            // Sur cette machine, perdre son avatar ne doit pas laisser la partie sans pilote :
            // le nouvel hôte devient le joueur local.
            if (_localPlayer == null && _players.Count > 0)
            {
                _localPlayer = Host;
            }

            RosterChanged?.Invoke();
            return true;
        }

        /// <summary>Change le type d'arme d'un joueur, sans toucher à celui des autres.</summary>
        public bool TrySetEquippedWeapon(string playerId, WeaponType weaponType)
        {
            SessionPlayer player = FindPlayer(playerId);

            if (player == null)
            {
                return false;
            }

            if (player.EquippedWeapon == weaponType)
            {
                return true;
            }

            player.EquippedWeapon = weaponType;
            PlayerEquipmentChanged?.Invoke(player);
            return true;
        }

        // --- Partie en ligne ---------------------------------------------------------------
        //
        // La session ne connaît ni Fusion ni le runner : le NetworkLauncher lui traduit les
        // arrivées et les départs en index, et elle en tire une composition. C'est ce qui
        // permet à l'économie, au hub et à l'interface de continuer à raisonner en joueurs.

        /// <summary>
        /// Bascule la session en mode réseau et repart d'une composition vide.
        /// À appeler avant que le runner ne démarre : les premières arrivées peuvent être
        /// signalées avant même que la connexion ne soit rendue, et elles ne doivent pas
        /// tomber dans le roster solo.
        /// </summary>
        public void BeginNetworkSession(bool isHost)
        {
            _isNetworked = true;
            _isNetworkHost = isHost;
            ClearRoster();

            // L'hôte tire la graine de la partie ici, une fois pour toutes ; un client oublie la
            // sienne et attend celle qu'on va lui remettre. Sans cet oubli il jouerait sur la graine
            // de son dernier solo jusqu'à réception, et bâtirait un premier dédale à lui.
            if (isHost)
            {
                DrawSeed();
            }
            else
            {
                HasSeed = false;
            }

            RosterChanged?.Invoke();
        }

        /// <summary>Repasse en solo après une déconnexion ou un départ volontaire.</summary>
        public void EndNetworkSession()
        {
            if (!_isNetworked)
            {
                return;
            }

            _isNetworked = false;
            _isNetworkHost = false;
            ClearRoster();
            RosterChanged?.Invoke();
        }

        /// <summary>
        /// Un joueur rejoint la partie en ligne. Rendre le même joueur pour un index déjà connu
        /// est voulu : Fusion rejoue les arrivées déjà survenues à qui se connecte en cours de
        /// route, et une session ne doit pas se peupler de doublons pour autant.
        /// </summary>
        public SessionPlayer OnNetworkPlayerJoined(int networkId, bool isLocal)
        {
            if (!_isNetworked)
            {
                Debug.LogWarning($"GameSession : arrivée du joueur réseau {networkId} reçue hors session réseau, ignorée.");
                return null;
            }

            string id = NetworkPlayerId(networkId);
            SessionPlayer player = FindPlayer(id);

            if (player != null)
            {
                return player;
            }

            if (!TryCreatePlayer(id, string.Empty, out player))
            {
                return null;
            }

            player.NetworkId = networkId;

            if (isLocal)
            {
                _localPlayer = player;
            }

            RefreshNetworkRoster();
            RosterChanged?.Invoke();
            return player;
        }

        /// <summary>Un joueur quitte la partie en ligne.</summary>
        public bool OnNetworkPlayerLeft(int networkId)
        {
            SessionPlayer player = FindPlayer(NetworkPlayerId(networkId));

            if (player == null)
            {
                return false;
            }

            _players.Remove(player);

            if (_localPlayer == player)
            {
                _localPlayer = null;
            }

            RefreshNetworkRoster();
            RosterChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Rétablit l'ordre, l'hôte et les noms d'une composition en ligne.
        ///
        /// Fusion attribue toujours le dernier index au joueur serveur, quel que soit le nombre
        /// de clients connectés — c'est écrit dans la doc de <c>NetworkRunner.LocalPlayer</c>.
        /// L'hôte est donc celui dont l'index est le plus grand, ce que chaque machine déduit
        /// seule : aucune n'a à demander aux autres qui héberge, et toutes affichent la même
        /// liste dans le même ordre, sous les mêmes noms.
        /// </summary>
        private void RefreshNetworkRoster()
        {
            _players.Sort((left, right) => left.NetworkId.CompareTo(right.NetworkId));

            for (int i = 0; i < _players.Count; i++)
            {
                _players[i].IsHost = i == _players.Count - 1;

                // Le pseudo vient de la machine qui le porte, jamais d'ici : chacune annonce le
                // sien en arrivant, et l'hôte redit à un arrivant ceux qu'il connaît déjà. Le repli
                // numéroté ne sert plus qu'à deux cas — un joueur qui n'a rien saisi, et le court
                // instant entre son arrivée et son annonce.
                string fallback = $"Joueur {i + 1}";

                _players[i].DisplayName = _players[i] == _localPlayer
                    ? PlayerIdentity.NameOr(fallback)
                    : KnownNameOr(_players[i].NetworkId, fallback);
            }
        }

        /// <summary>
        /// Adopte la graine que l'hôte vient de remettre. C'est le seul chemin par lequel un client
        /// l'apprend, et il ne la choisit jamais lui-même : une machine qui tirerait la sienne
        /// jouerait un autre dédale dans la même partie.
        /// </summary>
        public void ApplySeed(int seed)
        {
            Seed = seed;
            HasSeed = true;
            SessionRandom.UseSeed(seed);
            SeedChanged?.Invoke();
        }

        /// <summary>
        /// Tire une graine de l'horloge. C'est ce qui garde au solo son imprévisibilité : deux
        /// parties lancées à deux instants différents ne rejouent pas le même dédale.
        /// </summary>
        private void DrawSeed()
        {
            ApplySeed(Environment.TickCount);
        }

        /// <summary>Préfixé pour qu'un index réseau ne puisse pas heurter un identifiant solo.</summary>
        private static string NetworkPlayerId(int networkId) => $"net{networkId}";

        private void ClearRoster()
        {
            _players.Clear();

            // Les noms partent avec la composition : gardés, ceux d'une partie précédente se
            // reposeraient sur les index de la suivante, qui repartent de zéro. Le troisième joueur
            // d'hier deviendrait le troisième d'aujourd'hui, sous son ancien nom.
            _networkNames.Clear();

            _localPlayer = null;
            _nextPlayerNumber = 1;
        }

        public SessionPlayer FindPlayer(string id)
        {
            foreach (SessionPlayer player in _players)
            {
                if (player.Id == id)
                {
                    return player;
                }
            }

            return null;
        }

        // --- Les pseudos sur le réseau ---------------------------------------------------------

        /// <summary>
        /// Dit à la table comment s'appelle le joueur de cette machine. Appelée à son arrivée, par
        /// <c>NetworkLauncher</c> : c'est le seul endroit du jeu qui voie une composition changer.
        ///
        /// Annoncée même sans pseudo saisi, et c'est voulu : une chaîne vide dit « je n'ai pas de
        /// nom », ce qui laisse les autres retomber sur leur repli numéroté plutôt que d'attendre
        /// indéfiniment une annonce qui ne viendrait jamais.
        /// </summary>
        public void AnnounceLocalName()
        {
            if (!_isNetworked)
            {
                return;
            }

            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)RosterAspect.MonNom);
            writer.WriteString(PlayerIdentity.Name);
            NetMessageRelay.Announce(NetMessageKind.Roster, 0u, writer);

            // Et il s'inscrit chez lui. Le canal parle aux autres et ne se relit pas : l'hôte, qui
            // s'annonce à l'instant où il ouvre la partie — c'est-à-dire quand il est encore seul —
            // ne gardait donc aucune trace de son propre nom. SendRosterTo, qui ne remet à un
            // arrivant que ce qu'il connaît, repartait vide sur ce seul compte, et un client
            // n'apprenait jamais comment s'appelle celui qui l'héberge.
            if (_localPlayer == null)
            {
                return;
            }

            AdoptName(_localPlayer.NetworkId, PlayerIdentity.Name);
            RefreshNetworkRoster();
            RosterChanged?.Invoke();
        }

        /// <summary>
        /// Remet à un arrivant les noms déjà connus. À lui seul : les autres les ont déjà, et la
        /// table entière n'a pas à relire une liste qui n'a pas changé pour elle.
        /// </summary>
        public void SendRosterTo(Fusion.PlayerRef player)
        {
            if (!_isNetworked || !_isNetworkHost || _networkNames.Count == 0)
            {
                return;
            }

            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)RosterAspect.Composition);
            writer.WriteByte((byte)Mathf.Min(_networkNames.Count, MaxPlayers));

            int written = 0;

            foreach (KeyValuePair<int, string> known in _networkNames)
            {
                if (written++ >= MaxPlayers)
                {
                    break;
                }

                writer.WriteInt(known.Key);
                writer.WriteString(known.Value);
            }

            NetMessageRelay.SendTo(player, NetMessageKind.Roster, 0u, writer);
        }

        private void OnRosterMessage(NetMessage message)
        {
            NetReader reader = message.OpenPayload();

            switch ((RosterAspect)reader.ReadByte())
            {
                case RosterAspect.MonNom:
                    ReceiveName(message.AuthorId, reader.ReadString(), reader.IsIntact);
                    return;

                case RosterAspect.Composition:
                    ReceiveComposition(ref reader);
                    return;
            }
        }

        /// <summary>
        /// Adopte le nom qu'une machine se donne. L'auteur du message dit de qui il s'agit, et il a
        /// été réécrit par l'hôte avec l'expéditeur réel du paquet : personne ne peut renommer son
        /// voisin, quoi qu'il écrive dans sa charge utile.
        /// </summary>
        private void ReceiveName(int networkId, string name, bool isIntact)
        {
            if (!isIntact || !_isNetworked)
            {
                return;
            }

            AdoptName(networkId, name);
            RefreshNetworkRoster();
            RosterChanged?.Invoke();
        }

        private void ReceiveComposition(ref NetReader reader)
        {
            int count = reader.ReadByte();

            if (!reader.IsIntact || count > MaxPlayers)
            {
                return;
            }

            for (int i = 0; i < count; i++)
            {
                int networkId = reader.ReadInt();
                string name = reader.ReadString();

                if (!reader.IsIntact)
                {
                    // Ce qui a déjà été relu est gardé : une liste tronquée vaut mieux qu'aucun nom,
                    // et le seul dégât possible ici est un coéquipier resté numéroté.
                    return;
                }

                AdoptName(networkId, name);
            }

            RefreshNetworkRoster();
            RosterChanged?.Invoke();
        }

        /// <summary>
        /// Retient un nom, nettoyé comme le serait une saisie locale. Un nom vide efface l'entrée
        /// plutôt que d'en poser une vide : c'est ce qui fait retomber l'affichage sur son repli
        /// numéroté au lieu d'une étiquette blanche au-dessus d'une tête.
        /// </summary>
        private void AdoptName(int networkId, string name)
        {
            string cleaned = (name ?? string.Empty).Trim();

            if (cleaned.Length > PlayerIdentity.MaxLength)
            {
                cleaned = cleaned.Substring(0, PlayerIdentity.MaxLength);
            }

            if (string.IsNullOrEmpty(cleaned))
            {
                _networkNames.Remove(networkId);
                return;
            }

            _networkNames[networkId] = cleaned;
        }

        private string KnownNameOr(int networkId, string fallback)
        {
            return _networkNames.TryGetValue(networkId, out string name) && !string.IsNullOrEmpty(name)
                ? name
                : fallback;
        }
    }
}
