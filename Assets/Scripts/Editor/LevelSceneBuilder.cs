using System.Collections.Generic;
using Donjon.Core.Economy;
using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Levels.Alien;
using Donjon.Gameplay.Levels.Chess;
using Donjon.Gameplay.Levels.Cleaning;
using Donjon.Gameplay.Levels.Hunt;
using Donjon.Gameplay.Levels.Convoy;
using Donjon.Gameplay.Levels.Colosseum;
using Donjon.Gameplay.Levels.Pirate;
using Donjon.Gameplay.Levels.Vault;
using Donjon.Gameplay.Player;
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
                case CatalogBuilder.RatHuntScene:
                    BuildRatHunt();
                    break;
                case CatalogBuilder.ConvoyScene:
                    BuildConvoy(player);
                    break;
                case CatalogBuilder.ColosseumScene:
                    BuildColosseum();
                    break;
                case CatalogBuilder.VaultScene:
                    BuildVault(player);
                    break;
                default:
                    Debug.LogWarning($"LevelSceneBuilder : aucun contenu connu pour la scène {sceneName}, elle restera vide.");
                    break;
            }

            // La mer fait exception, et elle seule : y tomber est la sanction que le niveau pirate
            // oppose à qui quitte le pont, et l'entourer d'un mur reviendrait à la retirer.
            if (sceneName != CatalogBuilder.PirateScene)
            {
                EncloseGround();
            }
        }

        /// <summary>Hauteur de l'enceinte. Au-delà de tout saut, et sans plafond au-dessus de la tête.</summary>
        private const float BoundaryHeight = 8f;

        private const float BoundaryThickness = 1f;

        /// <summary>
        /// Entoure le sol de la scène de quatre murs.
        ///
        /// Le sol de chaque niveau s'arrête quelque part, et jusqu'ici rien n'empêchait d'aller
        /// jusqu'au bord puis de tomber dans le vide — d'où l'on ne revient pas, et où le niveau
        /// continue sans nous. Les niveaux qui ont déjà leurs propres cloisons ne s'en trouvent pas
        /// changés : l'enceinte se pose au bord du sol, c'est-à-dire derrière elles.
        ///
        /// Les murs suivent les dimensions du sol plutôt que celles du niveau. C'est ce qui permet
        /// de n'écrire cette clôture qu'une fois : chaque niveau étire déjà son sol à sa mesure, et
        /// une enceinte qui le suit est bonne pour tous, y compris pour ceux qu'on ajoutera.
        /// </summary>
        public static void EncloseGround()
        {
            GameObject ground = Find(SceneBuilder.GroundObjectName);
            MeshFilter mesh = ground == null ? null : ground.GetComponent<MeshFilter>();

            if (mesh == null || mesh.sharedMesh == null)
            {
                Debug.LogWarning("LevelSceneBuilder : sol introuvable ou sans maillage, la scène restera ouverte sur le vide.");
                return;
            }

            // Les dimensions se calculent depuis le maillage et son échelle, et non depuis les
            // bornes du collisionneur : celles-ci ne sont mises à jour qu'après un tour de boucle,
            // et le montage écrit tout dans la même image.
            Vector3 scale = ground.transform.localScale;
            Vector3 size = mesh.sharedMesh.bounds.size;
            Vector3 center = ground.transform.position;

            float halfX = size.x * scale.x * 0.5f;
            float halfZ = size.z * scale.z * 0.5f;
            float y = center.y + BoundaryHeight * 0.5f;

            // Posés en dedans d'une demi-épaisseur : à cheval sur le bord, ils laisseraient une
            // bande de sol de l'autre côté, où l'on se tiendrait hors de l'enceinte.
            float x = halfX - BoundaryThickness * 0.5f;
            float z = halfZ - BoundaryThickness * 0.5f;

            Vector3 alongX = new Vector3(halfX * 2f, BoundaryHeight, BoundaryThickness);
            Vector3 alongZ = new Vector3(BoundaryThickness, BoundaryHeight, halfZ * 2f);

            BuildBoundary("BoundaryNorth", new Vector3(center.x, y, center.z + z), alongX);
            BuildBoundary("BoundarySouth", new Vector3(center.x, y, center.z - z), alongX);
            BuildBoundary("BoundaryEast", new Vector3(center.x + x, y, center.z), alongZ);
            BuildBoundary("BoundaryWest", new Vector3(center.x - x, y, center.z), alongZ);
        }

        private static void BuildBoundary(string name, Vector3 position, Vector3 scale)
        {
            GameObject wall = EnsurePrimitive(name, PrimitiveType.Cube, position);
            wall.transform.rotation = Quaternion.identity;
            wall.transform.localScale = scale;
            MaterialBuilder.Paint(wall, "Boundary", Palette.Boundary);
        }

        /// <summary>Épaisseur d'une tache : de quoi la voir sans qu'elle fasse trébucher.</summary>
        private const float DustStainThickness = 0.03f;

        /// <summary>Demi-côté de la cave, murs exclus.</summary>
        private const float CaveHalfSize = 15f;

        /// <summary>Hauteur sous plafond. Basse à dessein : c'est une cave, pas une salle.</summary>
        private const float CaveHeight = 4.5f;

        /// <summary>
        /// Ménage au château : cinq taches à effacer avant la fin du minuteur. Le contrôleur les
        /// recense lui-même au démarrage, il n'y a donc rien à lui affecter.
        ///
        /// L'équipe y entre balai en main : c'est le seul niveau qui reprend son arme à chacun, et
        /// c'est ce qui fait du ménage une corvée et non un combat contre de la poussière.
        /// </summary>
        private static void BuildCleaning()
        {
            GameObject root = EnsureRoot();
            CleaningLevelController controller = EnsureComponent<CleaningLevelController>(root);
            EditorSerialization.SetFloat(controller, "_timeLimitSeconds", 120f);

            List<Vector3> rooms = BuildCave();

            // Rechargé après l'ouverture de la scène, jamais avant : voir CatalogBuilder.Load.
            WeaponDefinition broom = CatalogBuilder.Load<WeaponDefinition>(CatalogBuilder.BroomPath);
            LevelLoadout loadout = EnsureComponent<LevelLoadout>(root);
            EditorSerialization.SetReference(loadout, "_weapon", broom);

            Vector3[] spots =
            {
                new Vector3(-8f, 0f, 4f),
                new Vector3(-3f, 0f, 10f),
                new Vector3(4f, 0f, 7f),
                new Vector3(9f, 0f, -1f),
                new Vector3(-6f, 0f, -4f)
            };

            for (int i = 0; i < spots.Length; i++)
            {
                // Les cubes des montages antérieurs sont retirés : laissés là, le contrôleur les
                // compterait parmi les zones à nettoyer et le niveau ne finirait jamais.
                DestroyByName($"DustPile{i + 1}");

                // Les taches sont distribuées salle par salle plutôt que semées dans la première :
                // une cave qui s'est étendue demande alors d'aller voir dans l'autre pièce, ce qui
                // est la seule chose que ces salles supplémentaires peuvent demander.
                Vector3 spot = rooms[i % rooms.Count] + spots[i];

                GameObject stain = EnsurePrimitive($"DustStain{i + 1}", PrimitiveType.Cylinder, spot + Vector3.up * (DustStainThickness * 0.5f));
                stain.transform.localScale = new Vector3(2.6f, DustStainThickness, 2.6f);
                MaterialBuilder.Paint(stain, "DustPile", Palette.DustPile);

                // Le collisionneur de la primitive est une capsule, qui reste une demi-sphère une
                // fois la forme aplatie : elle poserait un dôme invisible au milieu de la salle.
                // Une boîte suit la tache, assez basse pour qu'on marche dessus sans la sentir.
                RemoveCollider(stain);
                EnsureComponent<BoxCollider>(stain);

                EditorSerialization.SetFloat(EnsureComponent<DustPile>(stain), "_resistance", 20f);
            }
        }

        /// <summary>
        /// La cave : quatre murs, un plafond bas, quelques piliers et des torches.
        ///
        /// Fermée, et c'est tout l'intérêt. Le ménage se déroulait jusqu'ici sur un sol ouvert sous
        /// un ciel vide, où l'on voyait les cinq taches d'un seul coup d'œil depuis le point
        /// d'apparition : il n'y avait rien à chercher, seulement à marcher. Des murs et des piliers
        /// rendent au niveau la seule chose qu'il puisse demander — trouver ce qui reste à faire.
        ///
        /// Les torches ne sont pas un ornement : sous un plafond, la lumière directionnelle de la
        /// scène ne descend plus jusqu'au sol, et une cave sans torche est une cave noire.
        /// </summary>
        /// <summary>Largeur d'un passage percé entre deux salles.</summary>
        private const float CaveDoorWidth = 5f;

        /// <summary>Chance qu'un côté de la première salle ouvre sur une autre.</summary>
        private const float CaveRoomChance = 0.10f;

        /// <summary>Ce que chaque salle de plus retire à cette chance. Le creusement s'éteint de lui-même.</summary>
        private const float CaveRoomFalloff = 0.01f;

        /// <summary>Nombre de salles au-delà duquel on arrête, quoi que disent les tirages.</summary>
        private const int CaveRoomLimit = 12;

        /// <summary>
        /// Creuse la cave et rend le centre de chacune de ses salles, la première en tête.
        ///
        /// Elle n'a plus une salle mais un nombre tiré au sort. Chaque côté d'une salle peut ouvrir
        /// sur une voisine, et chaque voisine peut à son tour en ouvrir d'autres, avec une chance
        /// qui décroît d'un point à chaque génération : le creusement s'éteint donc de lui-même, sans
        /// qu'aucune limite arbitraire n'ait à l'arrêter — et la plupart des visites ne donnent
        /// qu'une salle ou deux, ce qui fait de la grande cave une trouvaille plutôt qu'une norme.
        ///
        /// Ce que cela change au jeu : ce qu'on vient chercher — les taches, les rats — est réparti
        /// entre les salles, si bien qu'un niveau de deux salles demande de trouver la seconde avant
        /// de pouvoir le finir. Le minuteur, lui, ne change pas.
        /// </summary>
        private static List<Vector3> BuildCave()
        {
            GameObject cave = FindOrCreate("Cave");
            cave.transform.position = Vector3.zero;

            // Tout ce qui est sous la cave a été creusé par un tirage précédent : le plan n'étant
            // pas le même d'un montage à l'autre, ce qui reste en place serait un mur au milieu du
            // vide ou une cloison en travers d'un passage.
            ClearChildren(cave.transform);

            List<Vector2Int> cells = PlanCaveRooms();
            HashSet<Vector2Int> rooms = new HashSet<Vector2Int>(cells);

            float span = CaveHalfSize * 2f;
            float wallY = CaveHeight * 0.5f;

            StretchCaveGround(cells, span);

            HashSet<string> built = new HashSet<string>();

            for (int i = 0; i < cells.Count; i++)
            {
                Vector2Int cell = cells[i];
                Vector3 center = CaveRoomCenter(cell, span);

                BuildCaveBlock(cave.transform, $"Ceiling{i}", center + Vector3.up * CaveHeight, new Vector3(span, 0.6f, span));
                BuildCavePillars(cave.transform, i, center);

                foreach (Vector2Int step in s_caveDirections)
                {
                    Vector2Int neighbour = cell + step;

                    // Le mur entre deux salles appartient aux deux : il n'est bâti qu'une fois, à
                    // la demande de la première qui le réclame.
                    string key = CaveWallKey(cell, neighbour);

                    if (!built.Add(key))
                    {
                        continue;
                    }

                    BuildCaveWall(cave.transform, key, center, step, span, wallY, rooms.Contains(neighbour));
                }
            }

            List<Vector3> centers = new List<Vector3>(cells.Count);

            foreach (Vector2Int cell in cells)
            {
                centers.Add(CaveRoomCenter(cell, span));
            }

            return centers;
        }

        private static readonly Vector2Int[] s_caveDirections =
        {
            new Vector2Int(0, 1),
            new Vector2Int(0, -1),
            new Vector2Int(1, 0),
            new Vector2Int(-1, 0)
        };

        /// <summary>
        /// Tire le plan des salles : la première à l'origine, puis de proche en proche.
        ///
        /// Le parcours se fait en largeur et non en profondeur, pour que la chance décroisse avec
        /// l'éloignement de la première salle et non avec l'ordre des tirages — une cave qui
        /// s'étend doit s'essouffler en s'éloignant, quelle que soit la branche empruntée.
        /// </summary>
        private static List<Vector2Int> PlanCaveRooms()
        {
            List<Vector2Int> rooms = new List<Vector2Int> { Vector2Int.zero };
            HashSet<Vector2Int> taken = new HashSet<Vector2Int> { Vector2Int.zero };
            Queue<KeyValuePair<Vector2Int, int>> pending = new Queue<KeyValuePair<Vector2Int, int>>();
            pending.Enqueue(new KeyValuePair<Vector2Int, int>(Vector2Int.zero, 0));

            while (pending.Count > 0 && rooms.Count < CaveRoomLimit)
            {
                KeyValuePair<Vector2Int, int> current = pending.Dequeue();
                float chance = CaveRoomChance - CaveRoomFalloff * current.Value;

                if (chance <= 0f)
                {
                    continue;
                }

                foreach (Vector2Int step in s_caveDirections)
                {
                    Vector2Int next = current.Key + step;

                    if (taken.Contains(next) || Random.value > chance || rooms.Count >= CaveRoomLimit)
                    {
                        continue;
                    }

                    taken.Add(next);
                    rooms.Add(next);
                    pending.Enqueue(new KeyValuePair<Vector2Int, int>(next, current.Value + 1));
                }
            }

            return rooms;
        }

        /// <summary>
        /// Un mur de salle, percé d'un passage quand une voisine se trouve derrière. Le passage est
        /// laissé ouvert plutôt que porté par une porte : on doit voir de la salle qu'on nettoie
        /// qu'il en existe une autre, sans avoir à s'en approcher pour le découvrir.
        /// </summary>
        private static void BuildCaveWall(
            Transform parent,
            string name,
            Vector3 center,
            Vector2Int step,
            float span,
            float wallY,
            bool open)
        {
            Vector3 outward = new Vector3(step.x, 0f, step.y);
            Vector3 along = new Vector3(step.y, 0f, step.x);
            Vector3 middle = center + outward * (span * 0.5f) + Vector3.up * wallY;

            Vector3 thickness = new Vector3(
                Mathf.Abs(outward.x) + Mathf.Abs(along.x) * span,
                CaveHeight,
                Mathf.Abs(outward.z) + Mathf.Abs(along.z) * span);

            if (!open)
            {
                BuildCaveBlock(parent, name, middle, thickness);
                return;
            }

            // Le passage est laissé au milieu : deux tronçons de part et d'autre, chacun de la
            // moitié de ce qui reste.
            float side = (span - CaveDoorWidth) * 0.5f;

            Vector3 piece = new Vector3(
                Mathf.Abs(outward.x) + Mathf.Abs(along.x) * side,
                CaveHeight,
                Mathf.Abs(outward.z) + Mathf.Abs(along.z) * side);

            float offset = (span - side) * 0.5f;

            BuildCaveBlock(parent, $"{name}A", middle + along * offset, piece);
            BuildCaveBlock(parent, $"{name}B", middle - along * offset, piece);
        }

        /// <summary>
        /// Les quatre piliers d'une salle, décalés du centre : ils coupent la vue sans jamais
        /// enfermer, et ce sont eux qui obligent à faire le tour de la salle pour la vider.
        /// </summary>
        private static void BuildCavePillars(Transform parent, int room, Vector3 center)
        {
            Vector3[] pillars =
            {
                new Vector3(-7f, 0f, 6f),
                new Vector3(6f, 0f, 9f),
                new Vector3(8f, 0f, -5f),
                new Vector3(-5f, 0f, -8f)
            };

            for (int i = 0; i < pillars.Length; i++)
            {
                Vector3 foot = center + pillars[i];

                BuildCaveBlock(
                    parent,
                    $"Pillar{room}_{i + 1}",
                    foot + Vector3.up * (CaveHeight * 0.5f),
                    new Vector3(1.6f, CaveHeight, 1.6f));

                BuildTorch(parent, $"Torch{room}_{i + 1}", foot + new Vector3(0f, CaveHeight * 0.62f, 0f));
            }
        }

        /// <summary>Étend le sol commun sous toutes les salles creusées, d'un mur à l'autre.</summary>
        private static void StretchCaveGround(List<Vector2Int> cells, float span)
        {
            int minX = int.MaxValue;
            int maxX = int.MinValue;
            int minZ = int.MaxValue;
            int maxZ = int.MinValue;

            foreach (Vector2Int cell in cells)
            {
                minX = Mathf.Min(minX, cell.x);
                maxX = Mathf.Max(maxX, cell.x);
                minZ = Mathf.Min(minZ, cell.y);
                maxZ = Mathf.Max(maxZ, cell.y);
            }

            // Une unité de débord : les murs font une unité d'épaisseur et sont posés à cheval sur
            // le bord des salles, il leur faut donc de quoi reposer.
            float width = (maxX - minX + 1) * span + 2f;
            float depth = (maxZ - minZ + 1) * span + 2f;
            Vector3 center = new Vector3((minX + maxX) * 0.5f * span, 0f, (minZ + maxZ) * 0.5f * span);

            StretchGround(center, new Vector3(width * 0.1f, 1f, depth * 0.1f));

            GameObject ground = Find(SceneBuilder.GroundObjectName);

            if (ground != null)
            {
                MaterialBuilder.Paint(ground, "CaveFloor", Palette.CaveFloor);
            }
        }

        private static Vector3 CaveRoomCenter(Vector2Int cell, float span)
        {
            return new Vector3(cell.x * span, 0f, cell.y * span);
        }

        /// <summary>
        /// Le nom d'un mur, le même vu de ses deux côtés : celui de la plus petite des deux salles
        /// qu'il sépare, et l'axe qu'il barre.
        /// </summary>
        private static string CaveWallKey(Vector2Int cell, Vector2Int neighbour)
        {
            Vector2Int low = new Vector2Int(Mathf.Min(cell.x, neighbour.x), Mathf.Min(cell.y, neighbour.y));
            return cell.x == neighbour.x ? $"WallH_{low.x}_{low.y}" : $"WallV_{low.x}_{low.y}";
        }

        /// <summary>Vide un objet de tout ce qu'un montage antérieur lui a accroché.</summary>
        private static void ClearChildren(Transform parent)
        {
            for (int i = parent.childCount - 1; i >= 0; i--)
            {
                Object.DestroyImmediate(parent.GetChild(i).gameObject);
            }
        }

        private static void BuildCaveBlock(Transform parent, string name, Vector3 position, Vector3 scale)
        {
            BuildBlock(parent, name, position, scale, "CaveWall", Palette.CaveWall);
        }

        /// <summary>
        /// Pose un bloc de décor : un cube peint, réemployé s'il existe déjà.
        ///
        /// Laissé hors de la couche du sol, comme les murs des salles d'échecs : la sphère sous les
        /// pieds les rencontrerait dès qu'on se colle à eux, et l'on sauterait indéfiniment le long
        /// d'un mur.
        /// </summary>
        private static GameObject BuildBlock(Transform parent, string name, Vector3 position, Vector3 scale, string role, Color color)
        {
            Transform existing = parent.Find(name);
            GameObject block;

            if (existing != null)
            {
                block = existing.gameObject;
            }
            else
            {
                block = GameObject.CreatePrimitive(PrimitiveType.Cube);
                block.name = name;
                block.transform.SetParent(parent, true);
            }

            block.transform.position = position;
            block.transform.localScale = scale;
            MaterialBuilder.Paint(block, role, color);

            // Une cloison retirée par un montage antérieur doit revenir : c'est la fuite de l'alien
            // qui l'ouvre, en jeu, et la scène part toujours close.
            block.SetActive(true);
            return block;
        }

        /// <summary>Une torche : une source de lumière chaude, sans support à modéliser.</summary>
        private static void BuildTorch(Transform parent, string name, Vector3 position)
        {
            Transform existing = parent.Find(name);
            GameObject torch = existing != null ? existing.gameObject : new GameObject(name);
            torch.transform.SetParent(parent, true);
            torch.transform.position = position;

            Light light = EnsureComponent<Light>(torch);
            light.type = LightType.Point;
            light.color = Palette.Torch;
            light.range = 18f;
            light.intensity = 3.2f;

            // Sans ombres : quatre sources qui en projettent dans une salle à piliers coûtent cher
            // pour un niveau dont l'enjeu est de voir la poussière, pas de voir les ombres.
            light.shadows = LightShadows.None;
        }

        /// <summary>
        /// Cave aux rats : la même cave que le ménage, peuplée de bêtes qui détalent.
        ///
        /// Le décor est repris tel quel, et c'est voulu : deux niveaux faciles dans le même sous-sol
        /// donnent au château une cohérence que quatre décors sans rapport ne donneraient pas, et
        /// ce qui change d'un niveau à l'autre — balayer, ou courir après — se voit d'autant mieux
        /// que le reste ne change pas.
        /// </summary>
        private static void BuildRatHunt()
        {
            GameObject root = EnsureRoot();
            RatHuntLevelController controller = EnsureComponent<RatHuntLevelController>(root);
            EditorSerialization.SetFloat(controller, "_timeLimitSeconds", 150f);

            List<Vector3> rooms = BuildCave();

            Vector3[] burrows =
            {
                new Vector3(-9f, 0.35f, 6f),
                new Vector3(7f, 0.35f, 9f),
                new Vector3(11f, 0.35f, -3f),
                new Vector3(-6f, 0.35f, -9f),
                new Vector3(2f, 0.35f, 2f),
                new Vector3(-11f, 0.35f, -2f),
                new Vector3(9f, 0.35f, 4f)
            };

            GameObject burrowRoot = FindOrCreate("Burrows");
            burrowRoot.transform.SetParent(root.transform, false);

            Transform[] posts = new Transform[burrows.Length];

            // Les rats que les montages antérieurs avaient posés dans la cave s'en vont : ils ne
            // sont plus du décor mais des créatures que l'hôte lâche. Laissés là, ils cohabiteraient
            // avec ceux qu'on lâche, se simuleraient sur chaque machine et fausseraient le compte.
            for (int i = 0; i < burrows.Length; i++)
            {
                DestroyByName($"Rat{i + 1}");
            }

            for (int i = 0; i < burrows.Length; i++)
            {
                // Un terrier par salle, à tour de rôle : les rats ne fuient que dans la leur — leur
                // secteur fait douze unités, une salle en fait trente — et une cave étendue oblige
                // donc à les chasser pièce par pièce plutôt qu'en tournant au même endroit.
                //
                // Ce ne sont plus les rats qui sont posés ici mais leurs terriers : la cave ne
                // contient qu'un repère par bête, et c'est l'hôte qui les lâche à l'ouverture, une
                // seule fois pour toute l'équipe.
                posts[i] = FindOrCreateChild(burrowRoot.transform, $"Burrow{i + 1}").transform;
                posts[i].position = rooms[i % rooms.Count] + burrows[i];
            }

            // Le prefab n'est chargé qu'ici, la scène du niveau étant ouverte depuis longtemps :
            // chargé avant elle, il deviendrait une référence morte qui s'écrirait « None » sans
            // erreur, et la cave n'aurait aucun rat sans que rien ne le dise.
            EditorSerialization.SetReference(controller, "_ratPrefab", EnemyPrefabBuilder.Load(EnemyPrefabBuilder.RatName));
            EditorSerialization.SetArray(controller, "_burrows", posts);
        }

        /// <summary>Côté du dédale aux coffres, en cases. Quinze : on s'y perd, et c'est le sujet.</summary>
        private const int VaultMazeSide = 15;

        /// <summary>
        /// Le dédale aux coffres : un labyrinthe immense, creusé à chaque visite, et des coffres
        /// semés dedans.
        ///
        /// La scène ne contient presque rien — un point d'ancrage, un modèle de coffre éteint, un
        /// sol. Tout le reste naît en jeu : c'est la seule façon qu'un plan de deux cent vingt-cinq
        /// cases ne soit pas le même deux fois, et c'est ce qui distingue ce niveau d'un décor
        /// qu'on apprend par cœur à la deuxième visite.
        /// </summary>
        private static void BuildVault(GameObject player)
        {
            GameObject root = EnsureRoot();
            VaultLevelController controller = EnsureComponent<VaultLevelController>(root);

            // Le sol s'arrête exactement au bord du dédale, et c'est ce qui interdit d'en faire le
            // tour. Il débordait de neuf unités : le pourtour du dédale est percé de deux trous —
            // l'entrée à un coin, la sortie au coin opposé — et cette marge les reliait par
            // l'extérieur. On sortait par l'entrée, on longeait le mur, on rentrait par la sortie,
            // et le plan tout entier était contourné en dix secondes.
            //
            // Le plan primitif mesure dix unités : son échelle vaut le dixième du côté voulu.
            // L'enceinte que pose le montage vient alors se plaquer contre le pourtour et boucher
            // ces deux trous, ce qui est sans conséquence : l'équipe est déposée dans la case
            // d'entrée, et c'est le trésor du fond qui marque désormais la sortie.
            float side = VaultMazeSide * AlienMazeCell;
            StretchGround(new Vector3(side * 0.5f, 0f, side * 0.5f), new Vector3(side * 0.1f, 1f, side * 0.1f));

            // L'avatar est posé dans la case d'entrée, et non à l'origine de la scène. Depuis que le
            // sol s'arrête au bord du dédale, cette origine est son coin exact : l'avatar y attendait
            // le départ du niveau à cheval sur le vide, et tombait avant que le dédale n'existe.
            // C'est le contrôleur qui le replacera ensuite, l'entrée n'étant creusée qu'en jeu.
            if (player != null)
            {
                player.transform.SetPositionAndRotation(
                    new Vector3(AlienMazeCell * 0.5f, 1.2f, AlienMazeCell * 0.5f),
                    Quaternion.identity);
            }

            GameObject mazeRoot = FindOrCreate("VaultMaze");
            mazeRoot.transform.position = Vector3.zero;
            mazeRoot.transform.rotation = Quaternion.identity;

            AlienMaze maze = EnsureComponent<AlienMaze>(mazeRoot);
            EditorSerialization.SetInt(maze, "_columns", VaultMazeSide);
            EditorSerialization.SetInt(maze, "_rows", VaultMazeSide);
            EditorSerialization.SetFloat(maze, "_cellSize", AlienMazeCell);
            EditorSerialization.SetFloat(maze, "_wallHeight", 5f);
            EditorSerialization.SetFloat(maze, "_wallThickness", 0.6f);
            EditorSerialization.SetFloat(maze, "_exitReach", 3.5f);
            EditorSerialization.SetBool(maze, "_buildFloor", false);
            EditorSerialization.SetReference(maze, "_wallMaterial", MaterialBuilder.Get("CaveWall", Palette.CaveWall));
            EditorSerialization.SetReference(maze, "_floorMaterial", MaterialBuilder.Get("CaveFloor", Palette.CaveFloor));

            EditorSerialization.SetReference(controller, "_maze", maze);
            EditorSerialization.SetReference(controller, "_chestTemplate", BuildChestTemplate());
            EditorSerialization.SetInt(controller, "_chestCount", 10);
            EditorSerialization.SetReference(controller, "_beastTemplate", BuildVaultBeastTemplate());
            EditorSerialization.SetInt(controller, "_beastCount", 4);

            // Trois cases de dédale : de quoi s'enfoncer dans le plan avant d'en croiser un.
            EditorSerialization.SetFloat(controller, "_beastSafeDistance", AlienMazeCell * 3f);
            EditorSerialization.SetReference(controller, "_treasureTemplate", BuildVaultTreasureTemplate());
            EditorSerialization.SetReference(controller, "_minotaur", BuildMinotaur());
            EditorSerialization.SetFloat(controller, "_minotaurDelaySeconds", 2f);
        }

        /// <summary>
        /// Le minotaure : ce qui attendait au bout du dédale.
        ///
        /// C'est l'alien sous une autre peau, et le réemploi est ici plus qu'une économie. Ce boss
        /// s'endurcit contre l'arme qui le frappe et se dérobe à mi-combat : dans une salle nue,
        /// sans mur derrière quoi souffler, c'est exactement ce qui oblige à dépenser l'actif qu'on
        /// a gardé en réserve tout le dédale. Un adversaire qu'on abat en tapant toujours pareil
        /// aurait rendu les coffres décoratifs.
        ///
        /// Plus grand et plus dur que le gardien du colisée : celui-là termine une descente entière,
        /// pas cinq vagues, et l'équipe arrive devant lui chargée de ce qu'elle a trouvé.
        /// </summary>
        private static AdaptiveAlien BuildMinotaur()
        {
            GameObject go = EnsurePrimitive("Minotaur", PrimitiveType.Capsule, new Vector3(0f, -50f, 0f));
            go.transform.localScale = new Vector3(2.6f, 2.6f, 2.6f);
            MaterialBuilder.Paint(go, "Minotaur", Palette.Minotaur);

            EnsureComponent<EnemyTelegraph>(go);

            // Les cornes, à hauteur de tête et de part et d'autre : c'est tout ce qui le distingue
            // d'une capsule, et c'est assez pour qu'on sache de loin ce qui vient d'entrer.
            BuildHorn(go.transform, "HornLeft", -1f);
            BuildHorn(go.transform, "HornRight", 1f);

            AdaptiveAlien alien = EnsureComponent<AdaptiveAlien>(go);
            EditorSerialization.SetFloat(alien, "_maxHealth", 420f);
            EditorSerialization.SetFloat(alien, "_adaptationPerHit", 0.035f);
            EditorSerialization.SetFloat(alien, "_maxResistance", 0.65f);

            AlienBossPattern pattern = EnsureComponent<AlienBossPattern>(go);
            EditorSerialization.SetFloat(pattern, "_moveSpeed", 3.8f);
            EditorSerialization.SetFloat(pattern, "_meleeTelegraphSeconds", 0.75f);
            EditorSerialization.SetFloat(pattern, "_meleeDamage", 24f);
            EditorSerialization.SetFloat(pattern, "_meleeRange", 5f);
            EditorSerialization.SetFloat(pattern, "_secondsBetweenMelee", 2.8f);

            // Il ne saute pas : une bête d'une tonne qui s'envole n'est pas ce qu'on attend d'un
            // minotaure, et il lui reste sa charge, qui va bien mieux à des cornes. Ce qu'il perd
            // en portée, il le regagne au sol.
            EditorSerialization.SetBool(pattern, "_canLeap", false);
            EditorSerialization.SetBool(pattern, "_slamOnMiss", true);
            EditorSerialization.SetFloat(pattern, "_slamTelegraphSeconds", 0.5f);
            EditorSerialization.SetFloat(pattern, "_slamDamage", 20f);
            EditorSerialization.SetFloat(pattern, "_slamRadius", 7f);
            EditorSerialization.SetFloat(pattern, "_slamKnockback", 14f);

            // Sa charge revient souvent : c'est devenu son seul moyen de rattraper qui s'éloigne.
            EditorSerialization.SetFloat(pattern, "_secondsBetweenRushes", 7f);
            EditorSerialization.SetReference(pattern, "_shockwave", VfxBuilder.BuildShockwave(go.transform, -0.95f, 5.5f));

            UiBuilder.BuildAlienHud(alien, pattern, "MINOTAURE");

            go.SetActive(false);
            return alien;
        }

        /// <summary>Une corne : un cube posé de biais sur la tempe, dans le repère du corps.</summary>
        private static void BuildHorn(Transform parent, string name, float side)
        {
            GameObject horn = EnsurePrimitiveChild(parent, name, PrimitiveType.Cube);
            horn.transform.localPosition = new Vector3(side * 0.42f, 0.62f, 0f);
            horn.transform.localRotation = Quaternion.Euler(0f, 0f, side * -35f);
            horn.transform.localScale = new Vector3(0.5f, 0.14f, 0.14f);
            RemoveCollider(horn);
            MaterialBuilder.Paint(horn, "MinotaurHorn", Palette.MinotaurHorn);
        }

        /// <summary>
        /// Le géant du dédale : une masse qui arpente les couloirs.
        ///
        /// Il a sa propre conduite, et il n'y avait pas moyen d'y couper. Celle des brigands marche
        /// droit sur le plus proche, ce qui va très bien sur un pont de navire et ne veut rien dire
        /// dans un plan à angles droits : le géant poussait contre un mur pour rejoindre quelqu'un
        /// qui se trouvait deux couloirs plus loin. <see cref="MazeStalker"/> le fait avancer de
        /// case en case et ne le lance qu'à vue.
        ///
        /// Lent, il ne rattrape pas qui l'a vu venir ; large, il ne se contourne pas dans un couloir
        /// de cinq unités ; solide, il ne s'abat pas en passant. Les trois ensemble font de lui un
        /// mur qui avance, et un dédale a déjà assez de murs pour qu'on sache ce que cela coûte.
        ///
        /// Il ne monte pas la garde et ne tient rien : il rôde. Un géant posté devant le trésor
        /// n'aurait rien ajouté au plan, il aurait juste ajouté un combat à la fin.
        /// </summary>
        private static GameObject BuildVaultBeastTemplate()
        {
            GameObject beast = EnsurePrimitive("VaultBeastTemplate", PrimitiveType.Capsule, new Vector3(0f, -50f, 0f));
            beast.transform.localScale = new Vector3(2.4f, 2.4f, 2.4f);
            MaterialBuilder.Paint(beast, "VaultBeast", Palette.VaultBeast);

            EnsureComponent<EnemyTelegraph>(beast);
            EditorSerialization.SetFloat(EnsureComponent<EnemyHealth>(beast), "_maxHealth", 150f);

            // Ce qu'un montage antérieur lui avait donné doit partir : deux conduites sur le même
            // corps le feraient avancer deux fois, chacune vers un endroit différent.
            RemoveComponent<PirateBoarder>(beast);

            MazeStalker component = EnsureComponent<MazeStalker>(beast);
            EditorSerialization.SetFloat(component, "_cellSize", AlienMazeCell);
            EditorSerialization.SetFloat(component, "_patrolSpeed", 2.2f);
            EditorSerialization.SetFloat(component, "_chaseSpeed", 3.4f);
            EditorSerialization.SetFloat(component, "_bodyRadius", 1.4f);

            // Il voit loin, mais seulement en ligne droite : dans un dédale, cela revient à voir
            // jusqu'au bout de son couloir et pas un pas au-delà.
            EditorSerialization.SetFloat(component, "_sightRange", 22f);
            EditorSerialization.SetFloat(component, "_memorySeconds", 3f);
            EditorSerialization.SetFloat(component, "_damagePerHit", 22f);
            EditorSerialization.SetFloat(component, "_secondsBetweenHits", 2.2f);

            // Sa portée tient compte de sa taille : mesurée entre les centres, celle d'un homme le
            // laisserait frapper depuis l'intérieur de sa propre carcasse.
            EditorSerialization.SetFloat(component, "_range", 3.6f);

            // Son coup s'annonce longtemps : c'est ce qui laisse le temps de reculer d'un couloir,
            // et donc ce qui fait de lui un obstacle plutôt qu'une sanction.
            EditorSerialization.SetFloat(component, "_telegraphSeconds", 0.8f);

            beast.SetActive(false);
            return beast;
        }

        /// <summary>
        /// Fait d'un objet du décor un objet du réseau : sa position et son cap voyagent, et l'hôte
        /// en fait autorité.
        ///
        /// Réservé à ce qui bouge et qui porte du monde. Un mur n'a rien à répliquer ; un véhicule
        /// sur lequel se tient l'équipe, si — sans quoi le pont n'est pas au même endroit d'une
        /// machine à l'autre, et les passagers tombent à l'eau chez les uns pendant qu'ils marchent
        /// tranquillement chez les autres.
        /// </summary>
        private static void MakeNetworked(GameObject go)
        {
            EnsureComponent<Fusion.NetworkObject>(go);
            EnsureComponent<Fusion.NetworkTransform>(go);
        }

        /// <summary>Retire un composant qu'un montage antérieur avait posé et qui n'a plus lieu d'être.</summary>
        private static void RemoveComponent<T>(GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();

            if (component != null)
            {
                Object.DestroyImmediate(component);
            }
        }

        /// <summary>
        /// Le trésor du fond : un coffre monumental posé sur la case de sortie, et sa lueur.
        ///
        /// La lumière n'est pas un ornement. Le dédale est une grille de couloirs identiques où
        /// toutes les directions se valent ; une lueur dorée au bout de l'un d'eux est la seule
        /// chose qui puisse distinguer la bonne, et elle le fait sans rien dire ni rien afficher.
        /// </summary>
        private static GameObject BuildVaultTreasureTemplate()
        {
            GameObject treasure = EnsurePrimitive("VaultTreasureTemplate", PrimitiveType.Cube, new Vector3(0f, -50f, 0f));
            treasure.transform.localScale = new Vector3(3.2f, 2.2f, 2.4f);
            MaterialBuilder.Paint(treasure, "Chest", Palette.Chest);

            // Le couvercle est décrit dans le repère du coffre, qui est étiré : ses proportions y
            // sont celles d'un cube, et c'est l'étirement de la caisse qui les rend justes.
            GameObject lid = EnsurePrimitiveChild(treasure.transform, "Lid", PrimitiveType.Cube);
            lid.transform.localPosition = new Vector3(0f, 0.62f, 0f);
            lid.transform.localScale = new Vector3(1.06f, 0.3f, 1.06f);
            RemoveCollider(lid);
            MaterialBuilder.Paint(lid, "TreasureLid", Palette.TreasureLid);

            GameObject glow = FindOrCreateChild(treasure.transform, "Glow");
            glow.transform.localPosition = new Vector3(0f, 1.4f, 0f);

            Light light = EnsureComponent<Light>(glow);
            light.type = LightType.Point;
            light.color = Palette.Torch;
            light.range = 22f;
            light.intensity = 3.2f;
            light.shadows = LightShadows.None;

            treasure.SetActive(false);
            return treasure;
        }

        /// <summary>Rend un enfant du nom demandé, créé à partir d'une primitive s'il manque.</summary>
        private static GameObject EnsurePrimitiveChild(Transform parent, string name, PrimitiveType type)
        {
            Transform existing = parent.Find(name);

            if (existing != null)
            {
                return existing.gameObject;
            }

            GameObject child = GameObject.CreatePrimitive(type);
            child.name = name;
            child.transform.SetParent(parent, false);
            return child;
        }

        /// <summary>
        /// Le coffre modèle, éteint : c'est lui que le niveau recopie dans les cases qu'il a
        /// tirées. Son volume d'approche est un déclencheur bien plus large que le coffre lui-même,
        /// sans quoi il faudrait se coller au bois pour que l'invite apparaisse.
        /// </summary>
        private static GameObject BuildChestTemplate()
        {
            // La caisse est un enfant, et le coffre lui-même n'est plus qu'un point sans forme ni
            // échelle. C'est ce qui permet à la trouvaille de faire face à la caméra au-dessus du
            // couvercle : un panneau qui tourne sous un parent étiré en large se déforme à chaque
            // pas qu'on fait autour de lui.
            GameObject chest = FindOrCreate("ChestTemplate");
            chest.transform.position = new Vector3(0f, -50f, 0f);
            chest.transform.rotation = Quaternion.identity;
            chest.transform.localScale = Vector3.one;
            StripMesh(chest);

            // Seule la boîte de l'ancien cube s'en va, et pas n'importe quel collisionneur : la
            // sphère d'approche posée juste après est celle dont le coffre déclare avoir besoin, et
            // Unity refuse — à juste titre — de retirer ce qu'un composant exige.
            RemoveComponent<BoxCollider>(chest);

            GameObject box = EnsurePrimitiveChild(chest.transform, "Box", PrimitiveType.Cube);
            box.transform.localPosition = Vector3.zero;
            box.transform.localScale = new Vector3(1.1f, 0.8f, 0.8f);
            RemoveCollider(box);
            MaterialBuilder.Paint(box, "Chest", Palette.Chest);

            SphereCollider reach = EnsureComponent<SphereCollider>(chest);
            reach.isTrigger = true;
            reach.radius = 2.2f;

            Chest component = EnsureComponent<Chest>(chest);
            EditorSerialization.SetReference(component, "_interactAction", PrefabBuilder.FindPlayerAction("Interact"));
            EditorSerialization.SetReference(component, "_lid", box.GetComponent<Renderer>());
            EditorSerialization.SetReference(component, "_popup", UiBuilder.BuildLootPopup(chest.transform));

            // Une invite, comme la barre et le canon en ont une : le coffre était muet, et rien ne
            // disait qu'il s'ouvrait. Elle est partagée par les dix coffres du dédale — on n'en
            // approche jamais deux à la fois, et chaque exemplaire recopié garde ce même renvoi.
            EditorSerialization.SetReference(
                component,
                "_promptUI",
                UiBuilder.BuildStationPrompt("ChestPrompt", "E — Ouvrir le coffre", 120f));
            EditorSerialization.SetArray(component, "_lootIcons", PowerUpIconBuilder.BuildAll());

            chest.SetActive(false);
            return chest;
        }

        /// <summary>
        /// Retire la forme d'un objet qu'un montage antérieur avait fait naître primitive. Sans
        /// cela, une caisse déplacée dans un enfant laisserait la précédente sur le parent, et le
        /// coffre en aurait deux, l'une dans l'autre.
        /// </summary>
        private static void StripMesh(GameObject go)
        {
            MeshRenderer renderer = go.GetComponent<MeshRenderer>();

            if (renderer != null)
            {
                Object.DestroyImmediate(renderer);
            }

            MeshFilter filter = go.GetComponent<MeshFilter>();

            if (filter != null)
            {
                Object.DestroyImmediate(filter);
            }
        }

        /// <summary>Demi-côté de l'arène du colisée, qui sert de mesure à tout le reste.</summary>
        private const float ArenaHalfSize = 20f;

        /// <summary>Rayon du sable, à l'intérieur de la muraille : c'est là qu'on se bat.</summary>
        private const float ArenaFightRadius = ArenaHalfSize;

        /// <summary>Hauteur de la muraille qui ferme la piste.</summary>
        private const float ArenaWallHeight = 4.5f;

        /// <summary>Ouverture d'une porte, en degrés de muraille.</summary>
        private const float ArenaGateDegrees = 15f;

        /// <summary>
        /// Bâtit l'arène : le sable, la muraille en segments percée de quatre portes, et les
        /// gradins qui montent tout autour. Rend l'angle de chaque porte, dont le lâcher de vagues
        /// tire ses points d'entrée.
        ///
        /// Ronde, et non carrée comme le premier montage. Ce n'est pas qu'une question d'allure :
        /// dans une salle carrée, les coins sont des abris où l'on recule quand ça se gâte, et une
        /// équipe adossée à deux murs ne se fait plus contourner. Un cercle n'a pas de coin — on y
        /// est toujours prenable de dos, et c'est ce qui oblige à tourner avec la vague plutôt qu'à
        /// tenir un point.
        ///
        /// Elle n'a rien autour d'elle. Les trois anneaux de gradins qui la ceignaient sont partis :
        /// ils ne servaient qu'à être vus, on ne pouvait ni y monter ni s'en servir, et ils
        /// enfermaient la piste dans une cuvette qui la faisait paraître plus étroite qu'elle n'est.
        /// </summary>
        private static float[] BuildArena(Transform parent)
        {
            float[] gateAngles = { 45f, 135f, 225f, 315f };

            BuildArenaFloor(parent);
            BuildArenaWall(parent, gateAngles);

            foreach (float angle in gateAngles)
            {
                BuildArenaGate(parent, angle);
            }

            BuildArenaBraziers(parent);
            return gateAngles;
        }

        /// <summary>Le sable : un disque posé sur le sol, sans relief et sans collisionneur.</summary>
        private static void BuildArenaFloor(Transform parent)
        {
            GameObject sand = EnsurePrimitive("ArenaSand", PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f));
            sand.transform.SetParent(parent, true);
            sand.transform.localScale = new Vector3(ArenaFightRadius * 2f, 0.02f, ArenaFightRadius * 2f);
            RemoveCollider(sand);
            MaterialBuilder.Paint(sand, "ArenaSand", Palette.ArenaSand);
        }

        /// <summary>
        /// La muraille, en segments posés le long du cercle. En segments parce que le montage n'a
        /// que des cubes : un mur courbe se fait en juxtaposant des morceaux droits, chacun tourné
        /// de sa part de cercle. Ceux qui tombent dans une embrasure ne sont pas posés.
        /// </summary>
        private static void BuildArenaWall(Transform parent, float[] gateAngles)
        {
            const int segments = 36;
            float step = 360f / segments;

            // Un peu plus long que sa part de cercle : sans ce recouvrement, chaque jointure
            // laisserait une fente par laquelle on verrait le dehors.
            float length = 2f * Mathf.PI * ArenaFightRadius / segments * 1.15f;

            for (int i = 0; i < segments; i++)
            {
                float angle = i * step;

                if (IsInsideGate(angle, gateAngles))
                {
                    continue;
                }

                GameObject block = BuildBlock(
                    parent,
                    $"ArenaWall{i + 1}",
                    OnCircle(angle, ArenaFightRadius, ArenaWallHeight * 0.5f),
                    new Vector3(1f, ArenaWallHeight, length),
                    "ArenaWall",
                    Palette.ArenaWall);

                block.transform.rotation = Tangent(angle);
            }
        }

        /// <summary>Une porte : deux jambages et un linteau, qui encadrent l'embrasure.</summary>
        private static void BuildArenaGate(Transform parent, float angle)
        {
            float half = ArenaGateDegrees * 0.5f;
            string name = $"Gate{Mathf.RoundToInt(angle)}";

            foreach (float side in new[] { -half, half })
            {
                GameObject post = BuildBlock(
                    parent,
                    $"{name}Post{(side < 0f ? "A" : "B")}",
                    OnCircle(angle + side, ArenaFightRadius, ArenaWallHeight * 0.6f),
                    new Vector3(1.6f, ArenaWallHeight * 1.2f, 1.6f),
                    "ArenaGate",
                    Palette.ArenaGate);

                post.transform.rotation = Tangent(angle + side);
            }

            GameObject lintel = BuildBlock(
                parent,
                $"{name}Lintel",
                OnCircle(angle, ArenaFightRadius, ArenaWallHeight * 1.15f),
                new Vector3(1.6f, 0.8f, ArenaGateDegrees * Mathf.Deg2Rad * ArenaFightRadius + 2f),
                "ArenaGate",
                Palette.ArenaGate);

            lintel.transform.rotation = Tangent(angle);
        }

        /// <summary>
        /// L'orientation d'un bloc posé le long du cercle : sa longueur suit la courbe, son
        /// épaisseur pointe vers le centre.
        ///
        /// <para>
        /// C'est le quart de tour qui manquait, et le signe qui était faux. <see cref="OnCircle"/>
        /// mesure ses angles depuis l'axe des z vers celui des x, comme un relèvement : une rotation
        /// de cet angle oriente donc vers le point, c'est-à-dire le long du rayon. Un mur, lui, doit
        /// être perpendiculaire au rayon. La muraille du colisée était tournée de l'angle opposé,
        /// sans le quart de tour : ses segments partaient en épis, la piste fuyait entre eux, et
        /// seuls ceux du nord et du sud tombaient juste par symétrie.
        /// </para>
        /// </summary>
        private static Quaternion Tangent(float degrees)
        {
            return Quaternion.Euler(0f, degrees + 90f, 0f);
        }

        /// <summary>
        /// Les braseros du pourtour. Le colisée est à ciel ouvert, mais sa muraille porte une ombre
        /// franche sur le sable : sans eux, la moitié de la piste se joue dans le noir selon l'heure
        /// qu'indique la lumière de la scène.
        /// </summary>
        private static void BuildArenaBraziers(Transform parent)
        {
            for (int i = 0; i < 6; i++)
            {
                float angle = i * 60f + 30f;

                GameObject brazier = FindOrCreateChild(parent, $"Brazier{i + 1}");
                brazier.transform.position = OnCircle(angle, ArenaFightRadius - 1f, ArenaWallHeight);

                Light light = EnsureComponent<Light>(brazier);
                light.type = LightType.Point;
                light.color = Palette.Torch;
                light.range = 26f;
                light.intensity = 2.4f;
                light.shadows = LightShadows.None;
            }
        }

        /// <summary>Vrai quand cet angle tombe dans l'embrasure d'une porte.</summary>
        private static bool IsInsideGate(float angle, float[] gateAngles)
        {
            foreach (float gate in gateAngles)
            {
                if (Mathf.Abs(Mathf.DeltaAngle(angle, gate)) <= ArenaGateDegrees * 0.5f)
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>Un point du cercle de l'arène, à l'angle, au rayon et à la hauteur donnés.</summary>
        private static Vector3 OnCircle(float degrees, float radius, float height)
        {
            float radians = degrees * Mathf.Deg2Rad;
            return new Vector3(Mathf.Sin(radians) * radius, height, Mathf.Cos(radians) * radius);
        }

        /// <summary>
        /// Le colisée : une arène close, des vagues d'ennemis venus des autres niveaux, un gardien
        /// pour finir.
        ///
        /// Les modèles d'assaillants sont montés ici et non empruntés à leurs scènes : une scène ne
        /// peut pas lire le contenu d'une autre, et c'est tant mieux — le colisée choisit ce qu'il
        /// convoque et ce qu'il en fait, plutôt que d'hériter des réglages d'un niveau dont
        /// l'équilibre n'était pas le sien.
        /// </summary>
        private static void BuildColosseum()
        {
            GameObject root = EnsureRoot();
            ColosseumLevelController controller = EnsureComponent<ColosseumLevelController>(root);

            StretchGround(Vector3.zero, new Vector3(ArenaHalfSize * 0.35f, 1f, ArenaHalfSize * 0.35f));

            // Les quatre murs droits d'un montage antérieur n'ont plus lieu d'être : la muraille
            // est maintenant faite de segments, et les laisser barrerait l'arène en croix.
            GameObject arena = FindOrCreate("Arena");
            arena.transform.position = Vector3.zero;

            foreach (string wall in new[] { "WallNorth", "WallSouth", "WallEast", "WallWest" })
            {
                DestroyByName(wall);
            }

            // Les gradins d'un montage antérieur s'en vont avec eux : trois anneaux de trente-deux
            // unités de rayon qu'aucun montage ne repose désormais, et que rien n'irait retirer.
            foreach (string tier in new[] { "ArenaTier1", "ArenaTier2", "ArenaTier3" })
            {
                DestroyByName(tier);
            }

            float[] gateAngles = BuildArena(arena.transform);

            // Les portes par lesquelles entrent les vagues : quatre, aux quatre points de la
            // muraille, pour que l'équipe ne puisse pas se poster face à une seule et attendre.
            GameObject spawnerRoot = FindOrCreate("ArenaGates");
            spawnerRoot.transform.position = Vector3.zero;
            WaveSpawner spawner = EnsureComponent<WaveSpawner>(spawnerRoot);

            Transform[] gates = new Transform[gateAngles.Length];

            for (int i = 0; i < gateAngles.Length; i++)
            {
                // Les assaillants naissent dans l'embrasure et non au centre : on les voit arriver
                // par une porte, ce qui donne une seconde pour décider de quel côté aller.
                gates[i] = BuildAmbushPost(
                    spawnerRoot.transform,
                    $"Gate{i + 1}",
                    OnCircle(gateAngles[i], ArenaFightRadius - 1.5f, 1.1f));
            }

            EditorSerialization.SetArray(spawner, "_spawnPoints", gates);
            EditorSerialization.SetArray(spawner, "_templates", new Object[]
            {
                BuildArenaPieceTemplate(),
                BuildArenaBrawlerTemplate(),
                BuildArenaRatTemplate()
            });

            AdaptiveAlien boss = BuildArenaBoss();

            EditorSerialization.SetReference(controller, "_spawner", spawner);
            EditorSerialization.SetReference(controller, "_boss", boss);
            EditorSerialization.SetInt(controller, "_waveCount", 5);
            EditorSerialization.SetInt(controller, "_firstWaveSize", 3);
            EditorSerialization.SetInt(controller, "_waveGrowth", 2);
            EditorSerialization.SetFloat(controller, "_breathSeconds", 4f);

            UiBuilder.BuildColosseumHud(controller);
        }

        /// <summary>La garde d'échecs de l'arène : elle charge, et rien d'autre.</summary>
        private static GameObject BuildArenaPieceTemplate()
        {
            GameObject piece = EnsurePrimitive("ArenaPieceTemplate", PrimitiveType.Capsule, new Vector3(0f, -50f, 0f));
            MaterialBuilder.Paint(piece, "ChessPiece3", Palette.ChessPieces[2]);
            EnsureComponent<EnemyTelegraph>(piece);

            ChessPiece component = EnsureComponent<ChessPiece>(piece);
            EditorSerialization.SetString(component, "_displayName", "Garde");
            EditorSerialization.SetFloat(component, "_maxHealth", 55f);
            EditorSerialization.SetFloat(component, "_damagePerHit", 12f);
            EditorSerialization.SetFloat(component, "_secondsBetweenHits", 2f);
            EditorSerialization.SetFloat(component, "_range", 3f);
            EditorSerialization.SetFloat(component, "_moveSpeed", 3f);

            // Le secteur couvre l'arène entière : ailleurs il retient la pièce dans sa salle, ici
            // il n'y a qu'une salle et rien à retenir.
            EditorSerialization.SetFloat(component, "_roamRadius", ArenaHalfSize * 2f);
            EditorSerialization.SetEnumArray(component, "_abilities", (int)ChessAbility.Charge);
            EditorSerialization.SetFloat(component, "_abilityChance", 0.5f);
            EditorSerialization.SetFloat(component, "_secondsBetweenAbilities", 7f);
            EditorSerialization.SetInt(component, "_cloneBudget", 0);
            EditorSerialization.SetFloat(component, "_chargeRange", 16f);
            EditorSerialization.SetFloat(component, "_chargeSpeed", 20f);
            EditorSerialization.SetFloat(component, "_chargeSeconds", 0.8f);
            EditorSerialization.SetFloat(component, "_chargeDamage", 16f);
            EditorSerialization.SetFloat(component, "_chargeKnockback", 12f);

            piece.SetActive(false);
            return piece;
        }

        /// <summary>Le spadassin de l'arène : le pirate d'abordage, à pied et sans navire.</summary>
        private static GameObject BuildArenaBrawlerTemplate()
        {
            GameObject brawler = EnsurePrimitive("ArenaBrawlerTemplate", PrimitiveType.Capsule, new Vector3(0f, -50f, 0f));
            brawler.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            MaterialBuilder.Paint(brawler, "Pirate", Palette.Pirate);

            EnsureComponent<EnemyTelegraph>(brawler);
            EditorSerialization.SetFloat(EnsureComponent<EnemyHealth>(brawler), "_maxHealth", 30f);

            PirateBoarder component = EnsureComponent<PirateBoarder>(brawler);
            EditorSerialization.SetFloat(component, "_moveSpeed", 3.8f);
            EditorSerialization.SetFloat(component, "_damagePerHit", 8f);
            EditorSerialization.SetFloat(component, "_secondsBetweenHits", 1.6f);
            EditorSerialization.SetFloat(component, "_range", 2.2f);
            EditorSerialization.SetFloat(component, "_telegraphSeconds", 0.45f);

            brawler.SetActive(false);
            return brawler;
        }

        /// <summary>
        /// Le rat de l'arène. Il ne blesse personne et c'est tout son intérêt : au milieu d'une
        /// vague, il oblige à distinguer ce qui menace de ce qui court, et une équipe qui frappe
        /// tout ce qui bouge perdra son temps sur lui.
        /// </summary>
        private static GameObject BuildArenaRatTemplate()
        {
            GameObject rat = EnsurePrimitive("ArenaRatTemplate", PrimitiveType.Capsule, new Vector3(0f, -50f, 0f));
            rat.transform.localScale = new Vector3(0.5f, 0.35f, 0.5f);
            MaterialBuilder.Paint(rat, "Rat", Palette.Rat);

            EditorSerialization.SetFloat(EnsureComponent<EnemyHealth>(rat), "_maxHealth", 8f);

            Rat component = EnsureComponent<Rat>(rat);
            EditorSerialization.SetFloat(component, "_fleeRadius", 6f);
            EditorSerialization.SetFloat(component, "_fleeSpeed", 6f);
            EditorSerialization.SetFloat(component, "_roamRadius", ArenaHalfSize);

            rat.SetActive(false);
            return rat;
        }

        /// <summary>
        /// Le gardien de l'arène : l'alien, éteint jusqu'à la dernière vague. Il vient avec son ATH,
        /// ses annonces et son adaptation — de quoi faire un dernier temps sans rien écrire de neuf.
        /// </summary>
        private static AdaptiveAlien BuildArenaBoss()
        {
            GameObject go = EnsurePrimitive("ArenaBoss", PrimitiveType.Capsule, new Vector3(0f, 1.5f, 12f));
            go.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
            MaterialBuilder.Paint(go, "Alien", Palette.Alien);

            EnsureComponent<EnemyTelegraph>(go);

            AdaptiveAlien alien = EnsureComponent<AdaptiveAlien>(go);
            EditorSerialization.SetFloat(alien, "_maxHealth", 320f);
            EditorSerialization.SetFloat(alien, "_adaptationPerHit", 0.03f);
            EditorSerialization.SetFloat(alien, "_maxResistance", 0.6f);

            AlienBossPattern pattern = EnsureComponent<AlienBossPattern>(go);
            EditorSerialization.SetFloat(pattern, "_moveSpeed", 3.5f);
            EditorSerialization.SetFloat(pattern, "_meleeTelegraphSeconds", 0.7f);
            EditorSerialization.SetFloat(pattern, "_meleeDamage", 18f);
            EditorSerialization.SetFloat(pattern, "_meleeRange", 4f);
            EditorSerialization.SetFloat(pattern, "_secondsBetweenMelee", 3f);
            EditorSerialization.SetFloat(pattern, "_leapTelegraphSeconds", 1.1f);
            EditorSerialization.SetFloat(pattern, "_leapRiseSeconds", 0.75f);
            EditorSerialization.SetFloat(pattern, "_leapDiveSeconds", 0.45f);
            EditorSerialization.SetFloat(pattern, "_leapKnockback", 14f);
            EditorSerialization.SetFloat(pattern, "_secondsBetweenLeaps", 9f);
            EditorSerialization.SetFloat(pattern, "_secondsBetweenRushes", 11f);
            EditorSerialization.SetReference(pattern, "_shockwave", VfxBuilder.BuildShockwave(go.transform, -0.95f, 5.5f));

            UiBuilder.BuildAlienHud(alien, pattern, "LE GARDIEN");

            go.SetActive(false);
            return alien;
        }

        /// <summary>Longueur de la route du convoi, en unités.</summary>
        private const float ConvoyRouteLength = 240f;

        /// <summary>
        /// Le convoi : une charrette qui avance seule, et ce qui monte dessus en chemin.
        ///
        /// La charrette est le navire du niveau pirate, sans son gouvernail : même composant, même
        /// plateau qui emporte ses passagers. Ce qui a demandé du travail là-bas — un véhicule qui
        /// porte des joueurs sans se disputer leur position avec la physique — n'a pas à être
        /// réinventé parce que le décor a changé.
        /// </summary>
        private static void BuildConvoy(GameObject player)
        {
            GameObject root = EnsureRoot();
            ConvoyLevelController controller = EnsureComponent<ConvoyLevelController>(root);

            // La route déborde l'arrivée d'une trentaine d'unités : c'est de là que naissent les
            // assaillants de la dernière vague, et le sol doit aller jusque-là sous peine de les
            // voir apparaître au-dessus du vide.
            StretchGround(new Vector3(0f, 0f, ConvoyRouteLength * 0.5f), new Vector3(4f, 1f, 32f));

            GameObject cart = EnsurePrimitive("Cart", PrimitiveType.Cube, new Vector3(0f, 0.5f, 0f));
            cart.transform.localScale = new Vector3(6f, 1.5f, 10f);
            cart.transform.rotation = Quaternion.identity;
            SetGroundLayer(cart);
            MaterialBuilder.Paint(cart, "Cart", Palette.Cart);

            ShipController cartController = EnsureComponent<ShipController>(cart);
            MakeNetworked(cart);

            // Lente : c'est une charrette, et l'équipe doit avoir le temps de se battre dessus.
            // Trois unites par seconde : au pas d un attelage, et surtout assez lent pour qu on
            // ait le temps de faire le tour du plateau entre deux assauts. A six, la charrette
            // distancait ce qui la defendait.
            EditorSerialization.SetFloat(cartController, "_maxSpeed", 3f);
            EditorSerialization.SetFloat(cartController, "_acceleration", 1.5f);

            ConvoyCart structure = EnsureComponent<ConvoyCart>(cart);
            EditorSerialization.SetFloat(structure, "_maxStructure", 160f);
            UiBuilder.BuildConvoyCartBar(structure);

            GameObject deck = FindOrCreateChild(cart.transform, "Bed");
            deck.transform.localPosition = Vector3.zero;

            BoxCollider bedVolume = EnsureComponent<BoxCollider>(deck);
            bedVolume.isTrigger = true;
            bedVolume.center = new Vector3(0f, 1f, 0f);
            bedVolume.size = new Vector3(1f, 1.6f, 1f);
            EditorSerialization.SetReference(EnsureComponent<ShipDeck>(deck), "_ship", cartController);

            if (player != null)
            {
                player.transform.SetPositionAndRotation(new Vector3(0f, 2.6f, -2f), Quaternion.identity);
            }

            GameObject finish = EnsurePrimitive("ConvoyFinish", PrimitiveType.Cylinder, new Vector3(0f, 0.05f, ConvoyRouteLength));
            finish.transform.localScale = new Vector3(10f, 0.05f, 10f);
            RemoveCollider(finish);
            MaterialBuilder.Paint(finish, "FinishZone", Palette.FinishZone);

            // Les postes d'embuscade sont accrochés à la charrette, et c'est ce qui fait qu'ils sont
            // toujours devant elle : posés dans la scène, ils restaient aux vingt premiers mètres de
            // la route, et toutes les vagues passées ce point naissaient derrière l'attelage — on ne
            // les voyait jamais arriver, on les découvrait en train de cogner.
            GameObject spawnerRoot = FindOrCreate("ConvoyAmbush");
            spawnerRoot.transform.SetParent(cart.transform, false);
            spawnerRoot.transform.localPosition = Vector3.zero;
            spawnerRoot.transform.localRotation = Quaternion.identity;
            WaveSpawner spawner = EnsureComponent<WaveSpawner>(spawnerRoot);

            // Devant, et assez loin pour qu'on ait le temps de les voir venir. La charrette avance à
            // trois unités par seconde et eux à trois virgule six : ces vingt-cinq unités d'avance
            // laissent une dizaine de secondes avant la rencontre, de face et à découvert.
            //
            // Les postes sont donnés en repère local d'un cube étiré six fois en large et dix fois
            // en long : ils sont donc divisés d'autant, sans quoi la mise à l'échelle du plateau les
            // enverrait à cent unités sur les côtés.
            Vector3 scale = cart.transform.localScale;

            Transform[] posts =
            {
                BuildAmbushPost(spawnerRoot.transform, "PostLeft", Localize(new Vector3(-7f, 0.6f, 25f), scale)),
                BuildAmbushPost(spawnerRoot.transform, "PostRight", Localize(new Vector3(7f, 0.6f, 25f), scale)),
                BuildAmbushPost(spawnerRoot.transform, "PostFront", Localize(new Vector3(0f, 0.6f, 30f), scale))
            };

            EditorSerialization.SetArray(spawner, "_spawnPoints", posts);
            EditorSerialization.SetArray(spawner, "_templates", new Object[] { BuildBrigandTemplate(cartController, cart) });

            EditorSerialization.SetReference(controller, "_cart", cartController);
            EditorSerialization.SetReference(controller, "_cartStructure", structure);
            EditorSerialization.SetReference(controller, "_finish", finish.transform);
            EditorSerialization.SetReference(controller, "_spawner", spawner);
            EditorSerialization.SetFloat(controller, "_metersBetweenWaves", 45f);
            EditorSerialization.SetInt(controller, "_firstWaveSize", 2);
            EditorSerialization.SetInt(controller, "_waveGrowth", 1);

            UiBuilder.BuildConvoyHud(controller);
        }

        /// <summary>
        /// Un poste d'embuscade, rattaché à la charrette : les vagues naissent devant elle où
        /// qu'elle soit rendue, et non à trois endroits fixes de la route qu'elle aurait dépassés.
        ///
        /// Les assaillants naissent à hauteur d'homme et non au sol : rien ne les fait tomber — ils
        /// écrivent leur position sans passer par la physique — et celle qu'on leur donne au départ
        /// est celle qu'ils garderont tout le niveau.
        /// </summary>
        private static Transform BuildAmbushPost(Transform parent, string name, Vector3 offset)
        {
            GameObject post = FindOrCreateChild(parent, name);
            post.transform.localPosition = offset;
            return post.transform;
        }

        /// <summary>
        /// Convertit un écart voulu en unités du monde vers le repère d'un parent mis à l'échelle.
        /// Une primitive étirée transmet son étirement à ses enfants : posé tel quel sous un plateau
        /// dix fois plus long, un écart de trente unités en emmène trois cents.
        /// </summary>
        private static Vector3 Localize(Vector3 offset, Vector3 parentScale)
        {
            return new Vector3(
                parentScale.x == 0f ? 0f : offset.x / parentScale.x,
                parentScale.y == 0f ? 0f : offset.y / parentScale.y,
                parentScale.z == 0f ? 0f : offset.z / parentScale.z);
        }

        /// <summary>
        /// Le brigand : le pirate d'abordage, sous un autre nom. Il fait déjà exactement ce qu'on
        /// attend ici — marcher vers l'équipe sur un plateau qui bouge, annoncer son coup, frapper —
        /// et lui écrire un jumeau n'aurait produit qu'un second fichier à corriger deux fois.
        /// </summary>
        private static GameObject BuildBrigandTemplate(ShipController cart, GameObject objective)
        {
            GameObject brigand = EnsurePrimitive("BrigandTemplate", PrimitiveType.Capsule, new Vector3(0f, -50f, 0f));
            brigand.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            MaterialBuilder.Paint(brigand, "Brigand", Palette.Brigand);

            EnsureComponent<EnemyTelegraph>(brigand);
            EditorSerialization.SetFloat(EnsureComponent<EnemyHealth>(brigand), "_maxHealth", 34f);

            PirateBoarder component = EnsureComponent<PirateBoarder>(brigand);
            EditorSerialization.SetReference(component, "_ship", cart);

            // Il vient casser la charrette, pas courir apres l equipe : c est ce qui oblige
            // celle-ci a revenir vers elle au lieu de reculer devant lui.
            EditorSerialization.SetReference(component, "_objective", objective);
            EditorSerialization.SetFloat(component, "_moveSpeed", 3.6f);
            EditorSerialization.SetFloat(component, "_damagePerHit", 9f);
            EditorSerialization.SetFloat(component, "_secondsBetweenHits", 1.8f);
            EditorSerialization.SetFloat(component, "_range", 2.2f);
            EditorSerialization.SetFloat(component, "_telegraphSeconds", 0.45f);

            brigand.SetActive(false);
            return brigand;
        }

        /// <summary>Distance à parcourir jusqu'à l'arrivée, en unités.</summary>
        private const float PirateRouteLength = 900f;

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

            // La boussole est montée après l'arrivée, parce qu'elle la montre : c'est le seul
            // repère d'une mer où l'on ne voit plus le bord.
            BuildShipCompass(ship.transform, finish.transform);

            EditorSerialization.SetReference(controller, "_ship", ship.transform);
            EditorSerialization.SetReference(controller, "_finishZone", finish.transform);
            EditorSerialization.SetFloat(controller, "_finishRadius", 12f);
            EditorSerialization.SetFloat(controller, "_hullPoints", 200f);

            ShipController shipController = ship.GetComponent<ShipController>();
            GameObject boarderTemplate = BuildBoarderTemplate();

            // La coque dit son état par sa couleur : c'est la seule jauge du niveau, et elle est
            // sur ce qu'on regarde déjà.
            ShipHullTint tint = EnsureComponent<ShipHullTint>(ship);
            EditorSerialization.SetReference(tint, "_level", controller);

            // Et elle devient une cible : c'est ce qui permet aux boulets ennemis de l'entamer en
            // la touchant, plutôt que d'entamer un compteur à distance.
            ShipHull hull = EnsureComponent<ShipHull>(ship);
            EditorSerialization.SetReference(hull, "_level", controller);

            BuildSkiffs(controller, ship.transform);
            BuildBoardingSkiffs(controller, shipController, boarderTemplate);
            BuildBosses(controller, boarderTemplate, finish.transform.position);
        }

        /// <summary>
        /// La mer : un sol très étendu, et mortel. C'est lui qui fait du pont un abri et de la
        /// chute une sanction, là où un simple décor laissait traverser le niveau à pied.
        /// </summary>
        private static void BuildSea()
        {
            // La mer suit la route au lieu d'une taille écrite en dur : trois cents unités de large,
            // et cent de rab au-delà de l'arrivée pour que l'horizon ne soit jamais un bord.
            StretchGround(
                new Vector3(0f, 0f, PirateRouteLength * 0.5f),
                new Vector3(30f, 1f, PirateRouteLength * 0.1f + 10f));

            GameObject ground = Find(SceneBuilder.GroundObjectName);

            if (ground != null)
            {
                EnsureComponent<LethalWater>(ground);
                MaterialBuilder.Paint(ground, "Sea", Palette.Sea);

                // Les bancs de brume vivent sur la mer elle-même : ils vont et viennent tant qu'on
                // y navigue, et rendent leurs réglages au niveau suivant en s'éteignant avec elle.
                EnsureComponent<SeaFog>(ground);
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
            MakeNetworked(ship);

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
            EditorSerialization.SetReference(
                helmComponent,
                "_promptUI",
                UiBuilder.BuildStationPrompt("HelmPrompt", "E — Tenir la barre", 120f));

            BuildSternCannon(ship);

            return ship;
        }

        /// <summary>
        /// Le canon de poupe, à l'arrière du pont : le second poste du navire, celui qui répond.
        ///
        /// Tout est monté sous un nœud dont l'échelle annule celle de la coque. Le cube du navire
        /// mesure neuf sur deux sur vingt, et tout ce qu'on lui accroche sort à ces proportions-là :
        /// le gouvernail a été compensé à la main, un canon en trois pièces ne le serait pas deux
        /// fois de suite sans erreur.
        /// </summary>
        private static void BuildSternCannon(GameObject ship)
        {
            Vector3 hull = ship.transform.localScale;

            GameObject mount = FindOrCreate("SternMount");
            mount.transform.SetParent(ship.transform, false);
            mount.transform.localPosition = new Vector3(0f, 0.5f, -0.42f);
            mount.transform.localRotation = Quaternion.identity;
            mount.transform.localScale = new Vector3(1f / hull.x, 1f / hull.y, 1f / hull.z);

            GameObject carriage = EnsurePrimitive("CannonCarriage", PrimitiveType.Cube, Vector3.zero);
            carriage.transform.SetParent(mount.transform, false);
            carriage.transform.localPosition = new Vector3(0f, 0.25f, 0f);
            carriage.transform.localScale = new Vector3(0.8f, 0.5f, 1f);
            RemoveCollider(carriage);
            MaterialBuilder.Paint(carriage, "Cannon", Palette.Cannon);

            // La volée est un nœud vide et non le cylindre lui-même : le pointage lui écrit sa
            // rotation entière, ce qui remettrait un cylindre debout, l'axe des primitives étant
            // vertical. Le tube est son enfant, couché une fois pour toutes.
            GameObject barrel = FindOrCreate("CannonBarrel");
            barrel.transform.SetParent(mount.transform, false);
            barrel.transform.localPosition = new Vector3(0f, 0.65f, 0f);

            GameObject tube = EnsurePrimitive("CannonTube", PrimitiveType.Cylinder, Vector3.zero);
            tube.transform.SetParent(barrel.transform, false);
            tube.transform.localPosition = new Vector3(0f, 0f, 0.55f);
            tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            tube.transform.localScale = new Vector3(0.34f, 0.55f, 0.34f);
            RemoveCollider(tube);
            MaterialBuilder.Paint(tube, "Cannon", Palette.Cannon);

            GameObject muzzle = FindOrCreate("CannonMuzzle");
            muzzle.transform.SetParent(barrel.transform, false);
            muzzle.transform.localPosition = new Vector3(0f, 0f, 1.25f);

            // Le poste du servant : derrière la pièce, là où l'on vient se placer pour la servir.
            GameObject zone = FindOrCreate("CannonZone");
            zone.transform.SetParent(mount.transform, false);
            zone.transform.localPosition = new Vector3(0f, 0.6f, -1.1f);

            SphereCollider reach = EnsureComponent<SphereCollider>(zone);
            reach.isTrigger = true;
            reach.radius = 1.6f;

            ShipCannon cannon = EnsureComponent<ShipCannon>(zone);
            EditorSerialization.SetReference(cannon, "_interactAction", PrefabBuilder.FindPlayerAction("Interact"));
            EditorSerialization.SetReference(cannon, "_fireAction", PrefabBuilder.FindPlayerAction("Attack"));
            EditorSerialization.SetReference(cannon, "_barrel", barrel.transform);
            EditorSerialization.SetReference(cannon, "_muzzle", muzzle.transform);
            EditorSerialization.SetReference(cannon, "_ballTemplate", BuildCannonBallTemplate());
            EditorSerialization.SetFloat(cannon, "_damage", 34f);
            EditorSerialization.SetFloat(cannon, "_secondsBetweenShots", 1.6f);
            EditorSerialization.SetReference(
                cannon,
                "_promptUI",
                UiBuilder.BuildStationPrompt("CannonPrompt", "E — Servir le canon", 180f));
        }

        /// <summary>
        /// La boussole du bord, posée près de la barre : un cadran et une aiguille qui montre
        /// l'arrivée, avec la distance qui reste écrite dessous.
        ///
        /// Elle vit sur un support qui annule l'échelle de la coque, comme le canon. Un cadran posé
        /// directement sur un cube étiré neuf fois en large et vingt fois en long se déformerait à
        /// chaque tour d'aiguille, l'échelle d'un parent s'appliquant après la rotation de l'enfant.
        /// </summary>
        private static void BuildShipCompass(Transform ship, Transform finish)
        {
            Vector3 hull = ship.localScale;

            GameObject mount = FindOrCreateChild(ship, "CompassMount");
            mount.transform.localPosition = new Vector3(0.1f, 0.62f, 0.27f);
            mount.transform.localRotation = Quaternion.identity;
            mount.transform.localScale = new Vector3(1f / hull.x, 1f / hull.y, 1f / hull.z);

            GameObject dial = EnsurePrimitiveChild(mount.transform, "CompassDial", PrimitiveType.Cylinder);
            dial.transform.localPosition = Vector3.zero;
            dial.transform.localScale = new Vector3(1.3f, 0.06f, 1.3f);
            RemoveCollider(dial);
            MaterialBuilder.Paint(dial, "CompassDial", Palette.CompassDial);

            // L'aiguille est un nœud vide posé au centre du cadran : c'est lui que la boussole fait
            // pivoter, et la barre rouge n'est que son enfant, décalée vers l'avant. Faire tourner
            // la barre elle-même la ferait pivoter autour de son milieu, comme une hélice.
            GameObject needle = FindOrCreateChild(mount.transform, "CompassNeedle");
            needle.transform.localPosition = new Vector3(0f, 0.08f, 0f);

            GameObject bar = EnsurePrimitiveChild(needle.transform, "NeedleBar", PrimitiveType.Cube);
            bar.transform.localPosition = new Vector3(0f, 0f, 0.28f);
            bar.transform.localScale = new Vector3(0.1f, 0.05f, 0.9f);
            RemoveCollider(bar);
            MaterialBuilder.Paint(bar, "CompassNeedle", Palette.CompassNeedle);

            ShipCompass compass = EnsureComponent<ShipCompass>(mount);
            EditorSerialization.SetReference(compass, "_needle", needle.transform);
            EditorSerialization.SetReference(compass, "_target", finish);
            EditorSerialization.SetReference(compass, "_distanceLabel", UiBuilder.BuildCompassLabel(mount.transform));
        }

        /// <summary>
        /// Le boulet modèle, éteint et posé hors du navire : recopié à chaque coup. Hors du navire
        /// parce qu'un modèle rangé dans la coque naîtrait à ses proportions.
        /// </summary>
        private static GameObject BuildCannonBallTemplate()
        {
            GameObject ball = EnsurePrimitive("CannonBallTemplate", PrimitiveType.Sphere, new Vector3(0f, -50f, 0f));
            ball.transform.localScale = Vector3.one * 0.5f;
            RemoveCollider(ball);
            MaterialBuilder.Paint(ball, "Cannon", Palette.Cannon);

            EnsureComponent<CannonBall>(ball);
            ball.SetActive(false);
            return ball;
        }

        /// <summary>
        /// Le pirate modèle, éteint : c'est lui que recopient les chaloupes d'abordage et le
        /// vaisseau fantôme. Un seul modèle pour les deux, parce qu'un pirate est un pirate.
        /// </summary>
        private static GameObject BuildBoarderTemplate()
        {
            GameObject boarder = EnsurePrimitive("PirateTemplate", PrimitiveType.Capsule, new Vector3(0f, -50f, 0f));
            boarder.transform.localScale = new Vector3(0.9f, 0.9f, 0.9f);
            MaterialBuilder.Paint(boarder, "Pirate", Palette.Pirate);

            EnsureComponent<EnemyTelegraph>(boarder);
            EditorSerialization.SetFloat(EnsureComponent<EnemyHealth>(boarder), "_maxHealth", 30f);

            PirateBoarder component = EnsureComponent<PirateBoarder>(boarder);
            EditorSerialization.SetFloat(component, "_moveSpeed", 3.4f);
            EditorSerialization.SetFloat(component, "_damagePerHit", 9f);
            EditorSerialization.SetFloat(component, "_secondsBetweenHits", 1.8f);
            EditorSerialization.SetFloat(component, "_range", 2.2f);
            EditorSerialization.SetFloat(component, "_telegraphSeconds", 0.45f);

            boarder.SetActive(false);
            return boarder;
        }

        /// <summary>
        /// Les chaloupes canonnières, échelonnées le long de la route plutôt que massées au départ.
        ///
        /// Elles arrivent d'abord seules, puis par deux et des deux bords à la fois : une équipe
        /// qui n'a qu'un canon doit alors choisir laquelle traiter, et accepter d'encaisser l'autre.
        /// C'est ce qui fait monter la traversée sans avoir à durcir une seule chaloupe.
        /// </summary>
        /// <summary>Nombre de canonnières semées le long de la route.</summary>
        private const int PirateSkiffCount = 26;

        private static void BuildSkiffs(PirateLevelController controller, Transform target)
        {
            // Les postes sont calculés sur la longueur de la route et non écrits un par un : celle-ci
            // a quadruplé, et une liste de coordonnées les aurait toutes laissées entassées dans le
            // premier quart, avec quatre cents unités de mer vide derrière.
            //
            // Une par côté en alternance, l'écart au cap variant d'un poste à l'autre : deux files
            // parallèles se longeraient sans jamais obliger à choisir un bord.
            Vector3[] posts = new Vector3[PirateSkiffCount];

            for (int i = 0; i < posts.Length; i++)
            {
                float along = Mathf.Lerp(0.12f, 0.97f, i / (float)(posts.Length - 1));
                float side = i % 2 == 0 ? -1f : 1f;
                float offset = 18f + i % 5 * 3f;

                posts[i] = new Vector3(side * offset, 1f, PirateRouteLength * along);
            }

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

                BuildSkiffCannon(skiff);

                // Onze degrés d'écart et trois quarts de correction : à vingt-cinq mètres, le coup
                // tombe à cinq mètres près de son point visé. Un navire lancé et manœuvrant en
                // esquive une bonne part, un navire à l'arrêt les prend tous.
                EditorSerialization.SetFloat(skiff, "_spreadDegrees", 11f);
                EditorSerialization.SetFloat(skiff, "_leadAccuracy", 0.75f);
                EditorSerialization.SetFloat(skiff, "_ballSpeed", 32f);

                EnsureComponent<EnemyTelegraph>(go);

                // Elle se coule désormais : sans points de vie, le canon de poupe tirerait dans
                // quelque chose d'indestructible, et n'aurait servi à rien.
                EditorSerialization.SetFloat(EnsureComponent<EnemyHealth>(go), "_maxHealth", 70f);
            }
        }

        /// <summary>
        /// La pièce d'une chaloupe canonnière : un affût, une volée qui pointe, une bouche.
        ///
        /// Bâtie sous un nœud dont l'échelle annule celle de la coque, comme celle du navire des
        /// joueurs : la chaloupe est un cube étiré, et tout ce qu'on lui accroche sortirait à ses
        /// proportions. La volée est un nœud vide et non le cylindre lui-même — le pointage lui
        /// écrit sa rotation entière, ce qui remettrait un cylindre debout.
        /// </summary>
        private static void BuildSkiffCannon(CannonSkiff skiff)
        {
            Transform hull = skiff.transform;
            Vector3 scale = hull.localScale;

            GameObject mount = FindOrCreateChild(hull, "CannonMount");
            mount.transform.localPosition = new Vector3(0f, 0.5f, 0.1f);
            mount.transform.localRotation = Quaternion.identity;
            mount.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

            GameObject barrel = FindOrCreateChild(mount.transform, "Barrel");
            barrel.transform.localPosition = new Vector3(0f, 0.35f, 0f);

            GameObject tube = EnsurePrimitive($"{skiff.name}Tube", PrimitiveType.Cylinder, Vector3.zero);
            tube.transform.SetParent(barrel.transform, false);
            tube.transform.localPosition = new Vector3(0f, 0f, 0.5f);
            tube.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            tube.transform.localScale = new Vector3(0.3f, 0.5f, 0.3f);
            RemoveCollider(tube);
            MaterialBuilder.Paint(tube, "Cannon", Palette.Cannon);

            GameObject muzzle = FindOrCreateChild(barrel.transform, "Muzzle");
            muzzle.transform.localPosition = new Vector3(0f, 0f, 1.15f);

            EditorSerialization.SetReference(skiff, "_barrel", barrel.transform);
            EditorSerialization.SetReference(skiff, "_muzzle", muzzle.transform);
            EditorSerialization.SetReference(skiff, "_ballTemplate", BuildCannonBallTemplate());
        }

        /// <summary>Rend un enfant du nom demandé, créé vide s'il manque.</summary>
        private static GameObject FindOrCreateChild(Transform parent, string name)
        {
            Transform existing = parent.Find(name);

            if (existing != null)
            {
                return existing.gameObject;
            }

            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            return child;
        }

        /// <summary>
        /// Les chaloupes d'abordage, postées entre les canonnières plutôt qu'avec elles : rencontrer
        /// les deux au même endroit ne laisserait jamais le choix de laquelle traiter d'abord, qui
        /// est tout l'intérêt de les avoir montées différentes.
        /// </summary>
        private static void BuildBoardingSkiffs(PirateLevelController controller, ShipController ship, GameObject boarderTemplate)
        {
            // Six abordages répartis sur toute la traversée, et non trois entassés au début : le
            // navire s'arrête à chacun le temps qu'on dégage le pont, et c'est ce qui rythme une
            // route devenue longue.
            Vector3[] posts = new Vector3[6];

            for (int i = 0; i < posts.Length; i++)
            {
                float along = Mathf.Lerp(0.18f, 0.92f, i / (float)(posts.Length - 1));
                posts[i] = new Vector3(i % 2 == 0 ? 18f : -20f, 1f, PirateRouteLength * along);
            }

            for (int i = 0; i < posts.Length; i++)
            {
                GameObject go = EnsurePrimitive($"BoardingSkiff{i + 1}", PrimitiveType.Cube, posts[i]);
                go.transform.localScale = new Vector3(2.4f, 1.2f, 4f);
                MaterialBuilder.Paint(go, "BoardingSkiff", Palette.BoardingSkiff);

                EnsureComponent<EnemyTelegraph>(go);
                EditorSerialization.SetFloat(EnsureComponent<EnemyHealth>(go), "_maxHealth", 90f);

                BoardingSkiff skiff = EnsureComponent<BoardingSkiff>(go);
                EditorSerialization.SetReference(skiff, "_level", controller);
                EditorSerialization.SetReference(skiff, "_ship", ship);
                EditorSerialization.SetReference(skiff, "_boarderTemplate", boarderTemplate);
                EditorSerialization.SetFloat(skiff, "_detectionRange", 70f);

                // Plus rapide que le navire, dont l'allure maximale est de quatorze : une
                // poursuivante plus lente ne serait qu'un décor qui suit.
                EditorSerialization.SetFloat(skiff, "_speed", 17f);
                EditorSerialization.SetFloat(skiff, "_boardingDistance", 7f);
                EditorSerialization.SetInt(skiff, "_boarderCount", 2);
                EditorSerialization.SetFloat(skiff, "_deckHeight", 2.2f);
            }
        }

        /// <summary>
        /// Les trois gardiens de l'arrivée, montés ensemble et laissés éteints. Le contrôleur en
        /// réveille un au tirage : les monter tous les trois coûte moins qu'instancier celui qu'on
        /// a tiré, et les laisse tous les trois ouverts à l'inspecteur.
        /// </summary>
        private static void BuildBosses(PirateLevelController controller, GameObject boarderTemplate, Vector3 finish)
        {
            PirateBoss kraken = BuildKraken(finish);
            PirateBoss megalodon = BuildMegalodon(finish);
            PirateBoss ghost = BuildGhostShip(finish, boarderTemplate);

            EditorSerialization.SetArray(controller, "_bosses", new Object[] { kraken, megalodon, ghost });
        }

        /// <summary>
        /// Le kraken : quatre bras dressés de part et d'autre de la coque, à portée de lame depuis
        /// le pont. C'est cette portée qui fait de lui le gardien qu'on frappe et non qu'on canonne.
        /// </summary>
        private static PirateBoss BuildKraken(Vector3 finish)
        {
            GameObject root = FindOrCreate("Kraken");
            root.transform.position = finish;
            KrakenBoss boss = EnsureComponent<KrakenBoss>(root);
            EditorSerialization.SetFloat(boss, "_secondsBetweenStrikes", 3.5f);
            EditorSerialization.SetFloat(boss, "_openingDelaySeconds", 2f);

            // Deux bras par bord, décalés en longueur : quatre alignés laisseraient une moitié du
            // pont hors d'atteinte, et l'équipe s'y installerait pour ne plus rien risquer.
            Vector3[] posts =
            {
                new Vector3(-5.2f, 1.5f, 4f),
                new Vector3(5.2f, 1.5f, 1f),
                new Vector3(-5.2f, 1.5f, -3f),
                new Vector3(5.2f, 1.5f, -6f)
            };

            Object[] tentacles = new Object[posts.Length];

            for (int i = 0; i < posts.Length; i++)
            {
                GameObject arm = EnsurePrimitive($"KrakenTentacle{i + 1}", PrimitiveType.Cylinder, Vector3.zero);
                arm.transform.SetParent(root.transform, false);
                arm.transform.localPosition = posts[i];
                arm.transform.localScale = new Vector3(1.1f, 3f, 1.1f);
                MaterialBuilder.Paint(arm, "Kraken", Palette.Kraken);

                EnsureComponent<EnemyTelegraph>(arm);
                EditorSerialization.SetFloat(EnsureComponent<EnemyHealth>(arm), "_maxHealth", 120f);

                KrakenTentacle tentacle = EnsureComponent<KrakenTentacle>(arm);
                EditorSerialization.SetFloat(tentacle, "_telegraphSeconds", 0.9f);
                EditorSerialization.SetFloat(tentacle, "_slamSeconds", 0.35f);
                EditorSerialization.SetFloat(tentacle, "_damage", 22f);
                EditorSerialization.SetFloat(tentacle, "_hullDamage", 12f);
                EditorSerialization.SetFloat(tentacle, "_impactRadius", 3.5f);
                EditorSerialization.SetFloat(tentacle, "_knockback", 10f);
                EditorSerialization.SetFloat(tentacle, "_rearHeight", 2.5f);
                EditorSerialization.SetFloat(tentacle, "_slamDepth", 1.8f);

                tentacles[i] = tentacle;
            }

            EditorSerialization.SetArray(boss, "_tentacles", tentacles);
            root.SetActive(false);
            return boss;
        }

        /// <summary>
        /// Le mégalodon : une masse allongée qui tourne au large. Il n'approche jamais assez pour
        /// être frappé à la main, ce qui est exactement ce qui oblige à se servir du canon.
        /// </summary>
        private static PirateBoss BuildMegalodon(Vector3 finish)
        {
            // Une masse allongée dans l'axe et non une capsule couchée : le requin se tourne vers
            // le navire à chaque image, et une forme dont la longueur ne suit pas son regard se
            // redresserait à la verticale au premier pointage.
            GameObject go = EnsurePrimitive("Megalodon", PrimitiveType.Cube, finish + new Vector3(22f, 0.6f, 0f));
            go.transform.localScale = new Vector3(2.6f, 1.6f, 7f);
            MaterialBuilder.Paint(go, "Megalodon", Palette.Megalodon);

            EnsureComponent<EnemyTelegraph>(go);
            EditorSerialization.SetFloat(EnsureComponent<EnemyHealth>(go), "_maxHealth", 260f);

            MegalodonBoss boss = EnsureComponent<MegalodonBoss>(go);
            EditorSerialization.SetFloat(boss, "_circleRadius", 22f);
            EditorSerialization.SetFloat(boss, "_circleSpeed", 14f);
            EditorSerialization.SetFloat(boss, "_telegraphSeconds", 1.4f);
            EditorSerialization.SetFloat(boss, "_chargeSpeed", 34f);
            EditorSerialization.SetFloat(boss, "_chargeSeconds", 1.6f);
            EditorSerialization.SetFloat(boss, "_hullDamage", 25f);
            EditorSerialization.SetFloat(boss, "_crewDamage", 18f);
            EditorSerialization.SetFloat(boss, "_contactRadius", 5f);
            EditorSerialization.SetFloat(boss, "_knockback", 12f);
            EditorSerialization.SetFloat(boss, "_secondsBetweenCharges", 5f);
            EditorSerialization.SetFloat(boss, "_diveSeconds", 1.2f);

            go.SetActive(false);
            return boss;
        }

        /// <summary>
        /// Le vaisseau fantôme : une coque blafarde qui se range bord à bord et déverse ses
        /// spectres. Il se coule au canon pendant que le pont se tient à la lame.
        /// </summary>
        private static PirateBoss BuildGhostShip(Vector3 finish, GameObject boarderTemplate)
        {
            GameObject go = EnsurePrimitive("GhostShip", PrimitiveType.Cube, finish + new Vector3(-16f, 0.5f, 6f));
            go.transform.localScale = new Vector3(6f, 2.5f, 16f);
            MaterialBuilder.Paint(go, "GhostShip", Palette.GhostShip);

            EnsureComponent<EnemyTelegraph>(go);
            EditorSerialization.SetFloat(EnsureComponent<EnemyHealth>(go), "_maxHealth", 320f);

            GhostShipBoss boss = EnsureComponent<GhostShipBoss>(go);
            EditorSerialization.SetReference(boss, "_boarderTemplate", boarderTemplate);
            EditorSerialization.SetFloat(boss, "_standoff", 9f);
            EditorSerialization.SetFloat(boss, "_speed", 16f);
            EditorSerialization.SetFloat(boss, "_secondsBetweenWaves", 4f);
            EditorSerialization.SetInt(boss, "_perWave", 3);
            EditorSerialization.SetInt(boss, "_maxAlive", 8);
            EditorSerialization.SetFloat(boss, "_boarderHealth", 1f);
            EditorSerialization.SetFloat(boss, "_deckHeight", 2.2f);

            go.SetActive(false);
            return boss;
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
            GameObject ground = Find(SceneBuilder.GroundObjectName);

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
            GameObject existing = Find(name);
            return existing != null ? existing : new GameObject(name);
        }

        /// <summary>Chasse à l'alien : une seule cible, qui s'endurcit contre l'arme qui la frappe.</summary>
        // --- Le parcours du niveau alien, d'une salle à l'autre le long de l'axe z ---

        /// <summary>Demi-côté de l'antichambre, où l'équipe apparaît et s'arme.</summary>
        private const float AlienLobbyHalf = 9f;

        /// <summary>Demi-côté des deux grandes salles.</summary>
        private const float AlienArenaHalf = 22f;

        /// <summary>
        /// Hauteur sous plafond. Au-dessus du bond de l'alien, qui s'élève de six unités depuis un
        /// corps déjà haut d'une et demie : un plafond plus bas le ferait passer au travers.
        /// </summary>
        private const float AlienWallHeight = 9f;

        /// <summary>Largeur des ouvertures entre deux lieux. Assez large pour passer à quatre.</summary>
        private const float AlienDoorWidth = 5f;

        /// <summary>Z du mur qui sépare l'antichambre de la première salle.</summary>
        private const float AlienLobbyFront = AlienLobbyHalf;

        /// <summary>Z du mur d'entrée de la première salle.</summary>
        private const float AlienArenaBack = 14f;

        /// <summary>Z du mur du fond de la première salle, celui que la fuite ouvre.</summary>
        private const float AlienArenaFront = AlienArenaBack + AlienArenaHalf * 2f;

        /// <summary>Z du bord sud du dédale.</summary>
        private const float AlienMazeBack = AlienArenaFront + 4f;

        /// <summary>Côté d'une case du dédale, et nombre de cases par côté.</summary>
        private const float AlienMazeCell = 6f;

        private const int AlienMazeSide = 7;

        private const float AlienMazeFront = AlienMazeBack + AlienMazeCell * AlienMazeSide;

        /// <summary>X de l'entrée du dédale : le centre de sa première case.</summary>
        private const float AlienMazeEntranceX = -AlienMazeCell * AlienMazeSide * 0.5f + AlienMazeCell * 0.5f;

        /// <summary>X de la sortie du dédale : le centre de sa dernière case, à l'opposé.</summary>
        private const float AlienMazeExitX = -AlienMazeEntranceX;

        /// <summary>Z du mur d'entrée de la salle du fond.</summary>
        private const float AlienFinalBack = AlienMazeFront + 4f;

        private const float AlienFinalCenter = AlienFinalBack + AlienArenaHalf;

        private static void BuildAlien()
        {
            GameObject root = EnsureRoot();
            AlienLevelController controller = EnsureComponent<AlienLevelController>(root);

            BuildAlienRooms(controller);

            GameObject go = EnsurePrimitive("Alien", PrimitiveType.Capsule, new Vector3(0f, 1.5f, AlienArenaBack + AlienArenaHalf + 8f));
            go.transform.localScale = new Vector3(1.5f, 1.5f, 1.5f);
            MaterialBuilder.Paint(go, "Alien", Palette.Alien);

            EnsureComponent<EnemyTelegraph>(go);

            AdaptiveAlien alien = EnsureComponent<AdaptiveAlien>(go);
            EditorSerialization.SetFloat(alien, "_maxHealth", 400f);

            // Trois points de résistance par coup, plafonnés à soixante pour cent : une vingtaine
            // de coups de la même arme suffisent à plafonner, et les dégâts fondent alors assez
            // pour qu'on le voie sans lire l'ATH. Un point par coup et un tiers de plafond — ce
            // qu'il portait — demandaient une trentaine de coups d'affilée pour retirer un dégât
            // sur trois : l'adaptation existait, mais aucun combat ne durait assez pour la sentir.
            EditorSerialization.SetFloat(alien, "_adaptationPerHit", 0.03f);
            EditorSerialization.SetFloat(alien, "_maxResistance", 0.6f);

            AlienBossPattern pattern = EnsureComponent<AlienBossPattern>(go);
            EditorSerialization.SetFloat(pattern, "_moveSpeed", 3.5f);

            // Chaque coup s'annonce avant de partir : ces délais sont ce qui le rend évitable.
            // Les raccourcir ne rend pas l'alien plus dur, seulement plus injuste.
            EditorSerialization.SetFloat(pattern, "_meleeTelegraphSeconds", 0.7f);
            EditorSerialization.SetFloat(pattern, "_meleeDamage", 18f);
            EditorSerialization.SetFloat(pattern, "_meleeRange", 4f);
            EditorSerialization.SetFloat(pattern, "_secondsBetweenMelee", 3f);

            // La durée du bond n'est plus un chiffre mais deux — la montée et la chute — et elles
            // sont réglées plus bas. Le montage écrivait encore l'ancien, qui n'existe plus.
            EditorSerialization.SetFloat(pattern, "_leapTelegraphSeconds", 1.1f);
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

            // L'ouverture qu'il laissait après chaque coup n'existe plus : il reprend sa traque
            // sur-le-champ, et le moment de le frapper se trouve désormais dans le délai de réemploi
            // de ses capacités. Le montage réglait encore un temps de récupération disparu.

            // Le bond monte d'abord et ne choisit qu'ensuite : c'est le temps de la montée qui
            // laisse à l'équipe de quoi se disperser, et celui de la chute qui punit ceux qui sont
            // restés groupés.
            EditorSerialization.SetFloat(pattern, "_leapRiseSeconds", 0.75f);
            EditorSerialization.SetFloat(pattern, "_leapDiveSeconds", 0.45f);
            EditorSerialization.SetFloat(pattern, "_leapKnockback", 14f);

            // L'onde part du sol et non du milieu du corps : l'alien mesure une capsule et demie,
            // et son centre est à un mètre et demi au-dessus de ses pieds.
            EditorSerialization.SetReference(
                pattern,
                "_shockwave",
                VfxBuilder.BuildShockwave(go.transform, -0.95f, 5.5f));

            EditorSerialization.SetReference(controller, "_alien", alien);
            EditorSerialization.SetReference(controller, "_pattern", pattern);
            EditorSerialization.SetFloat(controller, "_huntStartsAtRatio", 0.6f);

            UiBuilder.BuildAlienHud(alien, pattern, "ALIEN");
        }

        /// <summary>
        /// Le parcours : une antichambre, une première salle, le dédale, une salle du fond.
        ///
        /// Les quatre lieux se suivent en ligne et communiquent par des ouvertures percées dans
        /// leurs murs. C'est ce qui permet au niveau de se traverser à pied : l'équipe entre où elle
        /// veut bien entrer, et la seule chose que le contrôleur ait à faire au changement de temps
        /// est de retirer la cloison du dédale.
        ///
        /// L'antichambre porte l'armurerie. Elle est là et pas ailleurs parce que c'est le seul
        /// niveau où le choix de l'arme se paie : l'alien s'endurcit contre ce qui le frappe, et
        /// s'être trompé d'arme se découvre trop tard pour retourner au hub.
        /// </summary>
        private static void BuildAlienRooms(AlienLevelController controller)
        {
            GameObject rooms = FindOrCreate("Rooms");
            rooms.transform.position = Vector3.zero;

            // Un sol unique sous les quatre lieux, débordant de trois mètres pour qu'aucune
            // jointure ne laisse voir le vide. Le dédale n'en pose donc pas : deux planchers à la
            // même hauteur se disputeraient chaque pixel.
            float floorFrom = -AlienLobbyHalf - 3f;
            float floorTo = AlienFinalBack + AlienArenaHalf * 2f + 3f;

            // Le plan primitif mesure dix unités : son échelle vaut le dixième de la longueur voulue.
            StretchGround(
                new Vector3(0f, 0f, (floorFrom + floorTo) * 0.5f),
                new Vector3(5.5f, 1f, (floorTo - floorFrom) * 0.1f));

            BuildAlienLobby(rooms.transform);

            // Première salle : ouverte sur l'antichambre, fermée au fond jusqu'à la fuite.
            BuildAlienRoomWalls(rooms.transform, "Arena", AlienArenaBack, AlienArenaFront, AlienArenaHalf, 0f, AlienMazeEntranceX);

            GameObject door = BuildBlock(
                rooms.transform,
                "MazeDoor",
                new Vector3(AlienMazeEntranceX, AlienWallHeight * 0.5f, AlienArenaFront),
                new Vector3(AlienDoorWidth, AlienWallHeight, 1f),
                "AlienDoor",
                Palette.AlienDoor);

            // Couloirs : les quelques mètres entre deux lieux, murés de part et d'autre.
            BuildAlienCorridor(rooms.transform, "CorridorLobby", 0f, AlienLobbyFront, AlienArenaBack);
            BuildAlienCorridor(rooms.transform, "CorridorMaze", AlienMazeEntranceX, AlienArenaFront, AlienMazeBack);
            BuildAlienCorridor(rooms.transform, "CorridorFinal", AlienMazeExitX, AlienMazeFront, AlienFinalBack);

            // Salle du fond : ouverte sur la sortie du dédale, close au-delà.
            BuildAlienRoomWalls(rooms.transform, "Final", AlienFinalBack, AlienFinalBack + AlienArenaHalf * 2f, AlienArenaHalf, AlienMazeExitX, float.NaN);

            GameObject arena = FindOrCreate("FinalAnchor");
            arena.transform.SetParent(rooms.transform, true);
            arena.transform.position = new Vector3(0f, 0f, AlienFinalCenter);

            EditorSerialization.SetReference(controller, "_arena", arena.transform);
            EditorSerialization.SetReference(controller, "_mazeDoor", door);
            EditorSerialization.SetReference(controller, "_maze", BuildAlienMaze(rooms.transform));
        }

        /// <summary>
        /// L'antichambre : une petite salle close, un râtelier d'armes, et une ouverture au fond.
        /// Petite à dessein — on doit y voir tout de suite qu'il n'y a qu'une chose à y faire.
        /// </summary>
        private static void BuildAlienLobby(Transform parent)
        {
            BuildAlienRoomWalls(parent, "Lobby", -AlienLobbyHalf, AlienLobbyFront, AlienLobbyHalf, float.NaN, 0f);

            // Le râtelier contre le mur de gauche, à l'écart du point d'apparition : posé dessus,
            // il ouvrirait son panneau à l'instant où l'équipe arrive.
            SceneBuilder.BuildStation(
                "AlienArmoryRack",
                new Vector3(-5f, 1f, -2f),
                new Vector3(0.5f, 2f, 4f),
                UiBuilder.BuildLevelArmory(),
                Palette.ArmoryRack);
        }

        /// <summary>
        /// Monte les quatre murs d'une salle rectangulaire, avec au plus une ouverture dans le mur
        /// d'entrée et une dans celui du fond. Une ouverture demandée à <c>NaN</c> n'en perce
        /// aucune : c'est ainsi que se ferment les deux bouts du parcours.
        /// </summary>
        private static void BuildAlienRoomWalls(Transform parent, string name, float backZ, float frontZ, float half, float backGapX, float frontGapX)
        {
            float centerZ = (backZ + frontZ) * 0.5f;
            float length = frontZ - backZ;
            float wallY = AlienWallHeight * 0.5f;

            BuildBlock(parent, $"{name}WallLeft", new Vector3(-half, wallY, centerZ), new Vector3(1f, AlienWallHeight, length), "AlienWall", Palette.AlienWall);
            BuildBlock(parent, $"{name}WallRight", new Vector3(half, wallY, centerZ), new Vector3(1f, AlienWallHeight, length), "AlienWall", Palette.AlienWall);
            BuildBlock(parent, $"{name}Ceiling", new Vector3(0f, AlienWallHeight, centerZ), new Vector3(half * 2f, 0.6f, length), "AlienWall", Palette.AlienWall);

            BuildAlienPiercedWall(parent, $"{name}WallBack", backZ, half, backGapX);
            BuildAlienPiercedWall(parent, $"{name}WallFront", frontZ, half, frontGapX);
        }

        /// <summary>
        /// Un mur percé d'une ouverture, monté en deux jambages. En deux morceaux plutôt qu'en un
        /// mur troué : le montage n'a que des cubes, et un cube ne se perce pas.
        /// </summary>
        private static void BuildAlienPiercedWall(Transform parent, string name, float z, float half, float gapX)
        {
            float wallY = AlienWallHeight * 0.5f;

            if (float.IsNaN(gapX))
            {
                BuildBlock(parent, name, new Vector3(0f, wallY, z), new Vector3(half * 2f, AlienWallHeight, 1f), "AlienWall", Palette.AlienWall);
                return;
            }

            float leftEdge = gapX - AlienDoorWidth * 0.5f;
            float rightEdge = gapX + AlienDoorWidth * 0.5f;

            float leftWidth = leftEdge + half;
            float rightWidth = half - rightEdge;

            if (leftWidth > 0.1f)
            {
                BuildBlock(parent, $"{name}Left", new Vector3(-half + leftWidth * 0.5f, wallY, z), new Vector3(leftWidth, AlienWallHeight, 1f), "AlienWall", Palette.AlienWall);
            }

            if (rightWidth > 0.1f)
            {
                BuildBlock(parent, $"{name}Right", new Vector3(rightEdge + rightWidth * 0.5f, wallY, z), new Vector3(rightWidth, AlienWallHeight, 1f), "AlienWall", Palette.AlienWall);
            }
        }

        /// <summary>Le boyau entre deux lieux : deux parois et un plafond, sur quelques mètres.</summary>
        private static void BuildAlienCorridor(Transform parent, string name, float x, float fromZ, float toZ)
        {
            float centerZ = (fromZ + toZ) * 0.5f;
            float length = toZ - fromZ;
            float wallY = AlienWallHeight * 0.5f;
            float side = AlienDoorWidth * 0.5f + 0.5f;

            BuildBlock(parent, $"{name}Left", new Vector3(x - side, wallY, centerZ), new Vector3(1f, AlienWallHeight, length), "AlienWall", Palette.AlienWall);
            BuildBlock(parent, $"{name}Right", new Vector3(x + side, wallY, centerZ), new Vector3(1f, AlienWallHeight, length), "AlienWall", Palette.AlienWall);
            BuildBlock(parent, $"{name}Ceiling", new Vector3(x, AlienWallHeight, centerZ), new Vector3(AlienDoorWidth + 2f, 0.6f, length), "AlienWall", Palette.AlienWall);
        }

        /// <summary>
        /// Le dédale de la chasse : un point d'ancrage vide, à l'écart de l'arène.
        ///
        /// Vide au montage, et c'est voulu : ses murs sont creusés au moment où la chasse s'ouvre,
        /// autrement l'équipe apprendrait le plan à la première visite. Ce qui est monté ici, ce
        /// sont son emplacement et les deux matériaux qu'il emploiera — le reste n'existe qu'en jeu.
        ///
        /// À l'écart et non par-dessus l'arène : les deux lieux doivent pouvoir coexister le temps
        /// d'une bascule, et un dédale creusé autour du point de combat enfermerait les joueurs qui
        /// s'y trouvent encore.
        /// </summary>
        private static AlienMaze BuildAlienMaze(Transform parent)
        {
            GameObject maze = FindOrCreate("AlienMaze");
            maze.transform.SetParent(parent, true);

            // Posé par son coin, entre la première salle et celle du fond : son entrée tombe alors
            // en face du couloir qui l'y amène, et sa sortie en face de celui qui en repart.
            maze.transform.position = new Vector3(-AlienMazeCell * AlienMazeSide * 0.5f, 0f, AlienMazeBack);
            maze.transform.rotation = Quaternion.identity;

            AlienMaze component = EnsureComponent<AlienMaze>(maze);
            EditorSerialization.SetInt(component, "_columns", AlienMazeSide);
            EditorSerialization.SetInt(component, "_rows", AlienMazeSide);
            EditorSerialization.SetFloat(component, "_cellSize", AlienMazeCell);
            EditorSerialization.SetFloat(component, "_wallHeight", AlienWallHeight);

            // Le sol du niveau passe déjà sous le dédale : un second plancher à la même hauteur
            // ferait scintiller chaque pas.
            EditorSerialization.SetBool(component, "_buildFloor", false);
            EditorSerialization.SetFloat(component, "_wallThickness", 0.6f);
            EditorSerialization.SetFloat(component, "_exitReach", 3f);

            // Les matériaux sont affectés maintenant : le dédale est bâti en jeu, où l'on ne
            // dispose plus du constructeur de matériaux, qui ne vit que dans l'éditeur.
            EditorSerialization.SetReference(component, "_wallMaterial", MaterialBuilder.Get("CaveWall", Palette.CaveWall));
            EditorSerialization.SetReference(component, "_floorMaterial", MaterialBuilder.Get("CaveFloor", Palette.CaveFloor));

            return component;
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

            // Chaque coup s'annonce avant de partir : ces deux délais sont ce qui rend une salle
            // jouable autrement qu'en reculant. Les raccourcir ne rend pas les pièces plus dures,
            // seulement plus injustes.
            //
            // L'ouverture qu'elles laissaient après leur coup a disparu du composant, mais pas du
            // montage, qui réglait encore un temps de récupération que plus personne ne lisait.
            EditorSerialization.SetFloat(piece, "_telegraphSeconds", 0.5f);
            EditorSerialization.SetFloat(piece, "_abilityTelegraphSeconds", 0.7f);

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
            GameObject root = Find(LevelRootName);
            return root != null ? root : new GameObject(LevelRootName);
        }

        /// <summary>
        /// Rend l'objet du nom demandé, en le créant à partir d'une primitive s'il manque.
        /// Un objet déjà présent est repositionné plutôt que dupliqué, pour que relancer le montage
        /// ne remplisse pas la scène de copies.
        /// </summary>
        private static GameObject EnsurePrimitive(string name, PrimitiveType type, Vector3 position)
        {
            GameObject go = Find(name);

            if (go == null)
            {
                go = GameObject.CreatePrimitive(type);
                go.name = name;
            }

            go.transform.position = position;
            return go;
        }

        /// <summary>
        /// Retrouve un objet de la scène par son nom, éteint ou non.
        ///
        /// <see cref="GameObject.Find"/> ne voit que ce qui est allumé, et le montage éteint
        /// beaucoup : les trois gardiens de l'arrivée, les modèles de boulet et de pirate, la
        /// cloison du dédale. Relancé, il ne les retrouvait pas et en posait une seconde copie —
        /// puis une troisième. Une scène remontée trois fois portait trois krakens, dont deux
        /// invisibles jusqu'au moment où le tirage en réveillait un.
        /// </summary>
        private static GameObject Find(string name)
        {
            foreach (GameObject go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (go.name != name || !go.scene.IsValid())
                {
                    // Les objets de prefab ouverts ailleurs et les assets ne sont pas de la scène :
                    // sans ce garde, un modèle de prefab du même nom serait pris pour l'objet cherché.
                    continue;
                }

                // Ce qui vit dans une interface n'est jamais un objet du décor. Le repère de la
                // charrette sur le bandeau de route s'appelait « Cart » comme la charrette
                // elle-même : au second montage, le décor a retrouvé le repère avant l'attelage, et
                // lui a posé le pilote, la structure et l'échelle du plateau. La charrette du monde
                // n'avançait plus, les assaillants naissaient à des postes accrochés au bandeau, et
                // la route en haut de l'écran avait disparu sous un cube de six unités de large.
                if (go.GetComponent<RectTransform>() != null)
                {
                    continue;
                }

                return go;
            }

            return null;
        }

        /// <summary>
        /// Retire de la scène un objet posé par un montage antérieur. Sans cela, un objet renommé
        /// laisserait son ancien exemplaire en place, toujours actif et toujours compté.
        /// </summary>
        private static void DestroyByName(string name)
        {
            GameObject go = Find(name);

            if (go != null)
            {
                Object.DestroyImmediate(go);
            }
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
