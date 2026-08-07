using Donjon.Gameplay.Combat;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Donjon.Editor
{
    /// <summary>
    /// La fabrique des ennemis : elle écrit en prefabs les créatures que le jeu ne posait jusqu'ici
    /// que dans ses scènes.
    ///
    /// C'est le verrou de tout le chantier multijoueur. <c>runner.Spawn</c> n'accepte qu'un prefab
    /// déclaré, alors que le jeu recopiait des modèles parqués sous le sol de chaque scène — une
    /// créature de scène ne peut donc naître que localement, c'est-à-dire deux fois, une par machine,
    /// aux deux endroits que deux tirages ont choisis. Les écrire ici prolonge la règle du dépôt
    /// — le montage est produit par script, jamais cliqué — au lieu de la contredire : ces prefabs
    /// se regénèrent d'un coup de menu, et une créature réglée à la main dans l'inspecteur serait
    /// perdue au montage suivant, comme tout le reste.
    ///
    /// Chaque créature reçoit une identité réseau et la réplication de sa transformation, comme
    /// l'avatar. La pose voyage ainsi d'elle-même, interpolée ; ce qui change par sauts — points de
    /// vie, posture, mort — passe par le canal de messages, où il ne coûte que ses changements.
    ///
    /// Les fichiers de métadonnées ne sont jamais écrits ici : c'est l'éditeur qui les produit à
    /// l'import, et c'est lui aussi qui inscrit alors la créature dans la table de prefabs de
    /// Fusion — sans quoi elle ne saurait pas la faire naître.
    /// </summary>
    public static class EnemyPrefabBuilder
    {
        public const string EnemiesFolder = PrefabBuilder.PrefabsFolder + "/Enemies";

        /// <summary>Le rat de cave, ennemi pilote du chantier.</summary>
        public const string RatName = "Rat";

        /// <summary>
        /// Écrit tous les prefabs d'ennemis. Appelée avant la construction des scènes, qui les
        /// chargeront ensuite depuis le disque — et seulement une fois leur propre scène ouverte.
        /// </summary>
        public static void BuildAll()
        {
            EditorFolders.Ensure(EnemiesFolder);

            // Les créatures se montent dans une scène jetable : sans elle, les objets de travail
            // atterriraient dans la scène ouverte par l'utilisateur.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Save(RatName, BuildRat());
        }

        /// <summary>
        /// Charge un prefab d'ennemi. <b>À n'appeler qu'une fois la scène de destination ouverte</b> :
        /// l'ouverture d'une scène décharge les assets que plus rien ne retient, et un prefab chargé
        /// trop tôt devient une référence morte qui s'écrit « None » sans la moindre erreur.
        /// </summary>
        public static GameObject Load(string name)
        {
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>($"{EnemiesFolder}/{name}.prefab");

            if (prefab == null)
            {
                Debug.LogError($"{nameof(EnemyPrefabBuilder)} : prefab {name} introuvable, lance d'abord « Monter le projet ».");
            }

            return prefab;
        }

        /// <summary>
        /// Le rat de cave : peu de points de vie, beaucoup de jambes. Ce qui coûte au joueur, c'est
        /// de le toucher, pas de l'abattre.
        /// </summary>
        private static GameObject BuildRat()
        {
            GameObject rat = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            rat.name = RatName;
            rat.transform.localScale = new Vector3(0.5f, 0.35f, 0.5f);
            MaterialBuilder.Paint(rat, "Rat", Palette.Rat);

            EditorSerialization.SetFloat(rat.AddComponent<EnemyHealth>(), "_maxHealth", 8f);

            Donjon.Gameplay.Levels.Hunt.Rat component = rat.AddComponent<Donjon.Gameplay.Levels.Hunt.Rat>();
            EditorSerialization.SetFloat(component, "_fleeRadius", 7f);
            EditorSerialization.SetFloat(component, "_fleeSpeed", 6.5f);
            EditorSerialization.SetFloat(component, "_wanderSpeed", 1.8f);
            EditorSerialization.SetFloat(component, "_roamRadius", 12f);

            return rat;
        }

        /// <summary>
        /// Pose l'identité réseau sur la créature et l'écrit sur le disque.
        ///
        /// Le prefab est laissé allumé, contrairement aux modèles de scène qu'il remplace : ceux-ci
        /// étaient éteints pour ne pas jouer sous le sol, alors qu'un prefab ne joue nulle part tant
        /// qu'on ne l'instancie pas. Un prefab éteint donnerait des créatures nées immobiles, que
        /// rien ne rallumerait chez ceux qui les reçoivent.
        /// </summary>
        private static void Save(string name, GameObject root)
        {
            if (root == null)
            {
                return;
            }

            root.SetActive(true);

            // NetworkedEnemy avant l'objet réseau : c'est lui que toutes les conduites interrogent,
            // et il doit être là dès la première image de la créature.
            root.AddComponent<NetworkedEnemy>();
            root.AddComponent<Fusion.NetworkObject>();
            root.AddComponent<Fusion.NetworkTransform>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{EnemiesFolder}/{name}.prefab");
            Object.DestroyImmediate(root);

            if (prefab == null)
            {
                Debug.LogError($"{nameof(EnemyPrefabBuilder)} : échec de l'écriture du prefab {name}.");
            }
        }
    }
}
