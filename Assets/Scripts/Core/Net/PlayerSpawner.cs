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

            ClearSpawnOverlap(avatar);

            _avatars[player] = avatar;

            // Le runner retient l'avatar de chaque joueur : c'est par lui que le reste du jeu le
            // retrouvera, plutôt que par une liste tenue en parallèle qui finirait par diverger.
            runner.SetPlayerObject(player, avatar);
        }

        /// <summary>
        /// Dégage l'avatar de ce dans quoi il vient de naître.
        ///
        /// Les joueurs apparaissaient dans le décor. Le point d'apparition est unique et les quatre
        /// avatars y naissent au même endroit, à quoi s'ajoute un mobilier que le montage tire au
        /// sort — une caisse de la réserve, un pilier de la cave — et qui n'était pas là au moment
        /// où ce point a été choisi. Un corps cinématique posé dans un cube n'en sort pas tout
        /// seul : rien ne le repousse, et le balayage de <c>PlayerMovement</c> le laisse coincé
        /// puisqu'il ne peut plus faire un pas dans aucune direction.
        ///
        /// Le dégagement se fait vers le haut, par bonds d'un rayon, et non de côté : au-dessus il y
        /// a le vide dans tous les niveaux, alors que de côté on repousserait aussi bien vers un
        /// autre mur — ou par-dessus le bastingage d'un navire, ce qui est la mer.
        ///
        /// Le nombre de bonds est borné. Un avatar qu'on ne dégagerait pas au bout de huit vaut
        /// mieux là où il est qu'envoyé à trente mètres au-dessus du niveau par une boucle qui
        /// s'entête sur un décor sans issue.
        /// </summary>
        private static void ClearSpawnOverlap(NetworkObject avatar)
        {
            const int MaxSteps = 8;

            if (avatar == null)
            {
                return;
            }

            Transform body = avatar.transform;
            CapsuleCollider capsule = avatar.GetComponent<CapsuleCollider>();

            if (capsule == null)
            {
                return;
            }

            float radius = capsule.radius * Mathf.Max(body.lossyScale.x, body.lossyScale.z);
            float half = Mathf.Max(radius, capsule.height * 0.5f * body.lossyScale.y);
            Collider[] hits = new Collider[8];

            for (int step = 0; step < MaxSteps; step++)
            {
                Vector3 center = body.position + capsule.center;
                Vector3 top = center + Vector3.up * (half - radius);
                Vector3 bottom = center - Vector3.up * (half - radius);

                int count = Physics.OverlapCapsuleNonAlloc(
                    top,
                    bottom,
                    radius,
                    hits,
                    ~0,
                    QueryTriggerInteraction.Ignore);

                if (!IsBlocked(hits, count, body))
                {
                    return;
                }

                body.position += Vector3.up * radius;
            }

            Debug.LogWarning(
                $"{nameof(PlayerSpawner)} : l'avatar de {avatar.InputAuthority.PlayerId} reste engagé dans le décor "
                + "après huit tentatives de dégagement — le point d'apparition de cette scène est encombré.",
                avatar);
        }

        /// <summary>
        /// Vrai quand au moins un des contacts relevés est autre chose que l'avatar lui-même. Sa
        /// propre capsule répond toujours présente, et la compter ferait fuir tout avatar vers le
        /// ciel dès sa naissance.
        /// </summary>
        private static bool IsBlocked(Collider[] hits, int count, Transform avatar)
        {
            for (int i = 0; i < count; i++)
            {
                if (hits[i] != null && !hits[i].transform.IsChildOf(avatar))
                {
                    return true;
                }
            }

            return false;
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
