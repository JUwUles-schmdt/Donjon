using System.Collections.Generic;
using System.IO;
using Donjon.Core.Economy;
using Donjon.Core.Levels;
using UnityEditor;
using UnityEngine;

namespace Donjon.Editor
{
    /// <summary>
    /// Crée et renseigne les assets de données du jeu : pistes d'amélioration, types d'armes,
    /// niveaux. Rejouable sans produire de doublon : un asset déjà présent est réutilisé et
    /// simplement remis aux valeurs de référence.
    /// </summary>
    public static class CatalogBuilder
    {
        public const string SettingsFolder = "Assets/Settings";
        public const string WeaponsFolder = SettingsFolder + "/Weapons";
        public const string LevelsFolder = SettingsFolder + "/Levels";

        /// <summary>Description d'un niveau du jeu : identifiant, libellé, pool et scène.</summary>
        private static readonly (string Id, string Name, Difficulty Pool, string Scene)[] s_levels =
        {
            ("menage", "Ménage au château", Difficulty.Facile, "Cleaning"),
            ("pirate", "Haute mer", Difficulty.Moyen, "Pirate"),
            ("echecs", "Salles d'échecs", Difficulty.Difficile, "Chess"),
            ("alien", "Chasse à l'alien", Difficulty.Difficile, "Alien")
        };

        /// <summary>Caractéristiques de base des trois types d'armes.</summary>
        private static readonly (WeaponType Type, string Name, float Damage, float Rate, float Range)[] s_weapons =
        {
            (WeaponType.Epee, "Épée", 12f, 1.4f, 2.2f),
            (WeaponType.Rapiere, "Rapière", 8f, 2.2f, 2.6f),
            (WeaponType.Massue, "Massue", 22f, 0.7f, 1.8f)
        };

        public static UpgradeCatalog BuildUpgradeCatalog()
        {
            UpgradeCatalog catalog = LoadOrCreate<UpgradeCatalog>($"{SettingsFolder}/UpgradeCatalog.asset");

            List<UpgradeTrack> tracks = new List<UpgradeTrack>
            {
                // Armure : 0 / 200 / 1500, en points de vie maximum.
                new UpgradeTrack(UpgradeKey.Armor, new[]
                {
                    new UpgradeTier(0, 0f),
                    new UpgradeTier(200, 25f),
                    new UpgradeTier(1500, 90f)
                })
            };

            foreach ((WeaponType type, _, _, _, _) in s_weapons)
            {
                // Chaque type d'arme a sa propre piste : 0 / 150 / 400, en dégâts.
                tracks.Add(new UpgradeTrack(UpgradeKey.ForWeapon(type), new[]
                {
                    new UpgradeTier(0, 0f),
                    new UpgradeTier(150, 6f),
                    new UpgradeTier(400, 18f)
                }));
            }

            catalog.Configure(tracks);
            EditorUtility.SetDirty(catalog);

            foreach (string error in catalog.Validate())
            {
                Debug.LogError($"CatalogBuilder : {error}");
            }

            return catalog;
        }

        public static List<WeaponDefinition> BuildWeaponDefinitions()
        {
            EnsureFolder(WeaponsFolder);
            List<WeaponDefinition> definitions = new List<WeaponDefinition>();

            foreach ((WeaponType type, string name, float damage, float rate, float range) in s_weapons)
            {
                WeaponDefinition definition = LoadOrCreate<WeaponDefinition>($"{WeaponsFolder}/{type}.asset");
                definition.Configure(type, name, damage, rate, range);
                EditorUtility.SetDirty(definition);
                definitions.Add(definition);
            }

            return definitions;
        }

        public static LevelCatalog BuildLevelCatalog()
        {
            EnsureFolder(LevelsFolder);
            List<LevelDefinition> levels = new List<LevelDefinition>();

            foreach ((string id, string name, Difficulty pool, string scene) in s_levels)
            {
                LevelDefinition level = LoadOrCreate<LevelDefinition>($"{LevelsFolder}/{id}.asset");
                level.Configure(id, name, pool, scene);
                EditorUtility.SetDirty(level);
                levels.Add(level);
            }

            LevelCatalog catalog = LoadOrCreate<LevelCatalog>($"{SettingsFolder}/LevelCatalog.asset");
            catalog.Configure(levels);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        /// <summary>Les noms de scènes attendus par les définitions de niveaux.</summary>
        public static IEnumerable<string> LevelSceneNames()
        {
            foreach ((_, _, _, string scene) in s_levels)
            {
                yield return scene;
            }
        }

        private static T LoadOrCreate<T>(string assetPath) where T : ScriptableObject
        {
            EnsureFolder(Path.GetDirectoryName(assetPath).Replace('\\', '/'));

            T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);

            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, assetPath);
            return asset;
        }

        private static void EnsureFolder(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            string leaf = Path.GetFileName(folder);

            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(leaf))
            {
                return;
            }

            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
