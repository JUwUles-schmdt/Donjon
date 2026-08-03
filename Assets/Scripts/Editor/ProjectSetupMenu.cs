using System.Collections.Generic;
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
            List<WeaponDefinition> weapons = CatalogBuilder.BuildWeaponDefinitions();
            LevelCatalog levels = CatalogBuilder.BuildLevelCatalog();

            AssetDatabase.SaveAssets();

            SceneBuilder.BuildAll(levels, upgrades);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log($"Donjon : montage terminé. {upgrades.Tracks.Count} pistes d'amélioration, "
                      + $"{weapons.Count} types d'armes, {levels.Levels.Count} niveaux, "
                      + $"{EditorBuildSettings.scenes.Length} scènes déclarées.");
        }

        [MenuItem("Donjon/Vérifier les catalogues", priority = 20)]
        public static void ValidateCatalogs()
        {
            UpgradeCatalog catalog = AssetDatabase.LoadAssetAtPath<UpgradeCatalog>($"{CatalogBuilder.SettingsFolder}/UpgradeCatalog.asset");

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
    }
}
