using System;
using System.Collections.Generic;
using Donjon.Core.Net;
using Fusion;
using UnityEngine;

namespace Donjon.Gameplay.Combat
{
    /// <summary>
    /// Ce qui fait d'une créature un ennemi de la partie et non de la machine : son identité réseau,
    /// et la réponse à « me simule-t-on ici ? ».
    ///
    /// Une intelligence qui tourne partout produit deux trajectoires différentes. Ce n'est pas une
    /// affaire de latence : deux machines qui décident chacune vers où fuir un rat ne convergeront
    /// jamais, quelle que soit la qualité de la connexion. Chaque conduite d'ennemi commence donc
    /// par cette question, et chez un client la réponse est non — sa pose lui arrive par la
    /// réplication de transformation, son état par le canal, et il n'a rien à décider.
    ///
    /// Le composant tient aussi le registre de ce qui est en jeu. Un niveau a besoin de savoir ce
    /// qu'il lui reste à abattre, et ce recensement doit valoir chez un client, qui n'a rien créé et
    /// voit pourtant arriver les mêmes créatures : c'est le seul endroit où les deux machines
    /// peuvent compter la même chose sans que personne ne l'annonce.
    /// </summary>
    [DisallowMultipleComponent]
    public class NetworkedEnemy : MonoBehaviour
    {
        /// <summary>Ce que dit un message d'état : les points de vie de la créature.</summary>
        public const byte AspectPointsDeVie = 0;

        /// <summary>
        /// Ce que dit un message d'état : sa posture commune, celle qui lui donne sa couleur.
        /// Réservée à <see cref="EnemyTelegraph"/>, seul à l'écrire et seul à la lire.
        /// </summary>
        public const byte AspectPosture = 1;

        /// <summary>
        /// Ce que dit un message d'état : le détail de sa conduite, dans les termes de la créature
        /// elle-même — un pirate arme, une pièce se dédouble, une chaloupe accoste.
        ///
        /// Distinct de la posture, et il a fallu le séparer. Les deux voyageaient sous le même
        /// aspect : chaque conduite écrivait le rang de sa propre énumération là où le télégraphe
        /// écrivait le rang de <see cref="EnemyStance"/>, et les deux lecteurs prenaient l'un le
        /// message de l'autre. Chez un client, la couleur d'un ennemi valait donc le numéro de son
        /// action — un pirate qui armait son coup (1) s'y affichait « il vient » au lieu de « il
        /// prépare », c'est-à-dire sans la couleur qui est la seule raison d'exister de l'annonce.
        /// Le coéquipier de l'hôte encaissait ainsi des coups que l'hôte, lui, voyait venir.
        ///
        /// Les numéros d'aspect suivent la règle des genres de message : on ajoute à la fin, on ne
        /// réordonne pas.
        /// </summary>
        public const byte AspectConduite = 2;

        private static readonly List<NetworkedEnemy> s_all = new List<NetworkedEnemy>();

        private NetworkObject _object;

        /// <summary>Émis quand une créature entre en jeu, chez celui qui la crée comme chez qui la reçoit.</summary>
        public static event Action<NetworkedEnemy> Appeared;

        /// <summary>Émis quand elle en sort, vaincue ou emportée par un changement de scène.</summary>
        public static event Action<NetworkedEnemy> Vanished;

        /// <summary>Tout ce qui est en jeu en ce moment.</summary>
        public static IReadOnlyList<NetworkedEnemy> All => s_all;

        /// <summary>
        /// L'identité que le simulateur a donnée à cette créature, la même sur toutes les machines.
        /// C'est elle qu'un message porte pour désigner de qui il parle. Zéro hors ligne, où il n'y
        /// a personne à qui le dire.
        /// </summary>
        public uint NetId => _object != null && _object.IsValid ? _object.Id.Raw : 0u;

        /// <summary>L'objet réseau de la créature, ou null pour une créature posée par le montage.</summary>
        public NetworkObject Object => _object;

        /// <summary>Vrai quand c'est ici qu'on décide de ce que fait cette créature.</summary>
        public bool IsSimulated => NetworkAuthority.Simulates(_object);

        /// <summary>Vrai quand ce message parle de cette créature-ci.</summary>
        public bool IsAbout(NetMessage message)
        {
            uint id = NetId;
            return id != 0u && message.TargetId == id;
        }

        /// <summary>
        /// Prend la plume pour annoncer un aspect de cette créature. Rend faux hors ligne et chez un
        /// client : il n'y a personne à qui l'annoncer dans le premier cas, et rien à annoncer dans
        /// le second — c'est l'hôte qui décide.
        /// </summary>
        public bool TryCompose(byte aspect, out NetWriter writer)
        {
            if (!TryCompose(out writer))
            {
                return false;
            }

            writer.WriteByte(aspect);
            return true;
        }

        /// <summary>
        /// La même chose pour un message qui n'a pas d'aspect à distinguer, sa famille disant déjà
        /// tout : une chute, par exemple, ne se décline pas.
        /// </summary>
        public bool TryCompose(out NetWriter writer)
        {
            writer = default;

            if (NetworkAuthority.IsOffline || !IsSimulated || NetId == 0u)
            {
                return false;
            }

            writer = NetMessageRelay.Compose();
            return true;
        }

        /// <summary>
        /// Vrai quand cet objet est simulé ici. Tolérante au composant absent, et c'est tout son
        /// intérêt : une créature qui n'est pas encore passée par la fabrique de prefabs se simule
        /// partout comme avant, et son code n'a pas à savoir laquelle des deux elle est.
        /// </summary>
        public static bool Simulates(NetworkedEnemy enemy)
        {
            return enemy == null || enemy.IsSimulated;
        }

        private void Awake()
        {
            _object = GetComponent<NetworkObject>();
        }

        private void OnEnable()
        {
            s_all.Add(this);
            Appeared?.Invoke(this);
        }

        private void OnDisable()
        {
            s_all.Remove(this);
            Vanished?.Invoke(this);
        }
    }
}
