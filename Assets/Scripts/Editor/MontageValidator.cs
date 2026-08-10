using System;
using System.Collections.Generic;
using System.Reflection;
using Donjon.Core.Net;
using Fusion;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace Donjon.Editor
{
    /// <summary>
    /// Constate ce que les prefabs de créatures et les scènes de niveau portent réellement, et rend
    /// ses plaintes nommées — sur le modèle d'<c>UpgradeCatalog.Validate</c> : cette routine ne
    /// journalise rien elle-même, elle rend une liste que l'appelant décide d'afficher ou d'exiger
    /// vide. Liste vide veut dire montage sain.
    ///
    /// Il attrape quatre pannes déjà vues sur ce dépôt, jamais des inquiétudes :
    /// <list type="bullet">
    /// <item>un modèle que l'hôte doit faire naître resté un objet de scène au lieu d'un prefab —
    /// le coffre et le trésor du dédale, deux abordeurs sur cinq en haute mer ;</item>
    /// <item>un champ sérialisé de modèle laissé vide — le piège documenté du dépôt : un asset
    /// chargé avant l'ouverture de sa scène s'y écrit « None » sans la moindre erreur ;</item>
    /// <item>une créature ou un mobile de scène qui porte une conduite
    /// (<see cref="ISimulatedBrain"/>) sans porter <see cref="SimulationPump"/> pour la jouer — le
    /// trou qui a rendu inertes les douze conduites converties. La règle porte sur la conduite, pas
    /// sur l'identité réseau (<see cref="NetworkObject"/>) : l'avatar du joueur porte
    /// <c>NetworkObject</c> et <c>NetworkTransform</c> sans jamais implémenter
    /// <c>ISimulatedBrain</c>, il applique son déplacement dans son propre
    /// <c>FixedUpdateNetwork</c> et n'a donc rien à faire jouer par la pompe. Une règle assise sur
    /// l'identité réseau seule l'aurait signalé à tort — sur le prefab et sur ses huit instances de
    /// scène — sans qu'aucun passage du menu ne puisse jamais effacer la plainte, puisque aucune
    /// fabrique n'a de raison de poser une pompe sans conduite à jouer sur l'avatar ;</item>
    /// <item>un prefab que l'hôte doit faire naître mais que Fusion ne connaît pas — l'étiquette
    /// <c>FusionPrefab</c> absente de son import.</item>
    /// </list>
    ///
    /// Les modèles à contrôler ne sont <b>pas</b> une liste de niveaux écrite à la main — une telle
    /// liste se périmerait au premier niveau ajouté, exactement la panne qu'on répare ici. Ils sont
    /// trouvés par ce que les composants exposent : tout champ sérialisé de type <c>GameObject</c>
    /// ou <see cref="NetworkObject"/> (ou d'une collection de l'un des deux) dont le nom se termine
    /// par <c>Template</c>/<c>Templates</c> ou <c>Prefab</c>/<c>Prefabs</c> est un candidat. C'est
    /// la convention que le dépôt s'est déjà donnée de lui-même — <c>_chestTemplate</c>,
    /// <c>_treasureTemplate</c>, <c>_beastTemplate</c>, <c>_boarderTemplate</c>,
    /// <c>_ballTemplate</c>, <c>_ratPrefab</c>, <c>_pilePrefab</c>, <c>_clonePrefab</c>,
    /// <c>_templates</c>, et <c>PlayerSpawner._playerPrefab</c> (typé <c>NetworkObject</c>, la
    /// forme idiomatique d'une source de naissance sous Fusion). Le nom seul ne suffit pas à écarter
    /// un faux positif : <c>_rowTemplate</c> (<see cref="Donjon.UI.ArmoryPanel"/>,
    /// <see cref="Donjon.UI.ShopPanel"/>) porte le même suffixe. C'est la porte de type —
    /// <c>GameObject</c>, <c>NetworkObject</c>, ou une collection de l'un des deux — qui l'écarte :
    /// un gabarit de ligne d'interface est typé sur son propre composant (<c>WeaponChoiceRow</c>,
    /// <c>UpgradeTrackRow</c>), jamais sur l'un de ces deux-là.
    ///
    /// Constater une scène de niveau demande de l'ouvrir dans l'éditeur — en mode Édition, jamais en
    /// mode Lecture : rien ici n'entre en partie, aucun simulateur n'est démarré, et c'est ce qui
    /// tient la promesse « sans scène ouverte en jeu » du chantier. Le prix de cet examen est un
    /// effet de bord assumé, le même que celui de « Monter le projet » : la scène ouverte dans
    /// l'éditeur au moment de l'appel change. La routine referme sur celle qui était ouverte avant
    /// elle, mais ne peut rien pour des modifications non enregistrées qui s'y trouvaient déjà — au
    /// même titre que le reste du montage, elle suppose un éditeur propre avant de la lancer.
    /// </summary>
    public static class MontageValidator
    {
        private const string PrefabRootFolder = "Assets/Prefabs";
        private const string LevelSceneFolder = "Assets/Scenes/Levels";
        private const string FusionPrefabLabel = "FusionPrefab";

        /// <summary>Parcourt les prefabs de créatures et les scènes de niveau, et rend la liste des plaintes.</summary>
        public static IReadOnlyList<string> Validate()
        {
            List<string> complaints = new List<string>();
            complaints.AddRange(ValidatePrefabs());
            complaints.AddRange(ValidateLevelScenes());
            return complaints;
        }

        // --- Prefabs -----------------------------------------------------------------------

        /// <summary>
        /// Tout prefab sous <see cref="PrefabRootFolder"/> : la pompe doit accompagner toute
        /// conduite, et tout prefab qui porte une identité réseau doit être déclaré auprès de
        /// Fusion.
        /// </summary>
        private static IEnumerable<string> ValidatePrefabs()
        {
            List<string> complaints = new List<string>();

            foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] { PrefabRootFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);

                if (prefab == null)
                {
                    continue;
                }

                complaints.AddRange(ValidateNetworkPumps(prefab, path));
                complaints.AddRange(ValidateSpawnTemplateFields(prefab, path));

                if (prefab.GetComponentInChildren<NetworkObject>(true) != null)
                {
                    complaints.AddRange(ValidateFusionDeclaration(prefab, path));
                }
            }

            return complaints;
        }

        /// <summary>
        /// Un prefab que l'hôte doit faire naître, mais que Fusion ne connaît pas : l'étiquette
        /// <c>FusionPrefab</c> vaut pour l'asset entier, une seule plainte suffit donc par prefab,
        /// quel que soit le nombre d'identités réseau qu'il porte.
        /// </summary>
        private static IEnumerable<string> ValidateFusionDeclaration(GameObject prefab, string path)
        {
            string[] labels = AssetDatabase.GetLabels(prefab);

            if (Array.IndexOf(labels, FusionPrefabLabel) < 0)
            {
                yield return $"{path} : porte une identité réseau (NetworkObject) mais n'est pas déclaré "
                             + $"auprès du simulateur — l'étiquette « {FusionPrefabLabel} » manque sur son "
                             + "import, et l'hôte ne pourra pas le faire naître.";
            }
        }

        // --- Scènes de niveau ----------------------------------------------------------------

        /// <summary>
        /// Toute scène sous <see cref="LevelSceneFolder"/> : les mêmes deux contrôles que pour un
        /// prefab (pompe, champs de modèle), sans le contrôle de déclaration Fusion — un objet posé
        /// dans la scène n'est jamais fait naître par le simulateur, il y est déjà.
        /// </summary>
        private static IEnumerable<string> ValidateLevelScenes()
        {
            List<string> complaints = new List<string>();
            string previousScenePath = SceneManager.GetActiveScene().path;

            foreach (string guid in AssetDatabase.FindAssets("t:Scene", new[] { LevelSceneFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);

                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    complaints.AddRange(ValidateNetworkPumps(root, path));
                    complaints.AddRange(ValidateSpawnTemplateFields(root, path));
                }
            }

            if (!string.IsNullOrEmpty(previousScenePath))
            {
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
            }

            return complaints;
        }

        // --- Contrôles communs, prefab comme scène --------------------------------------------

        /// <summary>
        /// Toute conduite (<see cref="ISimulatedBrain"/>) doit être accompagnée de la pompe qui la
        /// joue, sur le même objet — <see cref="SimulationPump.Awake"/> recense ses conduites par
        /// <c>GetComponents</c> sur le <c>GameObject</c> qui la porte, jamais plus loin. La règle
        /// porte volontairement sur la conduite et non sur <see cref="NetworkObject"/> : un objet
        /// qui porte une identité réseau sans conduite — l'avatar du joueur, qui applique son
        /// déplacement dans son propre <c>FixedUpdateNetwork</c> — n'a rien à faire jouer par la
        /// pompe, et une plainte assise sur l'identité réseau seule serait indélébile pour lui,
        /// aucune fabrique ne posant de pompe sans conduite sur l'avatar.
        /// </summary>
        private static IEnumerable<string> ValidateNetworkPumps(GameObject root, string context)
        {
            HashSet<GameObject> reported = new HashSet<GameObject>();

            foreach (Component brain in root.GetComponentsInChildren(typeof(ISimulatedBrain), true))
            {
                GameObject go = brain.gameObject;

                if (!reported.Add(go))
                {
                    // Plusieurs conduites sur le même objet ne valent qu'une seule plainte — comme
                    // pour la déclaration Fusion, l'absence de pompe se corrige une fois par objet.
                    continue;
                }

                if (go.GetComponent<SimulationPump>() == null)
                {
                    yield return $"{context} : « {go.name} » porte une conduite ({brain.GetType().Name}) "
                                 + "sans SimulationPump — elle ne jouerait jamais au pas de simulation.";
                }
            }
        }

        /// <summary>
        /// Cherche, sur chaque composant réellement présent, les champs qui ressemblent à une source
        /// de naissance — voir <see cref="LooksLikeSpawnSource"/> — et les contrôle un par un.
        /// </summary>
        private static IEnumerable<string> ValidateSpawnTemplateFields(GameObject root, string context)
        {
            List<string> complaints = new List<string>();

            foreach (MonoBehaviour behaviour in root.GetComponentsInChildren<MonoBehaviour>(true))
            {
                if (behaviour == null)
                {
                    // Un script manquant est une autre panne que celle-ci ; ce vérificateur ne s'en occupe pas.
                    continue;
                }

                foreach (FieldInfo field in InstanceFields(behaviour.GetType()))
                {
                    if (!LooksLikeSpawnSource(field))
                    {
                        continue;
                    }

                    complaints.AddRange(ValidateField(behaviour, field, context));
                }
            }

            return complaints;
        }

        /// <summary>
        /// Un champ candidat : sérialisé par Unity (public, ou privé avec <c>[SerializeField]</c>),
        /// de type <c>GameObject</c> ou <see cref="NetworkObject"/> (ou d'une collection de l'un des
        /// deux), et dont le nom porte le suffixe qui, dans ce dépôt, dit toujours « ce que l'hôte
        /// fait naître ici ». <c>NetworkObject</c> rejoint <c>GameObject</c> ici pour
        /// <c>PlayerSpawner._playerPrefab</c> — la forme idiomatique d'une source de naissance sous
        /// Fusion, et la source de naissance des avatars distants. La porte reste bornée à ces deux
        /// types précis, pas à <c>Component</c> en général : un gabarit d'interface comme
        /// <c>_rowTemplate</c> (<see cref="Donjon.UI.ArmoryPanel"/>) porte lui aussi le suffixe, et
        /// serait pris à tort pour un modèle de naissance s'il suffisait d'être un
        /// <c>Component</c> quelconque.
        /// </summary>
        private static bool LooksLikeSpawnSource(FieldInfo field)
        {
            if (!field.IsPublic && field.GetCustomAttribute<SerializeField>() == null)
            {
                return false;
            }

            Type fieldType = field.FieldType;
            bool isSingleElement = IsSpawnElementType(fieldType);
            bool isElementCollection = !isSingleElement
                                        && (typeof(IEnumerable<GameObject>).IsAssignableFrom(fieldType)
                                            || typeof(IEnumerable<NetworkObject>).IsAssignableFrom(fieldType));

            if (!isSingleElement && !isElementCollection)
            {
                return false;
            }

            // Insensible à la casse : « _templates » (WaveSpawner) commence sa propre casse au
            // premier caractère du suffixe, là où « _chestTemplate » l'a en majuscule parce que
            // « Template » y ouvre un nouveau mot camelCase. Une seule et même convention, deux
            // graphies — un contrôle sensible à la casse aurait laissé passer WaveSpawner._templates.
            string name = field.Name;
            return name.EndsWith("Template", StringComparison.OrdinalIgnoreCase)
                   || name.EndsWith("Templates", StringComparison.OrdinalIgnoreCase)
                   || name.EndsWith("Prefab", StringComparison.OrdinalIgnoreCase)
                   || name.EndsWith("Prefabs", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Un type d'élément de modèle : exactement <c>GameObject</c>, ou <see cref="NetworkObject"/>
        /// (une sous-classe éventuelle y compris). Volontairement pas <c>Component</c> en général —
        /// voir <see cref="LooksLikeSpawnSource"/>.
        /// </summary>
        private static bool IsSpawnElementType(Type type)
        {
            return type == typeof(GameObject) || typeof(NetworkObject).IsAssignableFrom(type);
        }

        /// <summary>Les champs déclarés d'instance d'un type, en remontant sa hiérarchie jusqu'à <c>MonoBehaviour</c>.</summary>
        private static IEnumerable<FieldInfo> InstanceFields(Type type)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public
                                        | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

            for (Type current = type; current != null && current != typeof(MonoBehaviour); current = current.BaseType)
            {
                foreach (FieldInfo field in current.GetFields(flags))
                {
                    yield return field;
                }
            }
        }

        /// <summary>
        /// Lit la valeur réelle du champ via <see cref="SerializedObject"/> — la même voie que
        /// <c>EditorSerialization</c> emprunte pour écrire, ce qui rend cette lecture fidèle à ce
        /// que Unity a effectivement enregistré, et non à ce que l'objet en mémoire affiche.
        /// </summary>
        private static IEnumerable<string> ValidateField(MonoBehaviour behaviour, FieldInfo field, string context)
        {
            SerializedObject serializedObject = new SerializedObject(behaviour);
            SerializedProperty property = serializedObject.FindProperty(field.Name);

            if (property == null)
            {
                yield break;
            }

            string owner = $"{context} : « {behaviour.gameObject.name} » ({behaviour.GetType().Name})";

            if (property.isArray && property.propertyType != SerializedPropertyType.String)
            {
                for (int i = 0; i < property.arraySize; i++)
                {
                    Object value = property.GetArrayElementAtIndex(i).objectReferenceValue;

                    foreach (string complaint in CheckReference(owner, $"{field.Name}[{i}]", value))
                    {
                        yield return complaint;
                    }
                }

                yield break;
            }

            foreach (string complaint in CheckReference(owner, field.Name, property.objectReferenceValue))
            {
                yield return complaint;
            }
        }

        /// <summary>
        /// Les deux pannes attendues d'une référence de modèle : vide, ou objet de scène au lieu
        /// d'un prefab. Le second contrôle est volontairement plus large que celui de
        /// <c>NetSpawner.Spawn</c> : celui-ci ne refuse un objet de scène que si le modèle porte en
        /// plus une identité réseau (<c>runner != null &amp;&amp; hasNetworkIdentity &amp;&amp;
        /// value.scene.IsValid()</c>, <c>NetSpawner.cs:71-90</c>) — sans identité réseau, il le
        /// recopie localement, en silence (<c>NetSpawner.cs:76-82</c>). Ici, un objet de scène
        /// référencé comme modèle est déjà un défaut de montage, identité réseau ou non : c'est ce
        /// qui attrape le coffre et le trésor du dédale, et deux des cinq abordeurs de la haute mer,
        /// qui n'ont justement pas de <see cref="NetworkObject"/>.
        /// </summary>
        private static IEnumerable<string> CheckReference(string owner, string fieldLabel, Object value)
        {
            if (value == null)
            {
                yield return $"{owner} : {fieldLabel} est vide — aucun modèle à faire naître.";
                yield break;
            }

            // GameObject pour un champ de ce type, Component (typiquement NetworkObject) pour
            // l'autre — dans les deux cas, ce qu'on veut savoir est le GameObject porteur, et sa
            // scène si l'objet en a une.
            GameObject go = value as GameObject;

            if (go == null)
            {
                Component component = value as Component;
                go = component != null ? component.gameObject : null;
            }

            if (go != null && go.scene.IsValid())
            {
                yield return $"{owner} : {fieldLabel} pointe « {go.name} », un objet resté dans la scène, "
                             + "pas un prefab — l'hôte ne pourra pas le faire naître en partie.";
            }
        }
    }
}
