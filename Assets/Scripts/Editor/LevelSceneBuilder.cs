using Donjon.Gameplay.Combat;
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
                MaterialBuilder.Paint(pile, "DustPile", Palette.DustPile);
                EditorSerialization.SetFloat(EnsureComponent<DustPile>(pile), "_resistance", 20f);
            }
        }

        /// <summary>Distance à parcourir jusqu'à l'arrivée, en unités.</summary>
        private const float PirateRouteLength = 260f;

        /// <summary>Hauteur du pont au-dessus de la ligne d'eau.</summary>
        private const float PirateDeckHeight = 1.5f;

        /// <summary>
        /// Haute mer : mener le navire jusqu'à l'arrivée pendant que les chaloupes le canonnent.
        ///
        /// L'équipe embarque au lieu de marcher sur l'eau : la mer met à terre qui la touche, et
        /// c'est le bateau qu'on pilote depuis son gouvernail. Le contrôleur et les chaloupes
        /// visent donc le navire, et non plus l'avatar qui en tenait lieu.
        /// </summary>
        private static void BuildPirate(GameObject player)
        {
            GameObject root = EnsureRoot();
            PirateLevelController controller = EnsureComponent<PirateLevelController>(root);

            BuildSea();
            GameObject ship = BuildShip(player);

            GameObject finish = EnsurePrimitive("FinishZone", PrimitiveType.Cylinder, new Vector3(0f, 0.05f, PirateRouteLength));
            finish.transform.localScale = new Vector3(12f, 0.05f, 12f);

            // Un simple repère à la surface : avec son collider, il ferait trébucher l'équipe à l'arrivée.
            RemoveCollider(finish);
            MaterialBuilder.Paint(finish, "FinishZone", Palette.FinishZone);

            EditorSerialization.SetReference(controller, "_ship", ship.transform);
            EditorSerialization.SetReference(controller, "_finishZone", finish.transform);
            EditorSerialization.SetFloat(controller, "_finishRadius", 12f);
            EditorSerialization.SetFloat(controller, "_hullPoints", 200f);

            BuildSkiffs(controller, ship.transform);
        }

        /// <summary>
        /// La mer : un sol très étendu, et mortel. C'est lui qui fait du pont un abri et de la
        /// chute une sanction, là où un simple décor laissait traverser le niveau à pied.
        /// </summary>
        private static void BuildSea()
        {
            StretchGround(new Vector3(0f, 0f, PirateRouteLength * 0.5f), new Vector3(24f, 1f, 32f));

            GameObject ground = GameObject.Find(SceneBuilder.GroundObjectName);

            if (ground != null)
            {
                EnsureComponent<LethalWater>(ground);
                MaterialBuilder.Paint(ground, "Sea", Palette.Sea);
            }
        }

        /// <summary>
        /// Le navire, son pont et son gouvernail. Pont et barre sont ses enfants : le bateau
        /// avance en déplaçant son propre transform, et tout ce qui doit voyager avec lui doit
        /// donc lui être rattaché.
        /// </summary>
        private static GameObject BuildShip(GameObject player)
        {
            GameObject ship = EnsurePrimitive("Ship", PrimitiveType.Cube, new Vector3(0f, PirateDeckHeight - 1f, 0f));
            ship.transform.localScale = new Vector3(9f, 2f, 20f);
            ship.transform.rotation = Quaternion.identity;
            ShipController controller = EnsureComponent<ShipController>(ship);

            // Le pont compte comme un sol, sans quoi on ne saute pas dessus : la détection
            // d'appui n'interroge que cette couche, et un navire resté sur la couche par défaut
            // laisse le joueur se croire en l'air en permanence.
            SetGroundLayer(ship);
            MaterialBuilder.Paint(ship, "ShipHull", Palette.ShipHull);

            // L'équipe apparaît sur le pont, et de peu au-dessus : plus haut elle tomberait à côté
            // du navire, plus bas elle apparaîtrait dans la coque.
            if (player != null)
            {
                player.transform.SetPositionAndRotation(new Vector3(0f, PirateDeckHeight + 1.5f, -4f), Quaternion.identity);
            }

            GameObject deck = FindOrCreate("Deck");
            deck.transform.SetParent(ship.transform, false);
            deck.transform.localPosition = Vector3.zero;

            // Le volume du pont, réglé en coordonnées locales : le cube du navire n'ayant pas une
            // échelle uniforme, une taille écrite en unités du monde y serait déformée.
            BoxCollider deckVolume = EnsureComponent<BoxCollider>(deck);
            deckVolume.isTrigger = true;
            deckVolume.center = new Vector3(0f, 1f, 0f);
            deckVolume.size = new Vector3(1f, 1.5f, 1f);

            ShipDeck deckComponent = EnsureComponent<ShipDeck>(deck);
            EditorSerialization.SetReference(deckComponent, "_ship", controller);

            GameObject helm = EnsurePrimitive("Helm", PrimitiveType.Cylinder, Vector3.zero);
            helm.transform.SetParent(ship.transform, false);
            helm.transform.localPosition = new Vector3(0f, 0.9f, 0.35f);
            helm.transform.localScale = new Vector3(0.12f, 0.4f, 0.05f);
            MaterialBuilder.Paint(helm, "ShipHelm", Palette.ShipHelm);

            GameObject helmZone = FindOrCreate("HelmZone");
            helmZone.transform.SetParent(ship.transform, false);
            helmZone.transform.localPosition = new Vector3(0f, 0.75f, 0.25f);

            SphereCollider helmReach = EnsureComponent<SphereCollider>(helmZone);
            helmReach.isTrigger = true;
            helmReach.radius = 0.35f;

            ShipHelm helmComponent = EnsureComponent<ShipHelm>(helmZone);
            EditorSerialization.SetReference(helmComponent, "_ship", controller);
            EditorSerialization.SetReference(helmComponent, "_interactAction", PrefabBuilder.FindPlayerAction("Interact"));
            EditorSerialization.SetReference(helmComponent, "_moveAction", PrefabBuilder.FindPlayerAction("Move"));

            return ship;
        }

        /// <summary>Les chaloupes, échelonnées le long de la route plutôt que massées au départ.</summary>
        private static void BuildSkiffs(PirateLevelController controller, Transform target)
        {
            Vector3[] posts =
            {
                new Vector3(-22f, 1f, 55f),
                new Vector3(24f, 1f, 100f),
                new Vector3(-26f, 1f, 150f),
                new Vector3(20f, 1f, 200f),
                new Vector3(-18f, 1f, 240f)
            };

            for (int i = 0; i < posts.Length; i++)
            {
                GameObject go = EnsurePrimitive($"CannonSkiff{i + 1}", PrimitiveType.Cube, posts[i]);
                go.transform.localScale = new Vector3(2f, 1f, 3.5f);
                MaterialBuilder.Paint(go, "Skiff", Palette.Skiff);

                CannonSkiff skiff = EnsureComponent<CannonSkiff>(go);
                EditorSerialization.SetReference(skiff, "_level", controller);
                EditorSerialization.SetReference(skiff, "_target", target);
                EditorSerialization.SetFloat(skiff, "_damagePerShot", 8f);
                EditorSerialization.SetFloat(skiff, "_secondsBetweenShots", 3f);
                EditorSerialization.SetFloat(skiff, "_range", 30f);

                // Elle vise huit dixièmes de seconde avant de tirer, en se tournant vers le bateau.
                // C'est peu, mais c'est ce qui distingue un tir qu'on a vu venir d'une taxe.
                EditorSerialization.SetFloat(skiff, "_aimSeconds", 0.8f);
                EditorSerialization.SetFloat(skiff, "_turnSpeed", 120f);

                EnsureComponent<EnemyTelegraph>(go);
            }
        }

        /// <summary>Côté d'une salle d'échecs, murs compris.</summary>
        private const float ChessRoomSize = 16f;

        private const float ChessWallHeight = 5f;
        private const float ChessDoorWidth = 4f;

        private static readonly ChessAbility[] s_noAbility = new ChessAbility[0];

        /// <summary>
        /// Les six gardes. Chacune se définit par ses chiffres et par le tour qu'elle sait jouer,
        /// aucune n'ayant de code à elle.
        ///
        /// Le pion est délibérément dérisoire au corps à corps : sa menace n'est pas son coup mais
        /// son nombre, et lui donner des dégâts convenables en plus du dédoublement en ferait la
        /// salle la plus dure du niveau — la première.
        /// </summary>
        private static readonly (string Name, float Health, float Damage, float Delay, float Range, float Speed, ChessAbility[] Abilities)[] s_chessRooms =
        {
            ("Pion", 35f, 5f, 2.2f, 3f, 2.2f, new[] { ChessAbility.Clonage }),
            ("Fou", 80f, 16f, 1.9f, 3.2f, 3.2f, new[] { ChessAbility.Teleportation }),

            // La tour est lente : ses chiffres la rendent redoutable de près, sa lenteur laisse
            // le temps de choisir si l'on veut y aller.
            ("Tour", 240f, 32f, 1.5f, 3.6f, 1.8f, s_noAbility),

            ("Cavalier", 120f, 18f, 1.8f, 3.2f, 4.5f, new[] { ChessAbility.Charge }),

            // La dame a les chiffres du fou : ce qui la rend redoutable n'est pas sa force, c'est
            // qu'on ne sait pas lequel des tours déjà vus elle va jouer.
            ("Dame", 80f, 16f, 1.9f, 3.2f, 3.2f, s_noAbility),

            ("Roi", 340f, 26f, 1.6f, 3.8f, 3f, new[] { ChessAbility.Teleportation, ChessAbility.Charge })
        };

        /// <summary>Les tours que la dame peut emprunter : tout ce qui a été rencontré avant elle.</summary>
        private static readonly ChessAbility[] s_queenBorrows =
        {
            ChessAbility.Clonage,
            ChessAbility.Teleportation,
            ChessAbility.Charge
        };

        private const int QueenRoomIndex = 4;
        private const int KingRoomIndex = 5;

        /// <summary>
        /// Salles d'échecs : six salles murées à la file, chacune gardée par une pièce plus dure
        /// que la précédente, et reliée à la suivante par une porte que la garde tient fermée.
        ///
        /// Les salles sont bâties d'un bout à l'autre plutôt que déplacées d'un modèle unique :
        /// c'est la seule façon pour que le mur du fond de l'une serve de mur d'entrée à l'autre,
        /// sans laisser entre les deux un interstice où l'équipe se coincerait.
        /// </summary>
        private static void BuildChess()
        {
            GameObject root = EnsureRoot();
            ChessLevelController controller = EnsureComponent<ChessLevelController>(root);

            StretchGround(new Vector3(0f, 0f, (s_chessRooms.Length - 1) * ChessRoomSize * 0.5f), new Vector3(3f, 1f, 10f));

            ChessRoom[] rooms = new ChessRoom[s_chessRooms.Length];

            for (int i = 0; i < rooms.Length; i++)
            {
                rooms[i] = BuildChessRoom(i);
            }

            EditorSerialization.SetArray(controller, "_rooms", rooms);
        }

        private static ChessRoom BuildChessRoom(int index)
        {
            (string name, float health, float damage, float delay, float range, float speed, ChessAbility[] abilities) = s_chessRooms[index];

            float centerZ = index * ChessRoomSize;
            float half = ChessRoomSize * 0.5f;
            float wallY = ChessWallHeight * 0.5f;
            bool isLast = index == s_chessRooms.Length - 1;

            GameObject room = FindOrCreate($"Room{index + 1}");
            room.transform.position = new Vector3(0f, 0f, centerZ);

            BuildWall(room.transform, "WallLeft", new Vector3(-half, wallY, centerZ), new Vector3(1f, ChessWallHeight, ChessRoomSize), Palette.ChessWall);
            BuildWall(room.transform, "WallRight", new Vector3(half, wallY, centerZ), new Vector3(1f, ChessWallHeight, ChessRoomSize), Palette.ChessWall);

            // Seule la première salle porte son mur d'entrée : pour les suivantes, ce rôle est
            // déjà tenu par le mur percé de la salle précédente.
            if (index == 0)
            {
                BuildWall(room.transform, "WallBack", new Vector3(0f, wallY, centerZ - half), new Vector3(ChessRoomSize, ChessWallHeight, 1f), Palette.ChessWall);
            }

            float frontZ = centerZ + half;
            GameObject door = null;

            if (isLast)
            {
                BuildWall(room.transform, "WallFront", new Vector3(0f, wallY, frontZ), new Vector3(ChessRoomSize, ChessWallHeight, 1f), Palette.ChessWall);
            }
            else
            {
                // Le mur du fond en trois morceaux : deux jambages fixes et un battant au milieu,
                // qui est le seul que le contrôleur retire.
                float sideWidth = (ChessRoomSize - ChessDoorWidth) * 0.5f;
                float sideOffset = (ChessDoorWidth + sideWidth) * 0.5f;

                BuildWall(room.transform, "WallFrontLeft", new Vector3(-sideOffset, wallY, frontZ), new Vector3(sideWidth, ChessWallHeight, 1f), Palette.ChessWall);
                BuildWall(room.transform, "WallFrontRight", new Vector3(sideOffset, wallY, frontZ), new Vector3(sideWidth, ChessWallHeight, 1f), Palette.ChessWall);

                door = BuildWall(room.transform, "Door", new Vector3(0f, wallY, frontZ), new Vector3(ChessDoorWidth, ChessWallHeight, 1f), Palette.ChessDoor);
            }

            ChessPiece piece = BuildPiece(name, new Vector3(0f, 1f, centerZ + 3f), health, damage, delay, range, speed, abilities);
            MaterialBuilder.Paint(piece.gameObject, $"ChessPiece{index + 1}", Palette.ChessPieces[index % Palette.ChessPieces.Length]);
            piece.transform.SetParent(room.transform, true);

            // Le roi porte une barre de boss à l'écran, les autres la leur au-dessus de la tête :
            // c'est la seule chose qui le distingue à l'affichage, et elle suffit à l'annoncer.
            if (index == KingRoomIndex)
            {
                UiBuilder.BuildChessBossBar(piece);
            }
            else
            {
                UiBuilder.BuildPieceHealthBar(piece);
            }

            ChessRoom component = EnsureComponent<ChessRoom>(room);
            EditorSerialization.SetReference(component, "_piece", piece);

            if (index == QueenRoomIndex)
            {
                EditorSerialization.SetEnumArray(component, "_borrowableAbilities", ToInts(s_queenBorrows));
                EditorSerialization.SetFloat(component, "_borrowChance", 0.75f);
            }
            else
            {
                EditorSerialization.SetEnumArray(component, "_borrowableAbilities");
                EditorSerialization.SetFloat(component, "_borrowChance", 0f);
            }

            if (door != null)
            {
                EditorSerialization.SetReference(component, "_door", door);
            }

            return component;
        }

        /// <summary>
        /// Pose un pan de mur, ou reprend celui qui occupe déjà ce rôle dans cette salle.
        ///
        /// Cherché parmi les enfants de la salle et non par son nom dans la scène : six salles
        /// portent chacune un « WallLeft », et une recherche globale les ferait toutes se
        /// rabattre sur le même mur — ou en créerait six de plus à chaque relance du montage.
        /// </summary>
        private static GameObject BuildWall(Transform parent, string name, Vector3 position, Vector3 scale, Color color)
        {
            Transform existing = parent.Find(name);
            GameObject wall;

            if (existing != null)
            {
                wall = existing.gameObject;
            }
            else
            {
                wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
                wall.name = name;
                wall.transform.SetParent(parent, true);
            }

            wall.transform.position = position;
            wall.transform.localScale = scale;
            MaterialBuilder.Paint(wall, name == "Door" ? "ChessDoor" : "ChessWall", color);

            // Une porte laissée ouverte par un montage antérieur doit se refermer : c'est le
            // contrôleur qui l'ouvre, en jeu, et la scène part toujours close.
            wall.SetActive(true);
            return wall;
        }

        /// <summary>
        /// Étire le sol de la scène. Celui que le montage commun pose fait quarante unités de
        /// côté, ce qui suffit à un hub mais laisse les niveaux étendus se terminer dans le vide.
        /// </summary>
        private static void StretchGround(Vector3 position, Vector3 scale)
        {
            GameObject ground = GameObject.Find(SceneBuilder.GroundObjectName);

            if (ground == null)
            {
                Debug.LogWarning($"LevelSceneBuilder : aucun sol nommé {SceneBuilder.GroundObjectName}, la scène gardera ses dimensions par défaut.");
                return;
            }

            ground.transform.position = position;
            ground.transform.localScale = scale;
        }

        /// <summary>
        /// Range un objet sur la couche que la détection d'appui interroge. Tout ce sur quoi
        /// l'équipe doit pouvoir sauter doit y figurer, le sol des scènes n'étant qu'un cas
        /// particulier.
        /// </summary>
        private static void SetGroundLayer(GameObject go)
        {
            int layer = LayerMask.NameToLayer(SceneBuilder.GroundLayerName);

            if (layer < 0)
            {
                Debug.LogError($"LevelSceneBuilder : la couche {SceneBuilder.GroundLayerName} n'existe pas, le saut ne fonctionnera pas sur {go.name}.");
                return;
            }

            go.layer = layer;
        }

        private static GameObject FindOrCreate(string name)
        {
            GameObject existing = GameObject.Find(name);
            return existing != null ? existing : new GameObject(name);
        }

        /// <summary>Chasse à l'alien : une seule cible, qui s'endurcit contre l'arme qui la frappe.</summary>
        private static void BuildAlien()
        {
            GameObject root = EnsureRoot();
            AlienLevelController controller = EnsureComponent<AlienLevelController>(root);

            GameObject go = EnsurePrimitive("Alien", PrimitiveType.Capsule, new Vector3(0f, 1.5f, 8f));
            go.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
            MaterialBuilder.Paint(go, "Alien", Palette.Alien);

            EnsureComponent<EnemyTelegraph>(go);

            AdaptiveAlien alien = EnsureComponent<AdaptiveAlien>(go);
            EditorSerialization.SetFloat(alien, "_maxHealth", 400f);

            // Un point de résistance par coup, plafonné au tiers : assez lent pour qu'on voie
            // l'adaptation monter, assez plafonné pour qu'aucune arme ne devienne inutile.
            EditorSerialization.SetFloat(alien, "_adaptationPerHit", 0.01f);
            EditorSerialization.SetFloat(alien, "_maxResistance", 0.33f);

            AlienBossPattern pattern = EnsureComponent<AlienBossPattern>(go);
            EditorSerialization.SetFloat(pattern, "_moveSpeed", 3.5f);

            // Chaque coup s'annonce avant de partir : ces délais sont ce qui le rend évitable.
            // Les raccourcir ne rend pas l'alien plus dur, seulement plus injuste.
            EditorSerialization.SetFloat(pattern, "_meleeTelegraphSeconds", 0.7f);
            EditorSerialization.SetFloat(pattern, "_meleeDamage", 18f);
            EditorSerialization.SetFloat(pattern, "_meleeRange", 4f);
            EditorSerialization.SetFloat(pattern, "_secondsBetweenMelee", 3f);

            EditorSerialization.SetFloat(pattern, "_leapTelegraphSeconds", 1.1f);
            EditorSerialization.SetFloat(pattern, "_leapSeconds", 0.9f);
            EditorSerialization.SetFloat(pattern, "_leapHeight", 5f);
            EditorSerialization.SetFloat(pattern, "_leapDamage", 26f);
            EditorSerialization.SetFloat(pattern, "_leapImpactRadius", 4.5f);
            EditorSerialization.SetFloat(pattern, "_secondsBetweenLeaps", 9f);

            EditorSerialization.SetFloat(pattern, "_rushTelegraphSeconds", 0.6f);
            EditorSerialization.SetFloat(pattern, "_backdashSpeed", 14f);
            EditorSerialization.SetFloat(pattern, "_backdashSeconds", 0.45f);
            EditorSerialization.SetFloat(pattern, "_suspenseSeconds", 0.7f);
            EditorSerialization.SetFloat(pattern, "_rushSpeed", 26f);
            EditorSerialization.SetFloat(pattern, "_rushSeconds", 1.1f);
            EditorSerialization.SetFloat(pattern, "_rushDamage", 34f);
            EditorSerialization.SetFloat(pattern, "_secondsBetweenRushes", 11f);

            EditorSerialization.SetFloat(pattern, "_recoverySeconds", 1.2f);

            // La salle doit laisser de quoi reculer devant une ruée de vingt-six unités par
            // seconde : dans l'arène par défaut, on la prend contre un bord.
            StretchGround(Vector3.zero, new Vector3(6f, 1f, 6f));

            EditorSerialization.SetReference(controller, "_alien", alien);
            UiBuilder.BuildAlienHud(alien, pattern);
        }

        private static ChessPiece BuildPiece(
            string name,
            Vector3 position,
            float health,
            float damage,
            float delay,
            float range,
            float speed,
            ChessAbility[] abilities)
        {
            GameObject go = EnsurePrimitive(name, PrimitiveType.Capsule, position);

            // La couleur qu'elle prend en armant son coup est la même que celle de l'alien : une
            // annonce ne vaut que si elle se lit pareil d'un niveau à l'autre.
            EnsureComponent<EnemyTelegraph>(go);

            ChessPiece piece = EnsureComponent<ChessPiece>(go);
            EditorSerialization.SetString(piece, "_displayName", name);
            EditorSerialization.SetFloat(piece, "_maxHealth", health);
            EditorSerialization.SetFloat(piece, "_damagePerHit", damage);
            EditorSerialization.SetFloat(piece, "_secondsBetweenHits", delay);
            EditorSerialization.SetFloat(piece, "_range", range);
            EditorSerialization.SetEnumArray(piece, "_abilities", ToInts(abilities));

            // La vitesse distingue les pièces autant que leurs chiffres : le cavalier fond sur
            // l'équipe quand la tour se contente d'arriver.
            EditorSerialization.SetFloat(piece, "_moveSpeed", speed);

            // Le secteur tient dans la salle : le déplacement se fait au transform, qui ne teste
            // aucune collision, et c'est l'ancrage qui retient la pièce chez elle.
            EditorSerialization.SetFloat(piece, "_roamRadius", 6f);

            // Une chance sur deux d'employer son tour plutôt que de frapper : c'est ce qui rend le
            // pion imprévisible, et c'est exactement le chiffre qui définit son dédoublement.
            EditorSerialization.SetFloat(piece, "_abilityChance", 0.5f);
            EditorSerialization.SetFloat(piece, "_secondsBetweenAbilities", 6f);

            // Deux dédoublements, transmis en décroissant : un pion en fait deux, qui en font
            // chacun un. Au-delà, la première salle deviendrait la plus dure du niveau.
            EditorSerialization.SetInt(piece, "_cloneBudget", 2);

            // Chaque coup s'annonce avant de partir, et laisse une ouverture après lui : ces trois
            // délais sont ce qui rend une salle jouable autrement qu'en reculant. Les raccourcir ne
            // rend pas les pièces plus dures, seulement plus injustes.
            EditorSerialization.SetFloat(piece, "_telegraphSeconds", 0.5f);
            EditorSerialization.SetFloat(piece, "_abilityTelegraphSeconds", 0.7f);
            EditorSerialization.SetFloat(piece, "_recoverySeconds", 0.7f);

            EditorSerialization.SetFloat(piece, "_teleportDistance", 2.5f);
            EditorSerialization.SetFloat(piece, "_chargeRange", 14f);
            EditorSerialization.SetFloat(piece, "_chargeSpeed", 20f);
            EditorSerialization.SetFloat(piece, "_chargeSeconds", 0.8f);
            EditorSerialization.SetFloat(piece, "_chargeDamage", 16f);
            EditorSerialization.SetFloat(piece, "_chargeKnockback", 12f);

            // La pièce reste visible dans l'éditeur : c'est la salle qui l'endort au démarrage du
            // niveau, et le contrôleur qui n'en réveille qu'une à la fois.
            go.SetActive(true);
            return piece;
        }

        /// <summary>Convertit des capacités en index, seule forme qu'un champ sérialisé accepte.</summary>
        private static int[] ToInts(ChessAbility[] abilities)
        {
            int[] values = new int[abilities.Length];

            for (int i = 0; i < abilities.Length; i++)
            {
                values[i] = (int)abilities[i];
            }

            return values;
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
