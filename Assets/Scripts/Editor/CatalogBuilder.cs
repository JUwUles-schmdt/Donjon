using System.Collections.Generic;
using System.IO;
using Donjon.Core.Combat;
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

        public const string UpgradeCatalogPath = SettingsFolder + "/UpgradeCatalog.asset";
        public const string WeaponCatalogPath = SettingsFolder + "/WeaponCatalog.asset";
        public const string LevelCatalogPath = SettingsFolder + "/LevelCatalog.asset";

        // Les noms de scènes sont nommés plutôt qu'écrits en clair : le constructeur de contenu
        // s'appuie dessus pour savoir quoi poser, et un nom qui change doit le rester des deux côtés.
        public const string CleaningScene = "Cleaning";
        public const string PirateScene = "Pirate";
        public const string ChessScene = "Chess";
        public const string AlienScene = "Alien";

        /// <summary>Description d'un niveau du jeu : identifiant, libellé, pool et scène.</summary>
        private static readonly (string Id, string Name, Difficulty Pool, string Scene)[] s_levels =
        {
            ("menage", "Ménage au château", Difficulty.Facile, CleaningScene),
            ("pirate", "Haute mer", Difficulty.Moyen, PirateScene),
            ("echecs", "Salles d'échecs", Difficulty.Difficile, ChessScene),
            ("alien", "Chasse à l'alien", Difficulty.Difficile, AlienScene)
        };

        /// <summary>
        /// Caractéristiques de base des trois types d'armes. Chacune porte sa propre nature de
        /// coup, ce qui donne son sens à l'alternance devant un ennemi qui s'endurcit : trois
        /// armes qui trancheraient toutes ne laisseraient aucune parade.
        /// </summary>
        private static readonly (WeaponType Type, DamageType Damage, string Name, float Power, float Rate, float Range)[] s_weapons =
        {
            (WeaponType.Epee, DamageType.Tranchant, "Épée", 12f, 1.4f, 2.2f),
            (WeaponType.Rapiere, DamageType.Percant, "Rapière", 8f, 2.2f, 2.6f),
            (WeaponType.Massue, DamageType.Contondant, "Massue", 22f, 0.7f, 1.8f)
        };

        public static UpgradeCatalog BuildUpgradeCatalog()
        {
            UpgradeCatalog catalog = LoadOrCreate<UpgradeCatalog>(UpgradeCatalogPath);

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

            foreach ((WeaponType type, _, _, _, _, _) in s_weapons)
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

        /// <summary>
        /// Écrit les définitions d'armes et le catalogue qui les rassemble. Un seul point d'entrée
        /// pour les deux : l'armurerie lit le catalogue, l'avatar lit les définitions, et rien ne
        /// garantirait qu'ils voient la même liste s'ils se montaient séparément.
        /// </summary>
        public static WeaponCatalog BuildWeaponCatalog()
        {
            EditorFolders.Ensure(WeaponsFolder);
            List<WeaponDefinition> definitions = new List<WeaponDefinition>();

            foreach ((WeaponType type, DamageType damage, string name, float power, float rate, float range) in s_weapons)
            {
                WeaponDefinition definition = LoadOrCreate<WeaponDefinition>($"{WeaponsFolder}/{type}.asset");
                definition.Configure(type, damage, name, power, rate, range);
                EditorUtility.SetDirty(definition);
                definitions.Add(definition);
            }

            WeaponCatalog catalog = LoadOrCreate<WeaponCatalog>(WeaponCatalogPath);
            catalog.Configure(definitions);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        public static LevelCatalog BuildLevelCatalog()
        {
            EditorFolders.Ensure(LevelsFolder);
            List<LevelDefinition> levels = new List<LevelDefinition>();

            foreach ((string id, string name, Difficulty pool, string scene) in s_levels)
            {
                LevelDefinition level = LoadOrCreate<LevelDefinition>($"{LevelsFolder}/{id}.asset");
                level.Configure(id, name, pool, scene);
                EditorUtility.SetDirty(level);
                levels.Add(level);
            }

            LevelCatalog catalog = LoadOrCreate<LevelCatalog>(LevelCatalogPath);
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

        /// <summary>
        /// Recharge un asset depuis la base de données.
        ///
        /// À rappeler après chaque ouverture ou création de scène, et jamais avant : Unity décharge
        /// à ce moment-là les assets que plus rien ne retient, et la référence C# qu'on gardait
        /// devient une référence morte. Elle se comporte comme null sans en être une, si bien que
        /// l'affecter à un champ sérialisé y écrit « None » en silence — c'est ainsi que les six
        /// scènes se sont retrouvées avec des catalogues vides et l'avatar sans aucune arme.
        /// </summary>
        public static T Load<T>(string assetPath) where T : ScriptableObject
        {
            T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);

            if (asset == null)
            {
                Debug.LogError($"CatalogBuilder : {assetPath} introuvable, le montage laissera une référence vide.");
            }

            return asset;
        }

        private static T LoadOrCreate<T>(string assetPath) where T : ScriptableObject
        {
            EditorFolders.Ensure(Path.GetDirectoryName(assetPath).Replace('\\', '/'));

            T asset = AssetDatabase.LoadAssetAtPath<T>(assetPath);

            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, assetPath);
            return asset;
        }
    }
}
