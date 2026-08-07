using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Levels.Chess;
using Donjon.Gameplay.Levels.Cleaning;
using Donjon.Gameplay.Levels.Pirate;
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

        /// <summary>La tache du ménage. Elle n'attaque personne, mais elle naît et meurt comme un ennemi.</summary>
        public const string DustPileName = "DustPile";

        /// <summary>La garde d'échecs de l'arène : elle charge, et rien d'autre.</summary>
        public const string ArenaPieceName = "ArenaPiece";

        /// <summary>Le spadassin de l'arène : le pirate d'abordage, à pied et sans navire.</summary>
        public const string ArenaBrawlerName = "ArenaBrawler";

        /// <summary>Le rat de l'arène, au territoire plus large que celui de la cave.</summary>
        public const string ArenaRatName = "ArenaRat";

        /// <summary>Le brigand du convoi : le pirate d'abordage, sous un autre nom.</summary>
        public const string BrigandName = "Brigand";

        /// <summary>Épaisseur d'une tache, assez basse pour qu'on marche dessus sans la sentir.</summary>
        private const float DustStainThickness = 0.03f;

        /// <summary>Demi-côté de l'arène, dont le rat d'arène fait son territoire.</summary>
        private const float ArenaHalfSize = 20f;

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
            Save(DustPileName, BuildDustPile());
            Save(ArenaPieceName, BuildArenaPiece());
            Save(ArenaBrawlerName, BuildArenaBrawler());
            Save(ArenaRatName, BuildArenaRat());
            Save(BrigandName, BuildBrigand());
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
        /// La tache du ménage. Elle ne riposte pas, mais elle passe par la même fabrique que les
        /// créatures, et pour la même raison : la faire naître de l'hôte évite d'inventer un second
        /// espace d'identifiants, cohabitant avec celui du simulateur, qu'il faudrait ensuite
        /// empêcher de se croiser. Le montage ne pose plus que des emplacements.
        /// </summary>
        private static GameObject BuildDustPile()
        {
            GameObject stain = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            stain.name = DustPileName;
            stain.transform.localScale = new Vector3(2.6f, DustStainThickness, 2.6f);
            MaterialBuilder.Paint(stain, "DustPile", Palette.DustPile);

            // Le collisionneur de la primitive est une capsule, qui reste une demi-sphère une fois
            // la forme aplatie : elle poserait un dôme invisible au milieu de la salle. Une boîte
            // suit la tache, assez basse pour qu'on marche dessus sans la sentir.
            RemoveCollider(stain);
            stain.AddComponent<BoxCollider>();

            EditorSerialization.SetFloat(stain.AddComponent<DustPile>(), "_resistance", 20f);
            return stain;
        }

        /// <summary>La garde d'échecs de l'arène : elle charge, et rien d'autre.</summary>
        private static GameObject BuildArenaPiece()
        {
            GameObject piece = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            piece.name = ArenaPieceName;
            MaterialBuilder.Paint(piece, "ChessPiece3", Palette.ChessPieces[2]);
            piece.AddComponent<EnemyTelegraph>();

            ChessPiece component = piece.AddComponent<ChessPiece>();
            EditorSerialization.SetString(component, "_displayName", "Garde");
            EditorSerialization.SetFloat(component, "_maxHealth", 55f);
            EditorSerialization.SetFloat(component, "_damagePerHit", 12f);
            EditorSerialization.SetFloat(component, "_secondsBetweenHits", 2f);
            EditorSerialization.SetFloat(component, "_range", 3f);
            EditorSerialization.SetFloat(component, "_moveSpeed", 3f);

            // Le secteur couvre l'arène entière : ailleurs il retient la pièce dans sa salle, ici
            // il n'y a qu'une salle et rien à retenir.
            EditorSerialization.SetFloat(component, "_roamRadius", ArenaHalfSize * 2f);
            EditorSerialization.SetEnumArray(component, "_abilities", (int)ChessAbility.Charge);
            EditorSerialization.SetFloat(component, "_abilityChance", 0.5f);
            EditorSerialization.SetFloat(component, "_secondsBetweenAbilities", 7f);
            EditorSerialization.SetInt(component, "_cloneBudget", 0);
            EditorSerialization.SetFloat(component, "_chargeRange", 16f);
            EditorSerialization.SetFloat(component, "_chargeSpeed", 20f);
            EditorSerialization.SetFloat(component, "_chargeSeconds", 0.8f);
            EditorSerialization.SetFloat(component, "_chargeDamage", 16f);
            EditorSerialization.SetFloat(component, "_chargeKnockback", 12f);

            return piece;
        }

        /// <summary>Le spadassin de l'arène : le pirate d'abordage, à pied et sans navire.</summary>
        private static GameObject BuildArenaBrawler()
        {
            GameObject brawler = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            brawler.name = ArenaBrawlerName;
            brawler.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            MaterialBuilder.Paint(brawler, "Pirate", Palette.Pirate);

            brawler.AddComponent<EnemyTelegraph>();
            EditorSerialization.SetFloat(brawler.AddComponent<EnemyHealth>(), "_maxHealth", 30f);

            PirateBoarder component = brawler.AddComponent<PirateBoarder>();
            EditorSerialization.SetFloat(component, "_moveSpeed", 3.8f);
            EditorSerialization.SetFloat(component, "_damagePerHit", 8f);
            EditorSerialization.SetFloat(component, "_secondsBetweenHits", 1.6f);
            EditorSerialization.SetFloat(component, "_range", 2.2f);
            EditorSerialization.SetFloat(component, "_telegraphSeconds", 0.45f);

            return brawler;
        }

        /// <summary>
        /// Le rat de l'arène. Il ne blesse personne et c'est tout son intérêt : au milieu d'une
        /// vague, il oblige à distinguer ce qui menace de ce qui court, et une équipe qui frappe
        /// tout ce qui bouge perdra son temps sur lui.
        /// </summary>
        private static GameObject BuildArenaRat()
        {
            GameObject rat = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            rat.name = ArenaRatName;
            rat.transform.localScale = new Vector3(0.5f, 0.35f, 0.5f);
            MaterialBuilder.Paint(rat, "Rat", Palette.Rat);

            EditorSerialization.SetFloat(rat.AddComponent<EnemyHealth>(), "_maxHealth", 8f);

            Donjon.Gameplay.Levels.Hunt.Rat component = rat.AddComponent<Donjon.Gameplay.Levels.Hunt.Rat>();
            EditorSerialization.SetFloat(component, "_fleeRadius", 6f);
            EditorSerialization.SetFloat(component, "_fleeSpeed", 6f);
            EditorSerialization.SetFloat(component, "_roamRadius", ArenaHalfSize);

            return rat;
        }

        /// <summary>
        /// Le brigand du convoi : le pirate d'abordage, sous un autre nom. Il fait déjà exactement
        /// ce qu'on attend ici — marcher vers l'équipe sur un plateau qui bouge, annoncer son coup,
        /// frapper — et lui écrire un jumeau n'aurait produit qu'un second fichier à corriger deux
        /// fois.
        ///
        /// Ni charrette ni objectif ne sont posés ici, et ils ne peuvent pas l'être : un prefab ne
        /// porte aucune référence à un objet de scène. C'est le contrôleur du convoi qui les lui
        /// donne au moment où il paraît — chez l'hôte comme chez ceux qui le reçoivent.
        /// </summary>
        private static GameObject BuildBrigand()
        {
            GameObject brigand = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            brigand.name = BrigandName;
            brigand.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            MaterialBuilder.Paint(brigand, "Brigand", Palette.Brigand);

            brigand.AddComponent<EnemyTelegraph>();
            EditorSerialization.SetFloat(brigand.AddComponent<EnemyHealth>(), "_maxHealth", 34f);

            PirateBoarder component = brigand.AddComponent<PirateBoarder>();
            EditorSerialization.SetFloat(component, "_moveSpeed", 3.6f);
            EditorSerialization.SetFloat(component, "_damagePerHit", 9f);
            EditorSerialization.SetFloat(component, "_secondsBetweenHits", 1.8f);
            EditorSerialization.SetFloat(component, "_range", 2.2f);
            EditorSerialization.SetFloat(component, "_telegraphSeconds", 0.45f);

            return brigand;
        }

        private static void RemoveCollider(GameObject go)
        {
            Collider collider = go.GetComponent<Collider>();

            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }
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
