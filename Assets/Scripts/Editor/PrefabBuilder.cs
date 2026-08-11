using System.Collections.Generic;
using Donjon.Core.Economy;
using Donjon.Gameplay.Player;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace Donjon.Editor
{
    /// <summary>
    /// Monte le prefab de l'avatar : corps, caméra, points de contrôle et composants de jeu, avec
    /// leurs références déjà affectées. Toute scène jouable instancie ce prefab, si bien qu'un
    /// réglage de l'avatar se fait à un seul endroit et se propage aux six scènes.
    /// </summary>
    public static class PrefabBuilder
    {
        public const string PrefabsFolder = "Assets/Prefabs";
        public const string PlayerPrefabPath = PrefabsFolder + "/Player.prefab";

        /// <summary>Hauteur au-dessus du sol à laquelle poser l'avatar pour qu'il n'y soit pas encastré.</summary>
        public const float SpawnHeight = 1.1f;

        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const string PlayerActionMap = "Player";
        private const string UiActionMap = "UI";

        /// <summary>Hauteur des yeux, mesurée depuis le centre de la capsule.</summary>
        private const float EyeHeight = 0.6f;

        /// <summary>Demi-hauteur de la capsule primitive, donc distance du centre aux pieds.</summary>
        private const float FeetOffset = 1f;

        public static GameObject BuildPlayerPrefab()
        {
            EditorFolders.Ensure(PrefabsFolder);

            // Le prefab se monte dans une scène jetable : sans elle, les objets de travail
            // atterriraient dans la scène ouverte par l'utilisateur.
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Les armes se chargent après cette scène neuve, jamais avant : voir
            // CatalogBuilder.Load. Chargées trop tôt, l'avatar naîtrait sans aucune arme.
            WeaponCatalog weapons = CatalogBuilder.Load<WeaponCatalog>(CatalogBuilder.WeaponCatalogPath);

            GameObject root = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            root.name = "Player";

            // L'avatar se voit surtout depuis les autres machines, la vue étant à la première
            // personne : sa couleur sert à le distinguer des ennemis, pas à se reconnaître soi.
            MaterialBuilder.Paint(root, "Player", Palette.Player);

            Rigidbody body = root.AddComponent<Rigidbody>();
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.Continuous;

            // La caméra voyage avec l'avatar : c'est elle qui sert de caméra de scène dans le hub
            // et dans les niveaux, et elle ne s'active que sur le joueur local.
            Transform cameraPivot = CreateChild(root.transform, "CameraPivot", new Vector3(0f, EyeHeight, 0f));
            Camera camera = cameraPivot.gameObject.AddComponent<Camera>();
            camera.nearClipPlane = 0.05f;
            cameraPivot.gameObject.AddComponent<AudioListener>();
            cameraPivot.gameObject.tag = "MainCamera";

            Transform groundCheck = CreateChild(root.transform, "GroundCheck", new Vector3(0f, -FeetOffset, 0f));

            // Devant le torse : la sphère de frappe part de là et non du centre du corps, sinon
            // une cible collée dans le dos serait touchée aussi bien qu'une cible visée.
            Transform attackOrigin = CreateChild(root.transform, "AttackOrigin", new Vector3(0f, 0.4f, 0.7f));

            // L'arme pend au corps et non à la caméra : accrochée au pivot, elle s'éteindrait avec
            // lui sur les avatars distants, et personne ne verrait jamais ce que porte son
            // coéquipier. Elle suit l'inclinaison du regard par le calcul, dans WeaponAnimator.
            Transform weaponAnchor = CreateChild(root.transform, "WeaponAnchor", new Vector3(0.3f, 0.35f, 0.5f));

            // Au-dessus de la tête : la capsule mesure deux unités, son sommet est donc à une du
            // centre, et l'étiquette se pose un peu plus haut encore pour ne pas s'y encastrer.
            UiBuilder.BuildPlayerNameplate(root.transform, 1.35f);

            // L'avatar devient un objet du réseau : sans cela, l'hôte n'a rien à créer pour ses
            // coéquipiers. NetworkTransform réplique sa position et son cap — le reste de ce qu'il
            // fait est encore simulé chez chacun, et devra suivre.
            root.AddComponent<Fusion.NetworkObject>();
            root.AddComponent<Fusion.NetworkTransform>();

            // Ce qui distingue l'exemplaire posé dans une scène de ceux que l'hôte crée : il
            // s'efface de lui-même quand une partie en ligne commence.
            root.AddComponent<SceneAvatar>();

            root.AddComponent<PlayerHealth>();

            // Le venin vit sur celui qui le porte et non sur ce qui l'a posé : le rat toxique qui
            // mord tombe souvent dans la seconde qui suit, et son venin doit continuer de courir
            // après lui. Posé ici, il vaut aussi pour tout ce qui empoisonnera plus tard, sans
            // qu'aucun de ces niveaux ait à toucher à l'avatar.
            root.AddComponent<PlayerPoison>();

            PlayerMovement movement = root.AddComponent<PlayerMovement>();
            PlayerWeapon weapon = root.AddComponent<PlayerWeapon>();
            PlayerSpell spell = root.AddComponent<PlayerSpell>();
            root.AddComponent<ReviveInteraction>();

            // Les trouvailles du dédale agissent sur les trois composants ci-dessus : elles vivent
            // donc sur l'avatar, et non dans le niveau qui les distribue.
            PlayerPowerUps powers = root.AddComponent<PlayerPowerUps>();
            EditorSerialization.SetReference(powers, "_powerAction", FindPlayerAction("Power"));
            EditorSerialization.SetReference(powers, "_blastVfx", VfxBuilder.BuildShockwave(root.transform, -0.9f, 7f));

            WeaponAnimator animator = weaponAnchor.gameObject.AddComponent<WeaponAnimator>();
            EditorSerialization.SetReference(animator, "_aimPivot", cameraPivot);
            EditorSerialization.SetReference(animator, "_sweep", VfxBuilder.BuildSweep(weaponAnchor));
            EditorSerialization.SetReference(animator, "_thrust", VfxBuilder.BuildThrust(weaponAnchor));
            WeaponModelBuilder.BuildAll(weaponAnchor);

            EditorSerialization.SetReference(movement, "_moveAction", FindPlayerAction("Move"));
            EditorSerialization.SetReference(movement, "_lookAction", FindPlayerAction("Look"));
            EditorSerialization.SetReference(movement, "_jumpAction", FindPlayerAction("Jump"));
            EditorSerialization.SetReference(movement, "_cameraPivot", cameraPivot);
            EditorSerialization.SetReference(movement, "_groundCheck", groundCheck);
            EditorSerialization.SetLayerMask(movement, "_groundLayer", GroundMask());

            EditorSerialization.SetReference(weapon, "_attackAction", FindPlayerAction("Attack"));
            EditorSerialization.SetReference(weapon, "_attackOrigin", attackOrigin);
            EditorSerialization.SetArray(weapon, "_weaponDefinitions", ToObjects(weapons));

            EditorSerialization.SetReference(spell, "_spellAction", FindPlayerAction("Spell"));

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);

            if (prefab == null)
            {
                Debug.LogError($"PrefabBuilder : échec de l'écriture de {PlayerPrefabPath}.");
            }

            return prefab;
        }

        /// <summary>
        /// Rend la référence d'une action du plan « Player ». Les <see cref="InputActionReference"/>
        /// sont des sous-assets du fichier d'actions : c'est la seule façon de les affecter par code
        /// comme on les glisserait dans l'inspecteur.
        /// </summary>
        public static InputActionReference FindPlayerAction(string actionName)
        {
            return FindAction(PlayerActionMap, actionName);
        }

        /// <summary>
        /// Rend la référence d'une action du plan « UI », celui des touches qui pilotent une
        /// interface plutôt qu'un avatar. C'est de là que vient la touche d'échappement.
        /// </summary>
        public static InputActionReference FindUiAction(string actionName)
        {
            return FindAction(UiActionMap, actionName);
        }

        private static InputActionReference FindAction(string mapName, string actionName)
        {
            foreach (Object asset in AssetDatabase.LoadAllAssetsAtPath(InputActionsPath))
            {
                if (asset is InputActionReference reference
                    && reference.action != null
                    && reference.action.name == actionName
                    && reference.action.actionMap != null
                    && reference.action.actionMap.name == mapName)
                {
                    return reference;
                }
            }

            Debug.LogError($"PrefabBuilder : action {mapName}/{actionName} introuvable dans {InputActionsPath}.");
            return null;
        }

        /// <summary>Le masque de la couche du sol, celle que le saut interroge pour se savoir posé.</summary>
        public static LayerMask GroundMask()
        {
            int layer = LayerMask.NameToLayer(SceneBuilder.GroundLayerName);

            if (layer < 0)
            {
                Debug.LogError($"PrefabBuilder : la couche {SceneBuilder.GroundLayerName} n'existe pas, le saut ne fonctionnera pas.");
                return 0;
            }

            return 1 << layer;
        }

        private static Transform CreateChild(Transform parent, string name, Vector3 localPosition)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            child.transform.localPosition = localPosition;
            return child.transform;
        }

        private static IReadOnlyList<Object> ToObjects(WeaponCatalog catalog)
        {
            List<Object> objects = new List<Object>();

            if (catalog == null)
            {
                return objects;
            }

            foreach (WeaponDefinition weapon in catalog.Weapons)
            {
                objects.Add(weapon);
            }

            return objects;
        }
    }
}
