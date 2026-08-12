using System.Collections.Generic;
using System.IO;
using Donjon.Core.Audio;
using Donjon.Core.Economy;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using Donjon.Core.Net;
using Donjon.Gameplay.Audio;
using Donjon.Gameplay.Player;
using Donjon.Core.Session;
using Donjon.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Donjon.Editor
{
    /// <summary>
    /// Crée les scènes du jeu, y pose l'amorce de la boucle, l'avatar et le contenu de chaque
    /// niveau, puis les déclare dans les Build Settings.
    /// Rejouable : une scène déjà présente est rouverte et complétée, jamais dupliquée.
    /// </summary>
    public static class SceneBuilder
    {
        public const string ScenesFolder = "Assets/Scenes";
        public const string LevelScenesFolder = ScenesFolder + "/Levels";
        public const string MainMenuSceneName = "MainMenu";
        public const string SessionSceneName = "Session";
        public const string HubSceneName = "Hub";

        /// <summary>La couche portée par les sols, celle que le saut interroge pour se savoir posé.</summary>
        public const string GroundLayerName = "Ground";

        /// <summary>Le sol commun à toutes les scènes, que les niveaux étendus redimensionnent.</summary>
        public const string GroundObjectName = "Ground";
        private const string PlayerObjectName = "Player";
        private const string PlayerSpawnPointName = "PlayerSpawnPoint";
        private const string BootstrapName = "Bootstrap";
        private const string ShopCounterName = "ShopCounter";
        private const string ArmoryRackName = "ArmoryRack";
        private const string QuestBoardName = "QuestBoard";
        private const string StandaloneCameraName = "Main Camera";

        /// <summary>Rayon de la zone qui détecte l'approche d'un point d'intérêt du hub.</summary>
        private const float StationReach = 3f;

        /// <summary>Le point d'apparition de l'avatar, en retrait de ce que chaque scène pose devant lui.</summary>
        private static readonly Vector3 s_playerSpawn = new Vector3(0f, PrefabBuilder.SpawnHeight, -6f);

        /// <summary>
        /// Monte les six scènes. Ne reçoit aucun catalogue : ceux-ci sont rechargés scène par
        /// scène, une fois qu'elle est ouverte, faute de quoi ils y seraient écrits vides.
        /// </summary>
        public static void BuildAll()
        {
            // L'avatar se monte avant les scènes : chacune d'elles en pose une instance, il doit
            // donc déjà exister en tant qu'asset quand la première scène s'ouvre.
            GameObject playerPrefab = PrefabBuilder.BuildPlayerPrefab();

            List<string> scenePaths = new List<string>
            {
                BuildMainMenuScene(),
                BuildSessionScene(),
                BuildHubScene(playerPrefab)
            };

            foreach (string sceneName in CatalogBuilder.LevelSceneNames())
            {
                scenePaths.Add(BuildLevelScene(sceneName, playerPrefab));
            }

            RegisterInBuildSettings(scenePaths);
        }

        /// <summary>
        /// Monte le menu principal, première scène du jeu. Sans amorce de boucle : rien n'y est
        /// jouable, et la poser ferait charger la sauvegarde avant même qu'on ait cliqué sur Jouer.
        /// </summary>
        private static string BuildMainMenuScene()
        {
            string path = $"{ScenesFolder}/{MainMenuSceneName}.unity";
            Scene scene = OpenOrCreate(path);

            EnsureCamera();
            UiBuilder.BuildMainMenu(SessionSceneName);

            return Save(scene, path);
        }

        private static string BuildSessionScene()
        {
            string path = $"{ScenesFolder}/{SessionSceneName}.unity";
            Scene scene = OpenOrCreate(path);

            EnsureBootstrap();

            // Seule scène sans avatar : elle n'a que son écran de composition, il lui faut donc
            // une caméra à elle.
            EnsureCamera();
            UiBuilder.BuildSessionScreen();

            return Save(scene, path);
        }

        private static string BuildHubScene(GameObject playerPrefab)
        {
            string path = $"{ScenesFolder}/{HubSceneName}.unity";
            Scene scene = OpenOrCreate(path);

            EnsureBootstrap();
            EnsureGround();
            EnsurePlayer(playerPrefab);

            HubUi ui = UiBuilder.BuildHubUi();
            UiBuilder.BuildPlayerHud();

            // Les trois points d'intérêt encerclent le point d'apparition sans qu'aucune de leurs
            // zones ne l'atteigne : l'équipe les voit tous les trois en arrivant, et n'ouvre aucun
            // panneau d'emblée.
            BuildStation(ShopCounterName, new Vector3(6f, 0.5f, 0f), new Vector3(3f, 1f, 1.5f), ui.Shop, Palette.ShopCounter);
            BuildStation(ArmoryRackName, new Vector3(0f, 1f, 7f), new Vector3(4f, 2f, 0.5f), ui.Armory, Palette.ArmoryRack);
            BuildStation(QuestBoardName, new Vector3(-6f, 1f, 0f), new Vector3(0.4f, 2f, 3f), ui.QuestBoard, Palette.QuestBoard);

            // Le hub est une carte comme les autres, et on y tombait du bord comme ailleurs.
            LevelSceneBuilder.EncloseGround();

            return Save(scene, path);
        }

        private static string BuildLevelScene(string sceneName, GameObject playerPrefab)
        {
            EditorFolders.Ensure(LevelScenesFolder);
            string path = $"{LevelScenesFolder}/{sceneName}.unity";
            Scene scene = OpenOrCreate(path);

            EnsureBootstrap();
            EnsureGround();
            GameObject player = EnsurePlayer(playerPrefab);

            // L'ATH est surtout utile ici : c'est en niveau qu'on encaisse des coups et qu'on
            // attend que l'arme se recharge.
            UiBuilder.BuildPlayerHud();

            LevelSceneBuilder.BuildContent(sceneName, player);
            PlaceSpawnPoint(player);

            return Save(scene, path);
        }

        /// <summary>
        /// Pose l'amorce de la boucle : la session, le lanceur réseau et le contrôleur de flux,
        /// catalogues affectés.
        /// Elle est dans toutes les scènes et non dans la seule scène de session, sinon lancer le
        /// hub ou un niveau directement depuis l'éditeur donnerait une scène sans boucle : offre
        /// vide, tableau de quêtes à trois cartes mortes et shop inerte. Le doublon qu'elle produit
        /// quand on arrive par la boucle se retire de lui-même à son réveil.
        ///
        /// Les catalogues sont rechargés ici, dans la scène déjà ouverte, et non reçus en
        /// paramètre : voir <see cref="CatalogBuilder.Load{T}"/>.
        /// </summary>
        private static void EnsureBootstrap()
        {
            GameObject bootstrap = FindOrCreate(BootstrapName);
            EnsureComponent<GameSession>(bootstrap);

            // Le lanceur va jusqu'à porter le runner sur cet objet, et c'est voulu : l'amorce
            // survit aux changements de scène, la connexion aussi. Posée ailleurs, elle tomberait
            // à l'entrée dans le hub.
            NetworkLauncher launcher = EnsureComponent<NetworkLauncher>(bootstrap);

            // Les intentions du joueur et la création des avatars vivent sur la même amorce, et
            // pour la même raison qu'elle : elles doivent survivre au changement de scène. Le
            // relevé des touches est réclamé par le simulateur à des instants où l'avatar peut
            // très bien ne pas exister — au premier pas de chaque niveau, notamment.
            LocalInputSource inputSource = EnsureComponent<LocalInputSource>(bootstrap);
            EditorSerialization.SetReference(inputSource, "_moveAction", PrefabBuilder.FindPlayerAction("Move"));
            EditorSerialization.SetReference(inputSource, "_lookAction", PrefabBuilder.FindPlayerAction("Look"));
            EditorSerialization.SetReference(inputSource, "_jumpAction", PrefabBuilder.FindPlayerAction("Jump"));
            EditorSerialization.SetReference(inputSource, "_attackAction", PrefabBuilder.FindPlayerAction("Attack"));
            EditorSerialization.SetReference(inputSource, "_spellAction", PrefabBuilder.FindPlayerAction("Spell"));
            EditorSerialization.SetReference(inputSource, "_interactAction", PrefabBuilder.FindPlayerAction("Interact"));

            PlayerSpawner spawner = EnsureComponent<PlayerSpawner>(bootstrap);
            EditorSerialization.SetReference(
                spawner,
                "_playerPrefab",
                AssetDatabase.LoadAssetAtPath<GameObject>(PrefabBuilder.PlayerPrefabPath)?.GetComponent<Fusion.NetworkObject>());
            EditorSerialization.SetFloat(spawner, "_spawnHeight", PrefabBuilder.SpawnHeight);

            GameFlowController flow = EnsureComponent<GameFlowController>(bootstrap);

            EditorSerialization.SetReference(
                flow, "_levelCatalog", CatalogBuilder.Load<LevelCatalog>(CatalogBuilder.LevelCatalogPath));
            EditorSerialization.SetReference(
                flow, "_upgradeCatalog", CatalogBuilder.Load<UpgradeCatalog>(CatalogBuilder.UpgradeCatalogPath));
            EditorSerialization.SetReference(
                flow, "_weaponCatalog", CatalogBuilder.Load<WeaponCatalog>(CatalogBuilder.WeaponCatalogPath));
            EditorSerialization.SetString(flow, "_hubSceneName", HubSceneName);
            EditorSerialization.SetString(launcher, "_mainMenuSceneName", MainMenuSceneName);

            EnsureSound(bootstrap);
        }

        /// <summary>
        /// Pose le directeur de sons et son oreille, et lie le catalogue une fois la scène ouverte.
        ///
        /// Le catalogue est rechargé ici et non transporté depuis avant l'ouverture de la scène :
        /// c'est le piège que <c>CLAUDE.md</c> documente, déjà payé une fois sur les catalogues de
        /// niveaux — un asset chargé avant s'écrit « None » en silence, et le jeu se lance sans un
        /// bruit sans qu'aucun message ne l'explique.
        /// </summary>
        private static void EnsureSound(GameObject bootstrap)
        {
            SoundDirector director = EnsureComponent<SoundDirector>(bootstrap);
            EditorSerialization.SetReference(
                director, "_catalog", CatalogBuilder.Load<SoundCatalog>(CatalogBuilder.SoundCatalogPath));

            EnsureComponent<SoundListenerRig>(bootstrap);
        }

        /// <summary>
        /// Pose l'avatar dans la scène, ou repositionne celui qui s'y trouve déjà. L'instance reste
        /// liée au prefab : régler l'avatar une fois le propage à toutes les scènes qui le portent.
        /// </summary>
        private static GameObject EnsurePlayer(GameObject prefab)
        {
            if (prefab == null)
            {
                Debug.LogError("SceneBuilder : aucun prefab d'avatar, la scène restera injouable.");
                return null;
            }

            GameObject player = GameObject.Find(PlayerObjectName);

            // Un objet de ce nom qui ne vient pas du prefab est un reste d'un montage antérieur :
            // le garder ferait cohabiter deux avatars dont un seul suivrait les réglages.
            if (player != null && PrefabUtility.GetCorrespondingObjectFromSource(player) == null)
            {
                Object.DestroyImmediate(player);
                player = null;
            }

            if (player == null)
            {
                player = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                player.name = PlayerObjectName;
            }

            player.transform.SetPositionAndRotation(s_playerSpawn, Quaternion.identity);
            PlaceSpawnPoint(player);

            // Cet exemplaire-ci, et lui seul, doit s'effacer quand une partie en ligne prend la
            // main. Le marquer ici plutôt que sur le prefab est ce qui distingue le posé du créé :
            // les avatars que l'hôte fait naître sortent du même prefab, et un marquage porté par
            // celui-ci les aurait fait se retirer à leur propre naissance.
            SceneAvatar placed = player.GetComponent<SceneAvatar>();

            if (placed != null)
            {
                EditorSerialization.SetBool(placed, "_isSceneCopy", true);
            }

            // L'avatar porte sa propre caméra : celle laissée par un montage antérieur ferait
            // doublon, avec deux AudioListener actifs et un avertissement à chaque lancement.
            RemoveStandaloneCamera(player);
            return player;
        }

        /// <summary>
        /// Pose un point d'intérêt du hub : un bloc visible, et à côté un volume en déclencheur qui
        /// détecte l'approche. Deux objets plutôt qu'un, parce qu'un même collider ne peut pas être
        /// à la fois solide et déclencheur, et parce qu'un volume enfant hériterait de l'échelle du
        /// bloc, qui n'est pas uniforme.
        /// </summary>
        /// <summary>
        /// Pose un point d'intérêt : un corps visible, une zone d'approche et le panneau qu'elle
        /// ouvre. Publique parce qu'un niveau peut en vouloir un — l'antichambre de l'alien y pose
        /// son armurerie, et rien ne justifierait d'en écrire une seconde version.
        /// </summary>
        public static void BuildStation(string name, Vector3 position, Vector3 scale, HubStation ui, Color color)
        {
            GameObject body = GameObject.Find(name);

            if (body == null)
            {
                body = GameObject.CreatePrimitive(PrimitiveType.Cube);
                body.name = name;
            }

            body.transform.position = position;
            body.transform.localScale = scale;

            // Chaque point d'intérêt a sa couleur : trois cubes gris identiques obligeraient à
            // s'approcher de chacun pour savoir lequel est le shop.
            MaterialBuilder.Paint(body, name, color);

            GameObject zone = FindOrCreate($"{name}Zone");
            zone.transform.position = position;

            // Le collider avant le composant : PanelInteractable exige un collider, et Unity lui en
            // ajouterait un solide d'office si la zone n'en portait pas déjà un en déclencheur.
            SphereCollider trigger = EnsureComponent<SphereCollider>(zone);
            trigger.isTrigger = true;
            trigger.radius = StationReach;

            PanelInteractable interactable = EnsureComponent<PanelInteractable>(zone);
            EditorSerialization.SetReference(interactable, "_interactAction", PrefabBuilder.FindPlayerAction("Interact"));
            EditorSerialization.SetReference(interactable, "_panel", ui.Panel);
            EditorSerialization.SetReference(interactable, "_promptUI", ui.Prompt);
        }

        private static Scene OpenOrCreate(string path)
        {
            EditorFolders.Ensure(Path.GetDirectoryName(path)?.Replace('\\', '/'));

            if (File.Exists(path))
            {
                return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, path);
            return scene;
        }

        private static string Save(Scene scene, string path)
        {
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        /// <summary>
        /// Pose le repère d'apparition là où se trouve l'avatar.
        ///
        /// Le repère reste dans la scène quand l'avatar la quitte : en partie en ligne, il n'y a
        /// plus d'avatar posé, et c'est lui qui dit à l'hôte où créer les siens. Les deux façons de
        /// jouer partent ainsi du même endroit sans tenir deux listes de coordonnées.
        ///
        /// D'où le second appel, après le montage du niveau : plusieurs niveaux déplacent l'avatar
        /// chez eux — sur le plateau de la charrette, dans la case d'entrée du dédale — et le repère
        /// serait sinon resté au point de départ commun, c'est-à-dire à côté du convoi et hors du
        /// dédale.
        /// </summary>
        private static void PlaceSpawnPoint(GameObject player)
        {
            if (player == null)
            {
                return;
            }

            GameObject spawnPoint = FindOrCreate(PlayerSpawnPointName);
            spawnPoint.transform.SetPositionAndRotation(player.transform.position, player.transform.rotation);
            EnsureComponent<PlayerSpawnPoint>(spawnPoint);
        }

        private static void EnsureCamera()
        {
            if (Object.FindFirstObjectByType<Camera>() != null)
            {
                return;
            }

            GameObject go = new GameObject(StandaloneCameraName);
            go.tag = "MainCamera";
            go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            go.transform.position = new Vector3(0f, 3f, -8f);
        }

        private static void RemoveStandaloneCamera(GameObject player)
        {
            GameObject camera = GameObject.Find(StandaloneCameraName);

            if (camera == null || (player != null && camera.transform.IsChildOf(player.transform)))
            {
                return;
            }

            Object.DestroyImmediate(camera);
        }

        private static void EnsureGround()
        {
            GameObject ground = GameObject.Find(GroundObjectName);

            if (ground == null)
            {
                ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
                ground.name = GroundObjectName;
            }

            ground.transform.position = Vector3.zero;
            ground.transform.localScale = new Vector3(4f, 1f, 4f);

            int layer = LayerMask.NameToLayer(GroundLayerName);

            if (layer < 0)
            {
                Debug.LogError($"SceneBuilder : la couche {GroundLayerName} n'existe pas, le saut ne fonctionnera pas.");
                return;
            }

            // Sans cette couche, la sphère de contrôle sous les pieds ne rencontre rien et le
            // joueur se croit en l'air en permanence.
            ground.layer = layer;

            MaterialBuilder.Paint(ground, "Ground", Palette.Ground);
        }

        private static GameObject FindOrCreate(string name)
        {
            GameObject existing = GameObject.Find(name);
            return existing != null ? existing : new GameObject(name);
        }

        private static void RegisterInBuildSettings(IReadOnlyList<string> scenePaths)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            HashSet<string> registered = new HashSet<string>();

            // La scène de session passe en premier : c'est l'écran d'ouverture du jeu.
            foreach (string path in scenePaths)
            {
                if (registered.Add(path))
                {
                    scenes.Add(new EditorBuildSettingsScene(path, true));
                }
            }

            foreach (EditorBuildSettingsScene existing in EditorBuildSettings.scenes)
            {
                if (registered.Add(existing.path))
                {
                    scenes.Add(existing);
                }
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }
    }
}
