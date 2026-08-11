using System.Collections.Generic;
using Donjon.Core.Art;
using Donjon.Core.Economy;
using Donjon.Core.Levels;
using UnityEditor;
using UnityEngine;

namespace Donjon.Editor
{
    /// <summary>
    /// Le point d'entrée du montage : une entrée de menu qui enchaîne les trois constructeurs.
    /// Rejouable autant de fois qu'on veut, sans doublon d'asset ni d'objet de scène.
    /// </summary>
    public static class ProjectSetupMenu
    {
        [MenuItem("Donjon/Monter le projet", priority = 0)]
        public static void SetupProject()
        {
            if (!EditorUtility.DisplayDialog(
                    "Monter le projet Donjon",
                    "Cette opération crée ou met à jour les catalogues, les scènes et l'interface. "
                    + "La scène ouverte sera fermée. Continuer ?",
                    "Monter",
                    "Annuler"))
            {
                return;
            }

            UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

            UpgradeCatalog upgrades = CatalogBuilder.BuildUpgradeCatalog();
            WeaponCatalog weapons = CatalogBuilder.BuildWeaponCatalog();
            LevelCatalog levels = CatalogBuilder.BuildLevelCatalog();

            // Le balai s'écrit avec le reste mais ne rejoint aucun catalogue : le ménage le
            // rechargera depuis le disque une fois sa scène ouverte.
            CatalogBuilder.BuildBroom();

            // Le bilan se relève maintenant, avant que le montage n'ouvre la moindre scène : les
            // trois catalogues ne survivent pas à ces ouvertures, et les interroger après coup
            // ferait échouer le montage sur sa dernière ligne. Voir CatalogBuilder.Load.
            int trackCount = upgrades.Tracks.Count;
            int weaponCount = weapons.Weapons.Count;
            int levelCount = levels.Levels.Count;

            // Les catalogues doivent être écrits sur le disque avant le montage : les scènes et le
            // prefab les rechargent depuis la base de données, une fois chacun ouvert.
            AssetDatabase.SaveAssets();

            // Les ennemis deviennent des prefabs avant que les scènes ne les référencent : une
            // scène ne peut charger que ce qui est déjà écrit, et l'ordre inverse lui laisserait des
            // liaisons vides sans qu'aucune erreur ne le dise.
            EnemyPrefabBuilder.BuildAll();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            SceneBuilder.BuildAll();

            // La liste des rôles habillables se relève une fois tout peint : elle est faite des
            // matériaux écrits, et un rôle apparu pendant ce montage n'existait pas avant lui.
            CatalogBuilder.BuildArtCatalog();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Donjon : montage terminé. {trackCount} pistes d'amélioration, "
                      + $"{weaponCount} types d'armes, {levelCount} niveaux, "
                      + $"{EditorBuildSettings.scenes.Length} scènes déclarées.");
        }

        /// <summary>
        /// Refait la liste des rôles habillables, sans rien monter d'autre.
        ///
        /// C'est l'entrée à passer après avoir importé un pack : elle ne coûte rien, n'ouvre aucune
        /// scène et ne touche à aucun modèle déjà posé. Le montage complet, lui, reste nécessaire
        /// pour que les modèles apparaissent réellement dans les scènes et les prefabs.
        /// </summary>
        [MenuItem("Donjon/Rafraîchir le catalogue d'art", priority = 1)]
        public static void RefreshArtCatalog()
        {
            ArtCatalog catalog = CatalogBuilder.BuildArtCatalog();
            AssetDatabase.SaveAssets();

            int dressed = 0;

            foreach (ArtEntry entry in catalog.Entries)
            {
                if (entry != null && entry.Model != null)
                {
                    dressed++;
                }
            }

            Debug.Log($"Donjon : catalogue d'art à jour. {catalog.Entries.Count} rôles, dont {dressed} habillés. "
                      + $"Modèles pris aussi par convention de nom dans {ArtDresser.ModelsFolder}. "
                      + "Repasse « Monter le projet » pour les voir dans les scènes.");
        }

        [MenuItem("Donjon/Vérifier les catalogues", priority = 20)]
        public static void ValidateCatalogs()
        {
            UpgradeCatalog catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>(CatalogBuilder.UpgradeCatalogPath);

            if (catalog == null)
            {
                Debug.LogWarning("Donjon : aucun catalogue d'améliorations, lance d'abord « Monter le projet ».");
                return;
            }

            IReadOnlyList<string> errors = catalog.Validate();

            if (errors.Count == 0)
            {
                Debug.Log("Donjon : catalogue d'améliorations valide.");
                return;
            }

            foreach (string error in errors)
            {
                Debug.LogError($"Donjon : {error}");
            }
        }

        /// <summary>
        /// Le second consommateur de <see cref="MontageValidator"/>, à côté du test EditMode : les
        /// mêmes plaintes, affichées ici plutôt qu'exigées vides. Ouvre chaque scène de niveau pour
        /// les lire — la scène affichée dans l'éditeur change donc pendant l'appel, comme pendant un
        /// montage.
        /// </summary>
        [MenuItem("Donjon/Vérifier le montage", priority = 21)]
        public static void ValidateMontage()
        {
            IReadOnlyList<string> complaints = MontageValidator.Validate();

            if (complaints.Count == 0)
            {
                Debug.Log("Donjon : montage sain, aucune plainte.");
                return;
            }

            foreach (string complaint in complaints)
            {
                Debug.LogError($"Donjon : {complaint}");
            }
        }
    }
}
