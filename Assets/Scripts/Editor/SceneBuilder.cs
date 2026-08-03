using System.Collections.Generic;
using System.IO;
using Donjon.Core.Economy;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using Donjon.Core.Session;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Donjon.Editor
{
    /// <summary>
    /// Crée les scènes du jeu, y pose l'amorce de la boucle et les déclare dans les Build Settings.
    /// Rejouable : une scène déjà présente est rouverte et complétée, jamais dupliquée.
    /// </summary>
    public static class SceneBuilder
    {
        public const string ScenesFolder = "Assets/Scenes";
        public const string LevelScenesFolder = ScenesFolder + "/Levels";
        public const string SessionSceneName = "Session";
        public const string HubSceneName = "Hub";

        public static void BuildAll(LevelCatalog levelCatalog, UpgradeCatalog upgradeCatalog)
        {
            List<string> scenePaths = new List<string>
            {
                BuildSessionScene(levelCatalog, upgradeCatalog),
                BuildHubScene()
            };

            foreach (string sceneName in CatalogBuilder.LevelSceneNames())
            {
                scenePaths.Add(BuildEmptyLevelScene(sceneName));
            }

            RegisterInBuildSettings(scenePaths);
        }

        private static string BuildSessionScene(LevelCatalog levelCatalog, UpgradeCatalog upgradeCatalog)
        {
            string path = $"{ScenesFolder}/{SessionSceneName}.unity";
            Scene scene = OpenOrCreate(path);

            // L'amorce vit dans la première scène et survit ensuite à tous les chargements.
            GameObject bootstrap = FindOrCreate("Bootstrap");
            GameSession session = EnsureComponent<GameSession>(bootstrap);
            GameFlowController flow = EnsureComponent<GameFlowController>(bootstrap);
            SetReference(flow, "_levelCatalog", levelCatalog);
            SetReference(flow, "_upgradeCatalog", upgradeCatalog);
            SetString(flow, "_hubSceneName", HubSceneName);

            EnsureCamera();
            UiBuilder.BuildSessionScreen();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string BuildHubScene()
        {
            string path = $"{ScenesFolder}/{HubSceneName}.unity";
            Scene scene = OpenOrCreate(path);

            EnsureCamera();
            EnsureGround();
            UiBuilder.BuildHubUi();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static string BuildEmptyLevelScene(string sceneName)
        {
            EnsureFolder(LevelScenesFolder);
            string path = $"{LevelScenesFolder}/{sceneName}.unity";
            Scene scene = OpenOrCreate(path);

            EnsureCamera();
            EnsureGround();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, path);
            return path;
        }

        private static Scene OpenOrCreate(string path)
        {
            EnsureFolder(Path.GetDirectoryName(path)?.Replace('\\', '/'));

            if (File.Exists(path))
            {
                return EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, path);
            return scene;
        }

        private static void EnsureCamera()
        {
            if (Object.FindFirstObjectByType<Camera>() != null)
            {
                return;
            }

            GameObject go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
            go.transform.position = new Vector3(0f, 3f, -8f);
        }

        private static void EnsureGround()
        {
            if (GameObject.Find("Ground") != null)
            {
                return;
            }

            GameObject ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Ground";
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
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

        private static void SetReference(Object target, string fieldName, Object value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(fieldName);

            if (property == null)
            {
                Debug.LogError($"SceneBuilder : champ {fieldName} introuvable sur {target.GetType().Name}.");
                return;
            }

            property.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void SetString(Object target, string fieldName, string value)
        {
            SerializedObject so = new SerializedObject(target);
            SerializedProperty property = so.FindProperty(fieldName);

            if (property == null)
            {
                Debug.LogError($"SceneBuilder : champ {fieldName} introuvable sur {target.GetType().Name}.");
                return;
            }

            property.stringValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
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
