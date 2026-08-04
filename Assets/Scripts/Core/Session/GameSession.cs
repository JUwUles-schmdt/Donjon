using System;
using System.Collections.Generic;
using Donjon.Core.Economy;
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
        private SessionPlayer _localPlayer;
        private int _nextPlayerNumber = 1;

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

        /// <summary>
        /// Vrai quand cette machine héberge la partie. C'est la condition à laquelle sont
        /// subordonnés le lancement d'un niveau et toute mutation de la progression.
        /// </summary>
        public bool HasHostAuthority => _localPlayer != null && _localPlayer.IsHost;

        public bool IsFull => _players.Count >= MaxPlayers;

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
            }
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

            if (!TryAddPlayer($"p{number}", $"Joueur {number}", out player))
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
            bool isFirstPlayer = _players.Count == 0;
            _players.Add(player);

            if (isFirstPlayer)
            {
                player.IsHost = true;
                _localPlayer = player;
            }

            RosterChanged?.Invoke();
            return true;
        }

        /// <summary>
        /// Retire un joueur. Retirer l'hôte en promeut exactement un autre, pour qu'une session
        /// ne se retrouve jamais sans autorité tant qu'il reste quelqu'un.
        /// </summary>
        public bool RemovePlayer(string id)
        {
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
    }
}
