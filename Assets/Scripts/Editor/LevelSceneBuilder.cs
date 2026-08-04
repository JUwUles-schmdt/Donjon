using Donjon.Gameplay.Levels.Alien;
using Donjon.Gameplay.Levels.Chess;
using Donjon.Gameplay.Levels.Cleaning;
using Donjon.Gameplay.Levels.Pirate;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Donjon.Editor
{
    /// <summary>
    /// Pose le contenu jouable de chaque scène de niveau : le contrôleur du thème, ses ennemis et
    /// ses repères. Le montage se limite à des primitives : c'est le comportement qui est monté ici,
    /// pas l'habillage, qui viendra remplacer ces formes sans toucher au câblage.
    /// </summary>
    public static class LevelSceneBuilder
    {
        private const string LevelRootName = "LevelRoot";

        /// <summary>
        /// Monte le contenu de la scène demandée. Une scène inconnue est laissée vide et signalée :
        /// ajouter un niveau au catalogue sans lui monter de contenu doit se voir.
        /// </summary>
        public static void BuildContent(string sceneName, GameObject player)
        {
            switch (sceneName)
            {
                case CatalogBuilder.CleaningScene:
                    BuildCleaning();
                    break;
                case CatalogBuilder.PirateScene:
                    BuildPirate(player);
                    break;
                case CatalogBuilder.ChessScene:
                    BuildChess();
                    break;
                case CatalogBuilder.AlienScene:
                    BuildAlien();
                    break;
                default:
                    Debug.LogWarning($"LevelSceneBuilder : aucun contenu connu pour la scène {sceneName}, elle restera vide.");
                    break;
            }
        }

        /// <summary>
        /// Ménage au château : cinq tas à faire tomber avant la fin du minuteur. Le contrôleur
        /// recense les tas lui-même au démarrage, il n'y a donc rien à lui affecter.
        /// </summary>
        private static void BuildCleaning()
        {
            GameObject root = EnsureRoot();
            CleaningLevelController controller = EnsureComponent<CleaningLevelController>(root);
            EditorSerialization.SetFloat(controller, "_timeLimitSeconds", 120f);

            Vector3[] spots =
            {
                new Vector3(-8f, 0.5f, 4f),
                new Vector3(-3f, 0.5f, 10f),
                new Vector3(4f, 0.5f, 7f),
                new Vector3(9f, 0.5f, -1f),
                new Vector3(-6f, 0.5f, -4f)
            };

            for (int i = 0; i < spots.Length; i++)
            {
                GameObject pile = EnsurePrimitive($"DustPile{i + 1}", PrimitiveType.Cube, spots[i]);
                pile.transform.localScale = new Vector3(1.4f, 1f, 1.4f);
                EditorSerialization.SetFloat(EnsureComponent<DustPile>(pile), "_resistance", 20f);
            }
        }

        /// <summary>
        /// Haute mer : rallier la zone d'arrivée pendant que les chaloupes canonnent.
        /// Faute d'un bateau qui se pilote, l'avatar tient lieu de navire : c'est sa position que
        /// le contrôleur compare à l'arrivée et que les chaloupes prennent pour cible.
        /// </summary>
        private static void BuildPirate(GameObject player)
        {
            GameObject root = EnsureRoot();
            PirateLevelController controller = EnsureComponent<PirateLevelController>(root);

            GameObject finish = EnsurePrimitive("FinishZone", PrimitiveType.Cylinder, new Vector3(0f, 0.05f, 14f));
            finish.transform.localScale = new Vector3(5f, 0.05f, 5f);

            // Un simple repère au sol : avec son collider, il ferait trébucher l'équipe à l'arrivée.
            RemoveCollider(finish);

            EditorSerialization.SetReference(controller, "_ship", player == null ? null : player.transform);
            EditorSerialization.SetReference(controller, "_finishZone", finish.transform);
            EditorSerialization.SetFloat(controller, "_finishRadius", 5f);
            EditorSerialization.SetFloat(controller, "_hullPoints", 120f);

            Vector3[] posts =
            {
                new Vector3(-12f, 1f, 5f),
                new Vector3(12f, 1f, 9f)
            };

            for (int i = 0; i < posts.Length; i++)
            {
                GameObject go = EnsurePrimitive($"CannonSkiff{i + 1}", PrimitiveType.Cube, posts[i]);
                go.transform.localScale = new Vector3(2f, 1f, 3.5f);

                CannonSkiff skiff = EnsureComponent<CannonSkiff>(go);
                EditorSerialization.SetReference(skiff, "_level", controller);
                EditorSerialization.SetReference(skiff, "_target", player == null ? null : player.transform);
                EditorSerialization.SetFloat(skiff, "_damagePerShot", 8f);
                EditorSerialization.SetFloat(skiff, "_secondsBetweenShots", 3f);
                EditorSerialization.SetFloat(skiff, "_range", 25f);
            }
        }

        /// <summary>
        /// Salles d'échecs : trois pièces de plus en plus dures, alignées dans l'ordre où le
        /// contrôleur les révèle. Il les désactive toutes au démarrage et n'ouvre qu'une salle à la fois.
        /// </summary>
        private static void BuildChess()
        {
            GameObject root = EnsureRoot();
            ChessLevelController controller = EnsureComponent<ChessLevelController>(root);

            ChessPiece[] rooms =
            {
                BuildPiece("Pion", new Vector3(0f, 1f, 2f), 60f, 12f, 2f, 3f),
                BuildPiece("Fou", new Vector3(0f, 1f, 9f), 90f, 15f, 1.8f, 3.5f),
                BuildPiece("Cavalier", new Vector3(0f, 1f, 16f), 130f, 20f, 1.6f, 4f)
            };

            EditorSerialization.SetArray(controller, "_rooms", rooms);
        }

        /// <summary>Chasse à l'alien : une seule cible, qui s'endurcit contre l'arme qui la frappe.</summary>
        private static void BuildAlien()
        {
            GameObject root = EnsureRoot();
            AlienLevelController controller = EnsureComponent<AlienLevelController>(root);

            GameObject go = EnsurePrimitive("Alien", PrimitiveType.Capsule, new Vector3(0f, 1.5f, 8f));
            go.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);

            AdaptiveAlien alien = EnsureComponent<AdaptiveAlien>(go);
            EditorSerialization.SetFloat(alien, "_maxHealth", 400f);
            EditorSerialization.SetFloat(alien, "_adaptationPerHit", 0.08f);
            EditorSerialization.SetFloat(alien, "_maxResistance", 0.8f);
            EditorSerialization.SetFloat(alien, "_damagePerHit", 18f);
            EditorSerialization.SetFloat(alien, "_secondsBetweenHits", 2.5f);
            EditorSerialization.SetFloat(alien, "_range", 4f);

            EditorSerialization.SetReference(controller, "_alien", alien);
        }

        private static ChessPiece BuildPiece(string name, Vector3 position, float health, float damage, float delay, float range)
        {
            GameObject go = EnsurePrimitive(name, PrimitiveType.Capsule, position);

            ChessPiece piece = EnsureComponent<ChessPiece>(go);
            EditorSerialization.SetFloat(piece, "_maxHealth", health);
            EditorSerialization.SetFloat(piece, "_damagePerHit", damage);
            EditorSerialization.SetFloat(piece, "_secondsBetweenHits", delay);
            EditorSerialization.SetFloat(piece, "_range", range);

            // La pièce reste visible dans l'éditeur : c'est le contrôleur qui masque les trois
            // salles au démarrage du niveau et n'en rouvre qu'une à la fois.
            go.SetActive(true);
            return piece;
        }

        private static GameObject EnsureRoot()
        {
            GameObject root = GameObject.Find(LevelRootName);
            return root != null ? root : new GameObject(LevelRootName);
        }

        /// <summary>
        /// Rend l'objet du nom demandé, en le créant à partir d'une primitive s'il manque.
        /// Un objet déjà présent est repositionné plutôt que dupliqué, pour que relancer le montage
        /// ne remplisse pas la scène de copies.
        /// </summary>
        private static GameObject EnsurePrimitive(string name, PrimitiveType type, Vector3 position)
        {
            GameObject go = GameObject.Find(name);

            if (go == null)
            {
                go = GameObject.CreatePrimitive(type);
                go.name = name;
            }

            go.transform.position = position;
            return go;
        }

        private static void RemoveCollider(GameObject go)
        {
            Collider collider = go.GetComponent<Collider>();

            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }
        }

        private static T EnsureComponent<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }
    }
}
