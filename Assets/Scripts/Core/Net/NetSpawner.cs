using System.Collections.Generic;
using Fusion;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Donjon.Core.Net
{
    /// <summary>
    /// Le seul endroit du jeu qui sache que l'hôte fait naître et que les autres suivent.
    ///
    /// Chaque niveau peuplait jusqu'ici sa scène par <c>Instantiate</c>, sur chaque machine. Le
    /// résultat n'était pas « le même monde avec un peu de retard » mais deux mondes : deux rats
    /// tirés à deux endroits, deux vagues d'ennemis différents, deux parties qui ne se recoupent
    /// qu'à l'écran de fin. Une naissance qui n'a lieu qu'une fois, chez l'hôte, et que le simulateur
    /// recopie chez les autres, est la seule façon de fermer cet écart.
    ///
    /// Trois régimes, et le second est ce qui rend ce chantier faisable par morceaux :
    /// <list type="bullet">
    /// <item>hors ligne, une instanciation ordinaire — le solo et une scène ouverte seule doivent
    /// continuer de peupler leurs niveaux exactement comme avant ;</item>
    /// <item>sur un modèle qui n'est pas encore passé par la fabrique de prefabs, une instanciation
    /// ordinaire partout, c'est-à-dire le comportement d'hier. Un niveau converti change de régime
    /// sans qu'aucun appelant n'ait à être repris, et ceux qui ne le sont pas encore continuent de
    /// tourner ;</item>
    /// <item>en partie, sur un prefab réseau, l'hôte crée et les clients reçoivent.</item>
    /// </list>
    ///
    /// Un quatrième cas existe, et c'est le seul qui doive faire du bruit : un modèle <b>en partie</b>
    /// qui porte une identité réseau sans être un prefab écrit sur le disque — un objet resté parqué
    /// dans sa scène, comme les modèles que ce chantier a trouvés encore montés à la main. Fusion
    /// n'accepte de faire naître qu'un prefab qu'il connaît ; le lui tendre malgré tout échouait
    /// silencieusement, et le niveau restait vide sans qu'aucun message ne le dise. Le repli hors
    /// ligne, lui, reste muet à dessein : c'est lui qui garde une scène ouverte seule jouable, sans
    /// amorce ni session, et c'est un critère de recette du projet.
    /// </summary>
    public static class NetSpawner
    {
        /// <summary>Ce qui a été créé pour le niveau en cours, dans l'ordre de naissance.</summary>
        private static readonly List<GameObject> s_spawned = new List<GameObject>();

        static NetSpawner()
        {
            // Un niveau quitté ne doit rien laisser derrière lui. Le changement de scène est le seul
            // signal qu'on ait de sa fin qui vaille aussi bien pour une victoire, un abandon que
            // pour une déconnexion.
            SceneManager.activeSceneChanged += (_, _) => ClearLevel();
        }

        /// <summary>
        /// Fait naître un objet, ou rend null chez un client — qui le recevra du simulateur, sans
        /// avoir rien à demander. Un appelant doit donc supporter de ne rien recevoir : c'est le cas
        /// normal sur trois machines de quatre.
        /// </summary>
        public static GameObject Spawn(GameObject prefab, Vector3 position, Quaternion rotation)
        {
            if (prefab == null)
            {
                // Un modèle nul est toujours un bug d'appelant — le montage a perdu la référence
                // avant de la passer ici, souvent le piège documenté du dépôt : un asset chargé
                // avant l'ouverture de la scène s'écrit « None » sans la moindre erreur. C'est l'une
                // des causes plausibles d'un niveau qui ne peuple rien, silencieuse jusqu'ici ; elle
                // se nomme désormais, en ligne comme hors ligne, plutôt que de laisser deviner.
                Debug.LogError(
                    $"{nameof(NetSpawner)} : appelé avec un modèle nul, dans « {SceneManager.GetActiveScene().name} » — "
                    + "la référence a été perdue avant l'appel, souvent parce qu'un asset a été chargé avant "
                    + "l'ouverture de la scène. Rien ne peut naître.");
                return null;
            }

            NetworkRunner runner = NetworkAuthority.Runner;
            bool hasNetworkIdentity = prefab.GetComponent<NetworkObject>() != null;

            // Un modèle sans identité réseau ne peut pas voyager : il se recopie donc chez chacun,
            // comme avant ce chantier. C'est ce qui laisse les niveaux non encore convertis jouables
            // pendant qu'on les reprend un par un — et c'est vrai hors ligne comme en partie.
            if (runner == null || !hasNetworkIdentity)
            {
                GameObject local = Object.Instantiate(prefab, position, rotation);
                local.SetActive(true);
                Remember(local);
                return local;
            }

            // En partie, un modèle qui porte une identité réseau doit être un prefab que Fusion
            // connaît — jamais un objet resté dans sa scène. Un objet de scène a toujours une scène
            // valide, y compris une fois instancié ; un prefab chargé depuis le disque n'en a
            // aucune. La distinction ne coûte rien et évite l'échec silencieux qui a laissé partir
            // la panne : Fusion refuse de faire naître ce qu'il ne connaît pas, et le refus d'hier
            // ne se voyait nulle part.
            if (prefab.scene.IsValid())
            {
                Debug.LogError(
                    $"{nameof(NetSpawner)} : « {prefab.name} », dans « {SceneManager.GetActiveScene().name} », "
                    + "porte une identité réseau mais reste un objet de la scène — Fusion ne peut faire naître "
                    + "qu'un prefab écrit sur le disque. Régénère les prefabs du montage et fais référencer "
                    + "celui-là au lieu de cet objet de scène.",
                    prefab);
                return null;
            }

            if (!runner.IsServer)
            {
                return null;
            }

            NetworkObject spawned = runner.Spawn(prefab, position, rotation);

            if (spawned == null)
            {
                Debug.LogError($"{nameof(NetSpawner)} : {prefab.name} n'a pas pu naître — le prefab est-il déclaré dans la table de Fusion ?");
                return null;
            }

            Remember(spawned.gameObject);
            return spawned.gameObject;
        }

        public static GameObject Spawn(GameObject prefab, Vector3 position)
        {
            return Spawn(prefab, position, Quaternion.identity);
        }

        /// <summary>
        /// Reprend un objet créé ici. Sans effet chez un client : c'est l'hôte qui décide de ce qui
        /// cesse d'exister, comme il décide de ce qui naît.
        /// </summary>
        public static void Despawn(GameObject spawned)
        {
            if (spawned == null)
            {
                return;
            }

            s_spawned.Remove(spawned);

            NetworkRunner runner = NetworkAuthority.Runner;
            NetworkObject networkObject = spawned.GetComponent<NetworkObject>();

            if (runner == null || networkObject == null || !networkObject.IsValid)
            {
                Object.Destroy(spawned);
                return;
            }

            if (runner.IsServer)
            {
                runner.Despawn(networkObject);
            }
        }

        /// <summary>
        /// Reprend tout ce qui a été créé pour le niveau. Appelée au changement de scène, où ce qui
        /// reste debout n'a plus de niveau où se tenir.
        /// </summary>
        public static void ClearLevel()
        {
            for (int i = s_spawned.Count - 1; i >= 0; i--)
            {
                Despawn(s_spawned[i]);
            }

            s_spawned.Clear();
        }

        private static void Remember(GameObject spawned)
        {
            // Les entrées mortes sont balayées à l'occasion plutôt que surveillées : un ennemi
            // vaincu se retire tout seul, et tenir un abonnement par créature coûterait plus que ce
            // ménage-là.
            s_spawned.RemoveAll(existing => existing == null);
            s_spawned.Add(spawned);
        }
    }
}
