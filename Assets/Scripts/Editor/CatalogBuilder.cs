using System.Collections.Generic;
using System.IO;
using Donjon.Core.Art;
using Donjon.Core.Audio;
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
        public const string RatHuntScene = "RatHunt";
        public const string ConvoyScene = "Convoy";
        public const string ColosseumScene = "Colosseum";
        public const string VaultScene = "Vault";

        /// <summary>Description d'un niveau du jeu : identifiant, libellé, pool et scène.</summary>
        private static readonly (string Id, string Name, Difficulty Pool, string Scene, string Description)[] s_levels =
        {
            ("menage", "Ménage au château", Difficulty.Facile, CleaningScene,
                "Effacer cinq taches dans une cave, au balai, avant la fin du minuteur."),
            ("pirate", "Haute mer", Difficulty.Moyen, PirateScene,
                "Mener le navire à bon port sous le feu des chaloupes, puis abattre ce qui garde l'arrivée."),
            ("echecs", "Salles d'échecs", Difficulty.Difficile, ChessScene,
                "Six salles murées, une garde par salle, chacune plus retorse que la précédente."),
            ("alien", "Chasse à l'alien", Difficulty.Difficile, AlienScene,
                "Un boss qui s'endurcit contre ce qui le frappe, et qui se dérobe à mi-combat."),
            ("rats", "Cave aux rats", Difficulty.Facile, RatHuntScene,
                "Sept bêtes qui détalent. Il faut les rattraper avant de les frapper."),
            ("convoi", "Le convoi", Difficulty.Moyen, ConvoyScene,
                "Une charrette qui avance seule, et des brigands qui viennent la casser."),
            ("colisee", "Le colisée", Difficulty.Difficile, ColosseumScene,
                "Cinq vagues d'assaillants venus des autres niveaux, puis un gardien."),
            ("dedale", "Le dédale aux coffres", Difficulty.Difficile, VaultScene,
                "Un labyrinthe immense dont il faut ressortir. Les coffres qu'on y ouvre arment ceux qui font le détour.")
        };

        /// <summary>
        /// Caractéristiques de base des trois types d'armes, frappe et tour compris. Chacune porte
        /// sa propre nature de coup, ce qui donne son sens à l'alternance devant un ennemi qui
        /// s'endurcit : trois armes qui trancheraient toutes ne laisseraient aucune parade.
        ///
        /// Frappe et tour tiennent dans la même table plutôt que dans deux : deux tables indexées
        /// par type d'arme finiraient par diverger, et une arme se retrouverait avec le tour d'une
        /// autre sans que rien ne le signale.
        ///
        /// Les tours sont taillés pour aller avec la cadence : la parade convient à l'épée, assez
        /// lente pour qu'attendre coûte peu ; la ruée va à la rapière, qui n'encaisse rien et doit
        /// s'écarter ; le coup lourd revient à la massue, dont on frappe déjà rarement.
        /// </summary>
        private static readonly WeaponBlueprint[] s_weapons =
        {
            // La parade retire 70 % des dégâts pendant deux secondes et demie au plus.
            new WeaponBlueprint
            {
                Type = WeaponType.Epee,
                Damage = DamageType.Tranchant,
                Name = "Épée",
                BaseDamage = 12f,
                AttacksPerSecond = 1.4f,
                Range = 2.2f,
                Spell = WeaponSpell.Parade,
                SpellCooldown = 6f,
                SpellSeconds = 2.5f,
                SpellPower = 0.7f,

                // Elle suit sa piste en dégâts et reprend à ce qu'elle blesse : 3 % de vol de vie
                // au premier palier, 9 % au second. Une arme qui tient sa position doit pouvoir la
                // tenir longtemps, et c'est la seule qui se soigne en frappant.
                DamagePerTierPoint = 1f,
                LifeStealPerTierPoint = 0.005f
            },

            // Quatre coups par seconde, et un seul touché à la fois : c'est une pointe. Elle rend
            // en cadence ce qu'elle perd en portée d'arc — devant une salle qui se remplit, elle
            // devra choisir qui elle perce pendant que l'épée fauche tout ce qui passe.
            //
            // La ruée part à 22 m/s et s'éteint d'elle-même : sa durée est celle de son élan.
            new WeaponBlueprint
            {
                Type = WeaponType.Rapiere,
                Damage = DamageType.Percant,
                Name = "Rapière",
                BaseDamage = 8f,
                AttacksPerSecond = 4f,
                Range = 2.6f,
                SingleTarget = true,
                Spell = WeaponSpell.Dash,
                SpellCooldown = 3.5f,
                SpellSeconds = 0.25f,
                SpellPower = 22f,

                // Elle convertit ses paliers en cadence plutôt qu'en force : 4 coups par seconde
                // à neuf, 4,3 puis 5 une fois travaillée. Ses dégâts montent peu — piquer plus
                // vite est déjà ce qu'elle sait faire de mieux.
                DamagePerTierPoint = 0.35f,
                AttacksPerSecondPerTierPoint = 0.055f
            },

            // Le coup lourd se prépare un tiers de seconde, puis frappe au double et repousse.
            new WeaponBlueprint
            {
                Type = WeaponType.Massue,
                Damage = DamageType.Contondant,
                Name = "Massue",
                BaseDamage = 22f,
                AttacksPerSecond = 0.7f,
                Range = 1.8f,
                Spell = WeaponSpell.CoupLourd,
                SpellCooldown = 7f,
                SpellSeconds = 0.35f,
                SpellPower = 2f,
                SpellKnockback = 14f,

                // Elle s'alourdit en gagnant en force : 22 dégâts à 0,7 coup par seconde à neuf,
                // 56 à 0,5 une fois au dernier palier. On la travaille en sachant qu'on frappera
                // moins souvent, et ce choix-là est tout ce qui la distingue des deux autres.
                DamagePerTierPoint = 1.9f,
                AttacksPerSecondPerTierPoint = -0.011f
            }
        };

        /// <summary>
        /// Une ligne de la table des armes. Nommée plutôt que rangée dans un n-uplet de onze
        /// colonnes : à ce nombre-là, l'ordre des valeurs n'est plus lisible au premier coup d'œil,
        /// et deux chiffres échangés donneraient une arme silencieusement fausse.
        /// </summary>
        private struct WeaponBlueprint
        {
            public WeaponType Type;
            public DamageType Damage;
            public string Name;
            public float BaseDamage;
            public float AttacksPerSecond;
            public float Range;
            public bool SingleTarget;
            public WeaponSpell Spell;
            public float SpellCooldown;
            public float SpellSeconds;
            public float SpellPower;
            public float SpellKnockback;
            public float DamagePerTierPoint;
            public float AttacksPerSecondPerTierPoint;
            public float LifeStealPerTierPoint;
        }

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

            foreach (WeaponBlueprint weapon in s_weapons)
            {
                // Chaque type d'arme a sa propre piste : 0 / 150 / 400, en dégâts.
                tracks.Add(new UpgradeTrack(UpgradeKey.ForWeapon(weapon.Type), new[]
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

            foreach (WeaponBlueprint weapon in s_weapons)
            {
                WeaponDefinition definition = LoadOrCreate<WeaponDefinition>($"{WeaponsFolder}/{weapon.Type}.asset");
                definition.Configure(
                    weapon.Type,
                    weapon.Damage,
                    weapon.Name,
                    weapon.BaseDamage,
                    weapon.AttacksPerSecond,
                    weapon.Range,
                    weapon.SingleTarget);
                definition.ConfigureSpell(weapon.Spell, weapon.SpellCooldown, weapon.SpellSeconds, weapon.SpellPower, weapon.SpellKnockback);
                definition.ConfigureUpgrades(weapon.DamagePerTierPoint, weapon.AttacksPerSecondPerTierPoint, weapon.LifeStealPerTierPoint);
                EditorUtility.SetDirty(definition);
                definitions.Add(definition);
            }

            WeaponCatalog catalog = LoadOrCreate<WeaponCatalog>(WeaponCatalogPath);
            catalog.Configure(definitions);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        /// <summary>Chemin de l'outil du ménage, hors catalogue : on ne l'achète pas, on le reçoit.</summary>
        public const string BroomPath = WeaponsFolder + "/Balai.asset";

        /// <summary>
        /// Écrit le balai. À part des trois armes, et volontairement absent du catalogue : ce qui
        /// s'y trouve remplit l'armurerie et reçoit une piste d'amélioration, or un balai ne
        /// s'achète pas et ne se perfectionne pas. C'est le niveau qui le met en main.
        /// </summary>
        public static WeaponDefinition BuildBroom()
        {
            EditorFolders.Ensure(WeaponsFolder);

            WeaponDefinition broom = LoadOrCreate<WeaponDefinition>(BroomPath);

            // Rapide et sans force : il défait des tas de poussière, pas des gardes.
            broom.Configure(WeaponType.Balai, DamageType.Contondant, "Balai", 12f, 2f, 2.6f);
            broom.ConfigureSpell(WeaponSpell.Aucun, 0f, 0f, 0f, 0f);
            EditorUtility.SetDirty(broom);
            return broom;
        }

        public static LevelCatalog BuildLevelCatalog()
        {
            EditorFolders.Ensure(LevelsFolder);
            List<LevelDefinition> levels = new List<LevelDefinition>();

            foreach ((string id, string name, Difficulty pool, string scene, string description) in s_levels)
            {
                LevelDefinition level = LoadOrCreate<LevelDefinition>($"{LevelsFolder}/{id}.asset");
                level.Configure(id, name, pool, scene, description);
                EditorUtility.SetDirty(level);
                levels.Add(level);
            }

            LevelCatalog catalog = LoadOrCreate<LevelCatalog>(LevelCatalogPath);
            catalog.Configure(levels);
            EditorUtility.SetDirty(catalog);
            return catalog;
        }

        /// <summary>
        /// Tient à jour la liste des rôles habillables, sans jamais toucher aux modèles posés.
        ///
        /// La liste des rôles n'est pas écrite ici : elle est <b>relevée sur les matériaux</b>. Un
        /// rôle existe exactement quand le montage a peint quelque chose sous ce nom, et la
        /// palette est donc la seule source qui ne puisse pas mentir — une liste tenue à la main
        /// aurait oublié un mur au premier niveau ajouté.
        ///
        /// C'est le seul asset du montage qui se met à jour au lieu de se refaire. Tout le reste
        /// est reproductible et donc jetable ; celui-ci porte des liaisons vers des fichiers que
        /// personne ne sait recréer, et les perdre coûterait une soirée de reglissage.
        /// </summary>
        public static ArtCatalog BuildArtCatalog()
        {
            ArtCatalog catalog = LoadOrCreate<ArtCatalog>(ArtDresser.CatalogPath);
            IReadOnlyList<string> orphans = catalog.Refresh(PaintedRoles());
            EditorUtility.SetDirty(catalog);

            foreach (string orphan in orphans)
            {
                Debug.LogWarning(
                    $"CatalogBuilder : le rôle {orphan} porte un modèle mais n'est plus peint nulle part. "
                    + "Sa ligne est gardée — à toi de la retirer si le rôle a été renommé.");
            }

            return catalog;
        }

        /// <summary>
        /// Les rôles que le montage sait habiller : un par matériau écrit dans la palette, plus un
        /// par arme.
        ///
        /// Les armes font exception parce qu'elles n'ont pas de matériau à elles. Une épée est un
        /// assemblage de quatre primitives — lame, garde, poignée, pommeau — chacune peinte de son
        /// propre rôle, et aucun de ces quatre-là ne désigne l'épée. Un modèle d'épée qui se
        /// brancherait sur <c>WeaponSteel</c> remplacerait la lame de la rapière et celle de la
        /// massue par la même, ce qui n'a pas de sens. Le rôle qu'il faut est l'arme entière, et le
        /// seul endroit où ce vocabulaire est déjà tenu juste est <see cref="WeaponType"/> lui-même.
        /// </summary>
        private static IEnumerable<string> PaintedRoles()
        {
            foreach (string weapon in System.Enum.GetNames(typeof(WeaponType)))
            {
                yield return weapon;
            }

            if (!Directory.Exists(MaterialBuilder.MaterialsFolder))
            {
                yield break;
            }

            foreach (string path in Directory.GetFiles(MaterialBuilder.MaterialsFolder, "*.mat"))
            {
                yield return Path.GetFileNameWithoutExtension(path);
            }
        }

        /// <summary>Chemin du catalogue de sons, à côté de celui de l'art.</summary>
        public const string SoundCatalogPath = SettingsFolder + "/SoundCatalog.asset";

        /// <summary>
        /// Tient à jour la liste des rôles sonores, calqué sur <see cref="BuildArtCatalog"/>.
        ///
        /// Contrairement aux rôles d'art, le vocabulaire sonore n'est pas relevé sur un dossier :
        /// il est déclaré une bonne fois dans <see cref="SoundRoles.All"/> — voir sa note pour le
        /// pourquoi. Un rôle resté silencieux reçoit ici les clips que la convention de nom trouve
        /// sous <see cref="SoundDresser.ClipsFolder"/> ; un rôle déjà pourvu, par la main de Jules
        /// ou par un montage précédent, n'est jamais reconsidéré — <c>Adopt</c> ne touche que les
        /// entrées encore vides.
        /// </summary>
        public static SoundCatalog BuildSoundCatalog()
        {
            SoundCatalog catalog = LoadOrCreate<SoundCatalog>(SoundCatalogPath);
            IReadOnlyList<string> orphans = catalog.Refresh(SoundRoles.All);

            foreach (SoundEntry entry in catalog.Entries)
            {
                if (entry == null || !entry.IsSilent)
                {
                    continue;
                }

                IReadOnlyList<AudioClip> found = SoundDresser.FindByConvention(entry.Role);

                if (found.Count == 0)
                {
                    continue;
                }

                // Une entrée neuve et encore vide n'a que ses valeurs par défaut à perdre : Adopt
                // recopie aussi la famille et le volume de ce gabarit jetable, mais ils valent ceux
                // que l'entrée porte déjà tant que personne n'y a touché à la main.
                AudioClip[] clips = new AudioClip[found.Count];

                for (int i = 0; i < found.Count; i++)
                {
                    clips[i] = found[i];
                }

                entry.Adopt(new SoundEntry(entry.Role, entry.Family, clips));
            }

            EditorUtility.SetDirty(catalog);

            foreach (string orphan in orphans)
            {
                Debug.LogWarning(
                    $"CatalogBuilder : le rôle sonore {orphan} porte des clips mais n'est plus déclaré dans "
                    + "SoundRoles. Sa ligne est gardée — à toi de la retirer si le rôle a été renommé.");
            }

            return catalog;
        }

        /// <summary>Les noms de scènes attendus par les définitions de niveaux.</summary>
        public static IEnumerable<string> LevelSceneNames()
        {
            foreach ((_, _, _, string scene, _) in s_levels)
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
