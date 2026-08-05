using System.Collections.Generic;
using Fusion;
using UnityEngine;

namespace Donjon.Core.Net
{
    /// <summary>
    /// Fait naître un avatar par joueur connecté, et le reprend quand il s'en va.
    ///
    /// Seul l'hôte crée : c'est lui qui simule, et un avatar né sur un client n'existerait que
    /// chez lui. Chaque avatar reçoit l'autorité d'entrée de son joueur, ce qui décide de deux
    /// choses à la fois — qui le pilote, et sur quelle machine sa caméra s'allume.
    ///
    /// La création attend que la scène soit chargée partout. Un avatar créé pendant qu'une machine
    /// charge encore atterrirait chez elle dans la scène qu'elle quitte, ou dans le vide.
    ///
    /// Rien de tout cela ne se déclenche hors ligne : sans partie en réseau, les scènes gardent
    /// l'avatar que le montage y a posé, et le jeu se joue exactement comme avant.
    /// </summary>
    public class PlayerSpawner : MonoBehaviour
    {
        [Tooltip("Le prefab d'avatar, qui doit porter un NetworkObject.")]
        [SerializeField] private NetworkObject _playerPrefab;

        [Tooltip("Hauteur à laquelle les avatars apparaissent, et écart entre eux.")]
        [SerializeField] private float _spawnHeight = 1.1f;

        [SerializeField] private float _spawnSpacing = 1.6f;

        private readonly Dictionary<PlayerRef, NetworkObject> _avatars = new Dictionary<PlayerRef, NetworkObject>();

        /// <summary>
        /// Repose tous les avatars de la partie. Appelée quand une scène vient d'être chargée
        /// partout : les avatars de la scène précédente sont partis avec elle.
        /// </summary>
        public void RespawnAll(NetworkRunner runner)
        {
            if (runner == null || !runner.IsServer)
            {
                return;
            }

            _avatars.Clear();
            int index = 0;

            foreach (PlayerRef player in runner.ActivePlayers)
            {
                Spawn(runner, player, index);
                index++;
            }
        }

        /// <summary>Fait naître l'avatar d'un joueur qui vient d'arriver, la partie déjà en cours.</summary>
        public void SpawnFor(NetworkRunner runner, PlayerRef player)
        {
            if (runner == null || !runner.IsServer || _avatars.ContainsKey(player))
            {
                return;
            }

            Spawn(runner, player, _avatars.Count);
        }

        /// <summary>Reprend l'avatar d'un joueur parti. Sans cela, sa capsule resterait plantée là.</summary>
        public void DespawnFor(NetworkRunner runner, PlayerRef player)
        {
            if (runner == null || !runner.IsServer)
            {
                return;
            }

            if (_avatars.TryGetValue(player, out NetworkObject avatar) && avatar != null)
            {
                runner.Despawn(avatar);
            }

            _avatars.Remove(player);
        }

        private void Spawn(NetworkRunner runner, PlayerRef player, int index)
        {
            if (_playerPrefab == null)
            {
                Debug.LogError($"{nameof(PlayerSpawner)} : aucun prefab d'avatar, la partie en ligne restera vide.", this);
                return;
            }

            // En éventail autour du point de départ : posés au même endroit, les avatars naîtraient
            // l'un dans l'autre et la physique les enverrait au loin.
            float angle = index * 90f * Mathf.Deg2Rad;
            Vector3 offset = index == 0
                ? Vector3.zero
                : new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * _spawnSpacing;

            NetworkObject avatar = runner.Spawn(
                _playerPrefab,
                SpawnPoint() + offset + Vector3.up * _spawnHeight,
                Quaternion.identity,
                player);

            if (avatar == null)
            {
                Debug.LogError($"{nameof(PlayerSpawner)} : la création de l'avatar du joueur {player.PlayerId} a échoué.", this);
                return;
            }

            _avatars[player] = avatar;

            // Le runner retient l'avatar de chaque joueur : c'est par lui que le reste du jeu le
            // retrouvera, plutôt que par une liste tenue en parallèle qui finirait par diverger.
            runner.SetPlayerObject(player, avatar);
        }

        /// <summary>
        /// D'où part l'équipe dans la scène courante : le point d'apparition que le montage y a
        /// laissé, ou l'origine à défaut.
        ///
        /// Cherché dans la scène plutôt que réglé ici : chaque niveau place son équipe où il veut —
        /// sur un pont de navire, dans une antichambre — et le créateur d'avatars n'a pas à
        /// connaître quatre niveaux pour savoir où les poser.
        /// </summary>
        private Vector3 SpawnPoint()
        {
            Gameplay.Player.PlayerSpawnPoint point = FindFirstObjectByType<Gameplay.Player.PlayerSpawnPoint>();
            return point == null ? Vector3.zero : point.transform.position;
        }
    }
}
