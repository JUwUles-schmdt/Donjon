using System.Collections.Generic;
using Donjon.Core.Economy;
using Donjon.Core.Net;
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

            List<CaveRoom> rooms = BuildCave();

            // Le minuteur se déduit du tirage et n'est plus un chiffre écrit une fois pour toutes.
            // La cave fait maintenant cinq à neuf salles : deux minutes suffisaient largement à
            // cinq taches dans une pièce, elles ne suffiraient pas à en traverser neuf, et le
            // niveau se serait mis à échouer tout seul selon ce que le hasard avait creusé.
            EditorSerialization.SetFloat(controller, "_timeLimitSeconds", CleaningSeconds(rooms.Count));

            // Rechargé après l'ouverture de la scène, jamais avant : voir CatalogBuilder.Load.
            WeaponDefinition broom = CatalogBuilder.Load<WeaponDefinition>(CatalogBuilder.BroomPath);
            LevelLoadout loadout = EnsureComponent<LevelLoadout>(root);
            EditorSerialization.SetReference(loadout, "_weapon", broom);

            // Les taches des montages antérieurs s'en vont, sous leurs deux noms successifs. Elles
            // ne sont plus du décor mais des objets que l'hôte fait naître : laissées là, elles se
            // simuleraient sur chaque machine, cohabiteraient avec celles qu'on pose et le niveau
            // ne finirait jamais.
            for (int i = 1; i <= 8; i++)
            {
                DestroyByName($"DustPile{i}");
                DestroyByName($"DustStain{i}");
            }

            GameObject spotRoot = FindOrCreate("DustSpots");
            spotRoot.transform.SetParent(root.transform, false);

            // Les repères d'un montage antérieur s'en vont tous : leur nombre suit le tirage des
            // salles, et ceux d'une cave plus grande resteraient en l'air au milieu de la pierre.
            ClearChildren(spotRoot.transform);

            List<Transform> dust = new List<Transform>();
            List<Transform> webs = new List<Transform>();

            for (int i = 0; i < rooms.Count; i++)
            {
                CaveRoom room = rooms[i];

                // La saleté est répartie salle par salle plutôt que semée dans la première : une
                // cave qui s'est étendue demande alors d'aller voir dans les autres pièces, ce qui
                // est la seule chose que ces salles supplémentaires peuvent demander.
                for (int d = 0; d < room.Floor.Length; d++)
                {
                    Transform post = FindOrCreateChild(spotRoot.transform, $"DustSpot{i}_{d}").transform;
                    post.position = room.Center + room.Floor[d] + Vector3.up * (DustStainThickness * 0.5f);
                    dust.Add(post);
                }

                for (int w = 0; w < room.Ceiling.Length; w++)
                {
                    Transform post = FindOrCreateChild(spotRoot.transform, $"WebSpot{i}_{w}").transform;
                    post.position = room.Center + room.Ceiling[w] + Vector3.up * EnemyPrefabBuilder.CobwebHeight;

                    // Chacune de biais, et pas du même angle : une toile est une dalle carrée, et
                    // trois dalles alignées sur les murs se lisent comme du décor bâti plutôt que
                    // comme de la saleté. L'angle suit le rang de la toile dans sa salle — il ne
                    // demande aucun tirage, seulement de ne pas se répéter.
                    post.rotation = Quaternion.Euler(0f, 25f + w * 37f, 0f);
                    webs.Add(post);
                }
            }

            // Les prefabs ne sont chargés qu'ici, la scène du niveau étant ouverte depuis longtemps :
            // chargés avant elle, ils deviendraient des références mortes qui s'écriraient « None »
            // sans erreur, et le château serait propre sans que rien ne le dise.
            EditorSerialization.SetReference(controller, "_pilePrefab", EnemyPrefabBuilder.Load(EnemyPrefabBuilder.DustPileName));
            EditorSerialization.SetReference(controller, "_webPrefab", EnemyPrefabBuilder.Load(EnemyPrefabBuilder.CobwebName));
            EditorSerialization.SetArray(controller, "_spots", dust.ToArray());
            EditorSerialization.SetArray(controller, "_webSpots", webs.ToArray());
        }

        /// <summary>
        /// Le temps accordé pour nettoyer une cave d'un nombre de salles donné.
        ///
        /// Une part fixe pour trouver ses marques, et une part par salle. Le chiffre par salle est
        /// tenu de couvrir trois choses et non une seule : les coups de balai eux-mêmes — cinq
        /// taches à trois coups, trois toiles à cinq, soit une quinzaine de secondes —, le tour de
        /// la salle qu'il faut faire pour les trouver, et le retour qu'on s'impose presque toujours
        /// pour la dernière, celle qu'on a manquée au plafond.
        ///
        /// Le compte est large à dessein. Le minuteur de ce niveau n'est pas ce qui le rend
        /// intéressant : il est là pour que traîner coûte quelque chose, pas pour que finir soit une
        /// course. Un joueur qui cherche vraiment doit finir en cinq à dix minutes selon ce que le
        /// hasard a creusé, et arriver au bout sans avoir jamais regardé la pendule.
        /// </summary>
        private static float CleaningSeconds(int rooms)
        {
            // Une salle demande environ cinquante-cinq secondes à qui la fait proprement : trente de
            // marche à cinq unités par seconde, quinze de balai, dix à chercher au plafond. Soixante-
            // dix laissent donc de quoi se tromper de porte une fois par salle, ce qui arrive.
            return 90f + 70f * rooms;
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

        /// <summary>Épaisseur d'un mur de cave. Le dedans de la salle s'arrête donc à sa moitié.</summary>
        private const float CaveWallThickness = 1f;

        /// <summary>
        /// Ce qu'on laisse entre un meuble haut et le mur qu'il longe.
        ///
        /// Le joueur fait une unité de large : deux largeurs, c'est de quoi se faufiler sans se
        /// battre contre le décor, et assez peu pour que le passage derrière reste quelque chose
        /// qu'on découvre plutôt qu'un couloir de plus.
        ///
        /// Cet écart n'est pas un réglage d'apparence. Un meuble qui monte jusqu'au plafond et
        /// touche presque le mur ferme le passage percé au milieu de celui-ci — et une salle
        /// qu'on ne peut plus atteindre garde ses taches, donc le ménage ne se finit jamais.
        /// </summary>
        private const float CaveSqueeze = 2.2f;

        /// <summary>Chance qu'un côté de la première salle ouvre sur une autre.</summary>
        private const float CaveRoomChance = 0.35f;

        /// <summary>Ce que chaque salle de plus retire à cette chance. Le creusement s'éteint de lui-même.</summary>
        private const float CaveRoomFalloff = 0.05f;

        /// <summary>
        /// Nombre de salles en dessous duquel le creusement ne s'arrête pas, quoi que disent les
        /// tirages.
        ///
        /// C'est ce plancher qui fait du ménage un niveau et non une corvée d'une minute. Sans lui,
        /// la première salle échouait ses quatre tirages une visite sur cinq et la cave entière
        /// tenait dans une pièce : on la nettoyait avant d'avoir compris qu'il pouvait y en avoir
        /// d'autres. Une chance ne garantit rien, et ce qui doit être garanti se garantit.
        /// </summary>
        private const int CaveRoomMinimum = 5;

        /// <summary>Nombre de salles au-delà duquel on arrête, quoi que disent les tirages.</summary>
        private const int CaveRoomLimit = 9;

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
        private static List<CaveRoom> BuildCave()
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
            List<CaveRoom> plan = new List<CaveRoom>(cells.Count);

            for (int i = 0; i < cells.Count; i++)
            {
                Vector2Int cell = cells[i];
                Vector3 center = CaveRoomCenter(cell, span);

                BuildCaveBlock(cave.transform, $"Ceiling{i}", center + Vector3.up * CaveHeight, new Vector3(span, 0.6f, span));

                // L'agencement se tire salle par salle, et la première ne fait pas exception : ce
                // qu'on voit en entrant doit déjà pouvoir varier d'une visite à l'autre, sans quoi
                // le niveau donnerait toujours la même première impression.
                plan.Add(BuildCaveRoom(cave.transform, i, center, (CaveLayout)Random.Range(0, CaveLayoutCount)));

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

            return plan;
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

            DigToMinimum(rooms, taken);
            return rooms;
        }

        /// <summary>
        /// Poursuit le creusement jusqu'au plancher quand les tirages se sont éteints trop tôt.
        ///
        /// Les salles forcées sont accrochées à une salle déjà creusée, tirée au sort parmi toutes :
        /// la cave garde ainsi la forme irrégulière que lui donnent les tirages, au lieu de se
        /// terminer par un couloir droit qui trahirait à l'œil ce qui est venu du hasard et ce qui a
        /// été ajouté après coup.
        /// </summary>
        private static void DigToMinimum(List<Vector2Int> rooms, HashSet<Vector2Int> taken)
        {
            // Une borne sur les essais, et non sur le résultat : le plancher est bien plus bas que
            // ce qu'une grille libre peut porter, mais un tirage qui tomberait sans cesse sur une
            // salle enclavée ferait tourner cette boucle sans fin.
            int attempts = rooms.Count * 64 + 256;

            while (rooms.Count < CaveRoomMinimum && attempts-- > 0)
            {
                Vector2Int from = rooms[Random.Range(0, rooms.Count)];
                Vector2Int step = s_caveDirections[Random.Range(0, s_caveDirections.Length)];
                Vector2Int next = from + step;

                if (taken.Add(next))
                {
                    rooms.Add(next);
                }
            }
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
                Mathf.Abs(outward.x) * CaveWallThickness + Mathf.Abs(along.x) * span,
                CaveHeight,
                Mathf.Abs(outward.z) * CaveWallThickness + Mathf.Abs(along.z) * span);

            if (!open)
            {
                BuildCaveBlock(parent, name, middle, thickness);
                return;
            }

            // Le passage est laissé au milieu : deux tronçons de part et d'autre, chacun de la
            // moitié de ce qui reste.
            float side = (span - CaveDoorWidth) * 0.5f;

            Vector3 piece = new Vector3(
                Mathf.Abs(outward.x) * CaveWallThickness + Mathf.Abs(along.x) * side,
                CaveHeight,
                Mathf.Abs(outward.z) * CaveWallThickness + Mathf.Abs(along.z) * side);

            float offset = (span - side) * 0.5f;

            BuildCaveBlock(parent, $"{name}A", middle + along * offset, piece);
            BuildCaveBlock(parent, $"{name}B", middle - along * offset, piece);
        }

        /// <summary>
        /// Ce qu'une salle de cave contient : son centre, et les endroits libres qu'elle offre.
        ///
        /// Les emplacements sont rendus par l'agencement qui vient d'être bâti, et non calculés
        /// après coup depuis un semis commun. C'est ce qui garantit qu'aucune tache ne se retrouve
        /// à l'intérieur d'un pilier, et aucune toile au-dessus du bassin d'une citerne, où l'on ne
        /// pourrait ni la voir ni l'atteindre — et où le niveau deviendrait impossible à terminer.
        ///
        /// Ils ne disent pas « où va la saleté » mais « où le sol est libre » : la cave aux rats se
        /// sert des mêmes points pour y creuser ses terriers. Un terrier ouvert dans un pilier
        /// lâcherait une bête enfermée dans la pierre, qui ne détalerait jamais et qu'on ne pourrait
        /// pas attraper.
        /// </summary>
        private readonly struct CaveRoom
        {
            public CaveRoom(Vector3 center, Vector3[] floor, Vector3[] ceiling)
            {
                Center = center;
                Floor = floor;
                Ceiling = ceiling;
            }

            public Vector3 Center { get; }

            /// <summary>Écarts au centre où le sol est dégagé, et où l'on peut se tenir.</summary>
            public Vector3[] Floor { get; }

            /// <summary>
            /// Écarts au centre où le plafond est accessible depuis le sol. Leur hauteur est
            /// ajoutée à la pose : ce sont des points au sol, pas des points en l'air.
            /// </summary>
            public Vector3[] Ceiling { get; }
        }

        /// <summary>Les agencements possibles d'une salle de cave, tirés au sort à chaque montage.</summary>
        private enum CaveLayout
        {
            /// <summary>Quatre gros piliers décalés du centre. L'agencement d'origine de la cave.</summary>
            Piliers = 0,

            /// <summary>Deux rangées de colonnes formant une allée centrale.</summary>
            Colonnade = 1,

            /// <summary>Une réserve : des caisses basses et deux étagères contre les côtés.</summary>
            Reserve = 2,

            /// <summary>Une citerne : un bassin de pierre au milieu, qu'on ne traverse pas.</summary>
            Citerne = 3
        }

        /// <summary>Nombre d'agencements. Sert au tirage, et ne se déduit pas de l'énumération sans réflexion.</summary>
        private const int CaveLayoutCount = 4;

        /// <summary>
        /// Bâtit l'agencement d'une salle et rend les emplacements de saleté qui vont avec.
        ///
        /// Quatre agencements plutôt qu'un, parce que la cave a désormais cinq à neuf salles là où
        /// elle en avait une ou deux. Répétée neuf fois, la salle aux quatre piliers cessait d'être
        /// un lieu pour devenir un motif : on la traversait sans la regarder, on savait où étaient
        /// les taches avant d'entrer, et les huit salles supplémentaires n'ajoutaient que de la
        /// marche. Ce qu'un agencement change n'est pas la difficulté mais la lecture — on doit
        /// avoir à regarder chaque salle pour savoir où chercher.
        ///
        /// L'éclairage ne dépend pas de l'agencement et vient après lui, aux quatre mêmes endroits.
        /// C'est délibéré : accrocher les torches aux piliers, comme le faisait la salle d'origine,
        /// aurait fait d'une salle sans pilier une salle noire — et ce genre de trou ne se voit
        /// qu'en jouant, au montage suivant, dans une salle sur quatre.
        /// </summary>
        private static CaveRoom BuildCaveRoom(Transform parent, int room, Vector3 center, CaveLayout layout)
        {
            BuildCaveTorches(parent, room, center);

            switch (layout)
            {
                case CaveLayout.Colonnade:
                    return BuildColonnade(parent, room, center);

                case CaveLayout.Reserve:
                    return BuildReserve(parent, room, center);

                case CaveLayout.Citerne:
                    return BuildCistern(parent, room, center);

                default:
                    return BuildPillarRoom(parent, room, center);
            }
        }

        /// <summary>
        /// Les quatre torches d'une salle, aux mêmes écarts quel que soit son agencement : sous un
        /// plafond, la lumière directionnelle de la scène ne descend plus jusqu'au sol, et une cave
        /// sans torche est une cave noire.
        /// </summary>
        private static void BuildCaveTorches(Transform parent, int room, Vector3 center)
        {
            Vector3[] corners =
            {
                new Vector3(-8.5f, 0f, 8.5f),
                new Vector3(8.5f, 0f, 8.5f),
                new Vector3(8.5f, 0f, -8.5f),
                new Vector3(-8.5f, 0f, -8.5f)
            };

            for (int i = 0; i < corners.Length; i++)
            {
                BuildTorch(parent, $"Torch{room}_{i + 1}", center + corners[i] + Vector3.up * (CaveHeight * 0.62f));
            }
        }

        /// <summary>
        /// Quatre gros piliers décalés du centre : ils coupent la vue sans jamais enfermer, et ce
        /// sont eux qui obligent à faire le tour de la salle pour la vider.
        /// </summary>
        private static CaveRoom BuildPillarRoom(Transform parent, int room, Vector3 center)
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
                BuildCaveBlock(
                    parent,
                    $"Pillar{room}_{i + 1}",
                    center + pillars[i] + Vector3.up * (CaveHeight * 0.5f),
                    new Vector3(1.6f, CaveHeight, 1.6f));
            }

            // Les taches se cachent derrière les piliers, jamais dedans : c'est ce qui fait qu'on
            // en manque une en traversant, et qu'il faut faire le tour.
            Vector3[] floor =
            {
                new Vector3(-12f, 0f, 11f),
                new Vector3(2f, 0f, 13f),
                new Vector3(12f, 0f, 1f),
                new Vector3(-2f, 0f, -3f),
                new Vector3(10f, 0f, -12f)
            };

            Vector3[] webs =
            {
                new Vector3(-11f, 0f, -10f),
                new Vector3(11f, 0f, 10f),
                new Vector3(0f, 0f, 0f)
            };

            return new CaveRoom(center, floor, webs);
        }

        /// <summary>
        /// Une colonnade : deux rangées de colonnes qui laissent une allée au milieu.
        ///
        /// C'est l'agencement le plus trompeur des quatre, et c'est sa raison d'être. L'allée
        /// traverse la salle de part en part, si bien qu'on la parcourt d'un bout à l'autre sans
        /// rien voir de ce qui se trouve derrière les rangées — la salle a l'air propre alors que
        /// tout ce qu'il y a à faire est sur les côtés.
        /// </summary>
        private static CaveRoom BuildColonnade(Transform parent, int room, Vector3 center)
        {
            float[] rows = { -5.5f, 5.5f };
            float[] steps = { -9f, -3f, 3f, 9f };
            int index = 0;

            foreach (float x in rows)
            {
                foreach (float z in steps)
                {
                    BuildCaveBlock(
                        parent,
                        $"Column{room}_{++index}",
                        center + new Vector3(x, CaveHeight * 0.5f, z),
                        new Vector3(1.2f, CaveHeight, 1.2f));
                }
            }

            Vector3[] floor =
            {
                new Vector3(-11f, 0f, 10f),
                new Vector3(-11f, 0f, -2f),
                new Vector3(11f, 0f, 10f),
                new Vector3(11f, 0f, -6f),
                new Vector3(0f, 0f, -13f)
            };

            // Deux toiles au-dessus de l'allée, qu'on parcourt sans lever les yeux, et une dans un
            // angle où l'on ne va que si l'on cherche.
            Vector3[] webs =
            {
                new Vector3(0f, 0f, 6f),
                new Vector3(0f, 0f, -6f),
                new Vector3(-12f, 0f, 12f)
            };

            return new CaveRoom(center, floor, webs);
        }

        /// <summary>
        /// Une réserve : des caisses basses et deux étagères contre les côtés.
        ///
        /// Ses obstacles sont bas — on voit par-dessus mais on ne passe pas au travers. C'est
        /// l'inverse des piliers, qui cachent sans barrer : ici le chemin est long alors que la
        /// salle se lit d'un coup d'œil, et ce qui coûte n'est plus de trouver mais d'aller.
        /// </summary>
        private static CaveRoom BuildReserve(Transform parent, int room, Vector3 center)
        {
            Vector3[] crates =
            {
                new Vector3(-9f, 0f, 4f),
                new Vector3(-4f, 0f, 8f),
                new Vector3(3f, 0f, 5f),
                new Vector3(9f, 0f, 9f),
                new Vector3(7f, 0f, -3f),
                new Vector3(-2f, 0f, -7f),
                new Vector3(-10f, 0f, -10f)
            };

            for (int i = 0; i < crates.Length; i++)
            {
                // Une hauteur sous celle du joueur, qui mesure deux unités : on voit ce qu'il y a
                // derrière, on ne l'atteint pas sans contourner.
                BuildBlock(
                    parent,
                    $"Crate{room}_{i + 1}",
                    center + crates[i] + Vector3.up * 0.9f,
                    new Vector3(2.4f, 1.8f, 2.4f),
                    "CaveCrate",
                    Palette.CaveCrate);
            }

            // Les deux étagères montent jusqu'au plafond : ce sont elles qui portent les toiles,
            // et elles seules donnent à cette salle des angles qu'on ne voit pas depuis l'entrée.
            //
            // Elles longent les côtés en laissant de quoi passer derrière. Collées au mur, elles
            // se plantaient devant le passage percé au milieu de celui-ci — sept dixièmes d'unité
            // de jour pour un joueur qui en fait une : la salle voisine devenait inatteignable, et
            // ses taches avec elle. Le ménage ne se finissait alors jamais, une salle sur quatre.
            //
            // L'écart se calcule depuis le mur plutôt que posé en dur : c'est la même main qui
            // décide où s'arrête la salle et où commence le meuble, et un demi-côté qu'on
            // changerait ne peut plus laisser l'un derrière l'autre.
            const float shelfThickness = 1.6f;
            float shelfX = CaveHalfSize - CaveWallThickness * 0.5f - CaveSqueeze - shelfThickness * 0.5f;

            BuildBlock(
                parent,
                $"Shelf{room}_1",
                center + new Vector3(-shelfX, CaveHeight * 0.5f, 0f),
                new Vector3(shelfThickness, CaveHeight, 9f),
                "CaveCrate",
                Palette.CaveCrate);

            BuildBlock(
                parent,
                $"Shelf{room}_2",
                center + new Vector3(shelfX, CaveHeight * 0.5f, 2f),
                new Vector3(shelfThickness, CaveHeight, 9f),
                "CaveCrate",
                Palette.CaveCrate);

            Vector3[] floor =
            {
                new Vector3(-6f, 0f, 1f),
                new Vector3(0f, 0f, 11f),
                new Vector3(6f, 0f, 10f),
                new Vector3(11f, 0f, -8f),
                new Vector3(-7f, 0f, -12f)
            };

            // Les deux premières rentrent avec les étagères qu'elles longent. Une toile est un
            // carré de deux mètres huit posé de biais, et son coin mordait déjà le meuble avant
            // qu'il ne recule : laissées où elles étaient, elles seraient passées dedans, et une
            // toile prise dans la pierre ne se balaie pas.
            Vector3[] webs =
            {
                new Vector3(-8f, 0f, 0f),
                new Vector3(8f, 0f, 2f),
                new Vector3(1f, 0f, -11f)
            };

            return new CaveRoom(center, floor, webs);
        }

        /// <summary>
        /// Une citerne : un bassin de pierre au milieu, plus haut qu'un homme, qu'on ne traverse
        /// pas.
        ///
        /// C'est le seul agencement qui coupe la salle en deux. On en fait le tour par la gauche ou
        /// par la droite, et l'on ne voit l'autre moitié qu'une fois arrivé — c'est le seul endroit
        /// de la cave où deux joueurs ont intérêt à se séparer.
        /// </summary>
        private static CaveRoom BuildCistern(Transform parent, int room, Vector3 center)
        {
            BuildBlock(
                parent,
                $"Cistern{room}",
                center + Vector3.up * 1.2f,
                new Vector3(9f, 2.4f, 9f),
                "CaveCistern",
                Palette.CaveCistern);

            Vector3[] posts =
            {
                new Vector3(-11f, 0f, 11f),
                new Vector3(11f, 0f, -11f)
            };

            for (int i = 0; i < posts.Length; i++)
            {
                BuildCaveBlock(
                    parent,
                    $"Post{room}_{i + 1}",
                    center + posts[i] + Vector3.up * (CaveHeight * 0.5f),
                    new Vector3(1.4f, CaveHeight, 1.4f));
            }

            // Réparties tout autour du bassin : la salle ne se vide pas sans en avoir fait le tour
            // complet, quel que soit le côté par lequel on l'a commencée.
            Vector3[] floor =
            {
                new Vector3(0f, 0f, 12f),
                new Vector3(12f, 0f, 4f),
                new Vector3(12f, 0f, -6f),
                new Vector3(-1f, 0f, -12f),
                new Vector3(-12f, 0f, -2f)
            };

            // Aucune au-dessus du bassin, et c'est la seule contrainte dure de tout cet agencement :
            // le coup de balai part d'une sphère de deux unités et demie autour du torse, et le
            // bassin en fait neuf de côté. Une toile suspendue en son milieu serait visible de
            // partout et atteignable de nulle part — c'est-à-dire un niveau qu'on ne peut pas finir.
            Vector3[] webs =
            {
                new Vector3(-11f, 0f, -4f),
                new Vector3(11f, 0f, 10f),
                new Vector3(2f, 0f, -13f)
            };

            return new CaveRoom(center, floor, webs);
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

            List<CaveRoom> rooms = BuildCave();

            // Le minuteur suit le tirage, comme celui du ménage : la cave partagée fait maintenant
            // cinq à neuf salles, et deux minutes et demie écrites une fois pour toutes suffisaient
            // à sept rats dans une pièce mais pas à dix-huit répartis dans neuf.
            EditorSerialization.SetFloat(controller, "_timeLimitSeconds", 60f + 45f * rooms.Count);

            GameObject burrowRoot = FindOrCreate("Burrows");
            burrowRoot.transform.SetParent(root.transform, false);

            // Les rats que les montages antérieurs avaient posés dans la cave s'en vont : ils ne
            // sont plus du décor mais des créatures que l'hôte lâche. Laissés là, ils cohabiteraient
            // avec ceux qu'on lâche, se simuleraient sur chaque machine et fausseraient le compte.
            for (int i = 1; i <= 12; i++)
            {
                DestroyByName($"Rat{i}");
            }

            // Les terriers d'un montage antérieur s'en vont tous : leur nombre suit le tirage des
            // salles, et ceux d'une cave plus grande resteraient à creuser dans la pierre.
            ClearChildren(burrowRoot.transform);

            List<Transform> posts = new List<Transform>();

            for (int i = 0; i < rooms.Count; i++)
            {
                CaveRoom room = rooms[i];

                // Deux terriers par salle : les rats ne fuient que dans la leur — leur secteur fait
                // douze unités, une salle en fait trente — et une cave étendue oblige donc à les
                // chasser pièce par pièce plutôt qu'en tournant au même endroit.
                //
                // Ils sont creusés aux points que l'agencement déclare libres, et non à des écarts
                // écrits ici : depuis que les salles ont quatre agencements possibles, un écart fixe
                // tombait une fois sur quatre dans un pilier ou au fond d'une citerne, et lâchait
                // une bête enfermée dans la pierre que personne ne pouvait plus attraper.
                //
                // Ce ne sont plus les rats qui sont posés ici mais leurs terriers : la cave ne
                // contient qu'un repère par bête, et c'est l'hôte qui les lâche à l'ouverture, une
                // seule fois pour toute l'équipe.
                for (int b = 0; b < RatBurrowsPerRoom && b < room.Floor.Length; b++)
                {
                    // Un point sur deux, pour que les deux terriers d'une salle ne soient pas
                    // voisins : deux rats lâchés côte à côte détalent dans la même direction et se
                    // chassent d'un seul geste.
                    Transform post = FindOrCreateChild(burrowRoot.transform, $"Burrow{i}_{b}").transform;
                    post.position = room.Center + room.Floor[(b * 2) % room.Floor.Length] + Vector3.up * 0.35f;
                    posts.Add(post);
                }
            }

            // Le prefab n'est chargé qu'ici, la scène du niveau étant ouverte depuis longtemps :
            // chargé avant elle, il deviendrait une référence morte qui s'écrirait « None » sans
            // erreur, et la cave n'aurait aucun rat sans que rien ne le dise.
            EditorSerialization.SetReference(controller, "_ratPrefab", EnemyPrefabBuilder.Load(EnemyPrefabBuilder.RatName));
            EditorSerialization.SetReference(controller, "_ragingRatPrefab", EnemyPrefabBuilder.Load(EnemyPrefabBuilder.RagingRatName));
            EditorSerialization.SetReference(controller, "_toxicRatPrefab", EnemyPrefabBuilder.Load(EnemyPrefabBuilder.ToxicRatName));
            EditorSerialization.SetReference(controller, "_alphaRatPrefab", EnemyPrefabBuilder.Load(EnemyPrefabBuilder.AlphaRatName));
            EditorSerialization.SetArray(controller, "_burrows", posts.ToArray());
        }

        /// <summary>Terriers creusés par salle. Deux : de quoi remplir une salle sans l'encombrer.</summary>
        private const int RatBurrowsPerRoom = 2;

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
            // Coffre et trésor sont désormais des prefabs du réseau, chargés ici et non plus
            // construits en scène : le dédale est ouvert depuis longtemps, et un prefab pris avant
            // son ouverture serait une référence morte qui s'écrit « None » sans la moindre erreur.
            EditorSerialization.SetReference(controller, "_chestTemplate", EnemyPrefabBuilder.Load(EnemyPrefabBuilder.ChestName));
            EditorSerialization.SetInt(controller, "_chestCount", 10);

            // Ce qu'un montage antérieur avait parqué sous le sol doit partir : le géant naît
            // désormais d'un prefab, et le modèle de scène qu'il remplace ferait un second géant
            // que rien n'irait plus chercher.
            DestroyByName("VaultBeastTemplate");

            // Le prefab n'est chargé qu'ici, la scène du dédale étant ouverte depuis longtemps :
            // chargé avant elle, il deviendrait une référence morte qui s'écrirait « None » sans
            // erreur, et le dédale n'aurait aucun géant sans que rien ne le dise.
            EditorSerialization.SetReference(
                controller,
                "_beastTemplate",
                EnemyPrefabBuilder.Load(EnemyPrefabBuilder.VaultBeastName));

            EditorSerialization.SetInt(controller, "_beastCount", 4);

            // Trois cases de dédale : de quoi s'enfoncer dans le plan avant d'en croiser un.
            EditorSerialization.SetFloat(controller, "_beastSafeDistance", AlienMazeCell * 3f);
            EditorSerialization.SetReference(controller, "_treasureTemplate", EnemyPrefabBuilder.Load(EnemyPrefabBuilder.TreasureName));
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
            bool dressed = MaterialBuilder.Paint(go, "Minotaur", Palette.Minotaur);

            EnsureComponent<EnemyTelegraph>(go);

            // Les cornes, à hauteur de tête et de part et d'autre : c'est tout ce qui le distingue
            // d'une capsule, et c'est assez pour qu'on sache de loin ce qui vient d'entrer.
            //
            // Elles ne valent donc que tant qu'il est une capsule. Un modèle posé sur le corps porte
            // les siennes, et celles-ci resteraient deux cubes flottant aux tempes ; on les retire
            // alors, y compris celles qu'un montage antérieur a laissées.
            if (dressed)
            {
                DestroyChild(go.transform, "HornLeft");
                DestroyChild(go.transform, "HornRight");
            }
            else
            {
                BuildHorn(go.transform, "HornLeft", -1f);
                BuildHorn(go.transform, "HornRight", 1f);
            }

            AdaptiveAlien alien = EnsureComponent<AdaptiveAlien>(go);
            EditorSerialization.SetFloat(alien, "_maxHealth", 420f);

            // Il ne s'endurcit pas, à la différence de l'alien dont il emprunte le composant.
            // L'adaptation demande d'alterner les natures de coup, ce qui n'a de sens que face à un
            // adversaire dont on lit la jauge à l'écran ; au fond d'un dédale, elle ne se lisait
            // nulle part et ne faisait que punir qui était venu avec une seule arme, sans jamais lui
            // dire pourquoi ses coups portaient de moins en moins. Ce qu'il oppose est sa masse.
            EditorSerialization.SetBool(alien, "_adapts", false);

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

            // Même régime que l'alien de la chasse : il charge chez l'hôte, et sa masse arrive
            // ailleurs par la réplication de sa transformation.
            MakeNetworkedEnemy(go);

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

            // La pompe accompagne toujours ces deux-là, au même endroit et pour la même raison que
            // dans la fabrique de prefabs : c'est elle qui joue au pas de simulation ce qu'une
            // conduite de mobile de scène — le navire, la charrette du convoi — écrivait jusqu'ici
            // dans Update, où le NetworkTransform posé juste au-dessus l'aurait effacé avant qu'on
            // le voie.
            EnsureComponent<SimulationPump>(go);
        }

        /// <summary>
        /// Fait voyager la pose d'une pièce mobile <b>sous</b> un objet du réseau : une volée de
        /// canon sur son affût, et rien d'autre pour l'instant.
        ///
        /// Sans identité à elle, délibérément. Un second objet du réseau posé sous le premier en
        /// ferait un objet imbriqué, avec sa propre naissance et son propre cycle de vie, là où
        /// tout ce qu'on demande est qu'un angle suive. La réplication de transformation posée sur
        /// un enfant porte sa pose locale, et c'est exactement ce qu'un pointage est : un angle
        /// dans le repère de ce qui le porte.
        /// </summary>
        private static void ReplicateChildPose(GameObject go)
        {
            EnsureComponent<Fusion.NetworkTransform>(go);
        }

        /// <summary>
        /// La même chose pour une créature posée au montage : identité réseau, pose répliquée, et
        /// le composant par lequel toutes les conduites d'ennemi demandent « me simule-t-on ici ? ».
        ///
        /// Réservé à ce qui reste dans sa scène d'un bout à l'autre du niveau — la garde d'une
        /// salle, le boss d'une arène. Ce qui naît en cours de partie passe par la fabrique de
        /// prefabs, qui pose les trois mêmes composants ; ce qui est déjà là n'a pas à naître.
        /// </summary>
        private static void MakeNetworkedEnemy(GameObject go)
        {
            // Avant l'objet réseau, comme dans la fabrique : c'est ce composant que toutes les
            // conduites interrogent, et il doit être là dès la première image de la créature.
            EnsureComponent<NetworkedEnemy>(go);
            MakeNetworked(go);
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

            // Les modèles parqués sous le sol s'en vont : ce sont des prefabs que l'hôte fait
            // naître, chargés ici et pas avant — la scène est ouverte depuis longtemps, alors qu'un
            // prefab chargé plus tôt s'écrirait « None » sans erreur et la piste resterait vide.
            DestroyByName("ArenaPieceTemplate");
            DestroyByName("ArenaBrawlerTemplate");
            DestroyByName("ArenaRatTemplate");

            EditorSerialization.SetArray(spawner, "_templates", new Object[]
            {
                EnemyPrefabBuilder.Load(EnemyPrefabBuilder.ArenaPieceName),
                EnemyPrefabBuilder.Load(EnemyPrefabBuilder.ArenaBrawlerName),
                EnemyPrefabBuilder.Load(EnemyPrefabBuilder.ArenaRatName)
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

            // Sans identité réseau, ce gardien se combattait chacun dans son coin : une seule et
            // même AdaptiveAlien + AlienBossPattern, mais rejouée sur chaque machine, avec un tirage
            // de capacité qui n'a aucune raison de tomber pareil des deux côtés — le même défaut que
            // le minotaure du dédale, qui l'a déjà. Même régime que lui : il combat chez l'hôte, et
            // sa masse arrive ailleurs par la réplication de sa transformation.
            MakeNetworkedEnemy(go);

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

            // Le modèle parqué sous le sol s'en va. Le brigand est désormais un prefab, et il ne
            // peut donc plus porter de référence à la charrette : c'est le contrôleur du convoi qui
            // la lui donne au moment où il paraît, des deux côtés du réseau.
            DestroyByName("BrigandTemplate");
            EditorSerialization.SetArray(spawner, "_templates", new Object[] { EnemyPrefabBuilder.Load(EnemyPrefabBuilder.BrigandName) });

            EditorSerialization.SetReference(controller, "_cart", cartController);
            EditorSerialization.SetReference(controller, "_cartStructure", structure);
            EditorSerialization.SetReference(controller, "_finish", finish.transform);
            EditorSerialization.SetReference(controller, "_spawner", spawner);
            // Une vague tous les vingt-deux mètres au lieu de quarante-cinq : deux fois plus d'assauts
            // sur la même route. Le nombre par vague ne bouge pas — ce qui double est la fréquence,
            // pas la masse, et c'est ce qui laisse à l'équipe le temps de traiter chaque assaut.
            EditorSerialization.SetFloat(controller, "_metersBetweenWaves", 22.5f);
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
            BuildHorizon();
            GameObject ship = BuildShip(player);

            GameObject finish = EnsurePrimitive("FinishZone", PrimitiveType.Cylinder, new Vector3(0f, 0.05f, PirateRouteLength));
            finish.transform.localScale = new Vector3(12f, 0.05f, 12f);

            // Un simple repère à la surface : avec son collider, il ferait trébucher l'équipe à l'arrivée.
            RemoveCollider(finish);
            MaterialBuilder.Paint(finish, "FinishZone", Palette.FinishZone);

            // La boussole est montée après l'arrivée, parce qu'elle la montre : c'est le seul
            // repère d'une mer où l'on ne voit plus le bord.
            BuildShipCompass(ship.transform, finish.transform);

            // Les modèles parqués sous la mer s'en vont : boulets et pirates sont désormais des
            // prefabs du réseau, et un modèle de scène ne peut naître que localement.
            DestroyByName("CannonBallTemplate");
            DestroyByName("PirateTemplate");

            EditorSerialization.SetReference(controller, "_ship", ship.transform);
            EditorSerialization.SetReference(controller, "_finishZone", finish.transform);
            EditorSerialization.SetFloat(controller, "_finishRadius", 12f);
            EditorSerialization.SetFloat(controller, "_hullPoints", 200f);

            ShipController shipController = ship.GetComponent<ShipController>();

            // La mer sait sur quel pont reposer qui tombe. Elle est bâtie avant le navire — elle est
            // le sol de la scène — et ne peut donc pas le désigner elle-même : sans ce raccordement,
            // elle ne noierait plus personne mais ne repêcherait personne non plus, et un joueur
            // tombé resterait à barboter en reprenant un coup à chaque contact.
            GameObject sea = Find(SceneBuilder.GroundObjectName);

            if (sea != null)
            {
                LethalWater water = sea.GetComponent<LethalWater>();
                EditorSerialization.SetReference(water, "_ship", shipController);
                EditorSerialization.SetFloat(water, "_damageRatio", 0.35f);
                EditorSerialization.SetFloat(water, "_deckHeight", PirateDeckHeight + 1.5f);
            }

            // Les prefabs sont chargés ici et non plus haut : l'ouverture de la scène décharge les
            // assets que plus rien ne retient, et un prefab pris avant elle serait une référence
            // morte qui s'écrit « None » sans la moindre erreur.
            GameObject boarderPrefab = EnemyPrefabBuilder.Load(EnemyPrefabBuilder.PirateBoarderName);
            GameObject spectrePrefab = EnemyPrefabBuilder.Load(EnemyPrefabBuilder.GhostSpectreName);
            GameObject ballPrefab = EnemyPrefabBuilder.Load(EnemyPrefabBuilder.CannonBallName);

            EditorSerialization.SetReference(ship.GetComponentInChildren<ShipCannon>(true), "_ballTemplate", ballPrefab);

            // La coque dit son état par sa couleur : c'est la seule jauge du niveau, et elle est
            // sur ce qu'on regarde déjà.
            ShipHullTint tint = EnsureComponent<ShipHullTint>(ship);
            EditorSerialization.SetReference(tint, "_level", controller);

            // Et elle devient une cible : c'est ce qui permet aux boulets ennemis de l'entamer en
            // la touchant, plutôt que d'entamer un compteur à distance.
            ShipHull hull = EnsureComponent<ShipHull>(ship);
            EditorSerialization.SetReference(hull, "_level", controller);

            // Les canonnières des montages antérieurs s'en vont, elles et leurs pièces. La traversée
            // se jouait entièrement à distance : vingt-six chaloupes qui tiraient de loin, un canon
            // de poupe qui répondait, et une équipe qui n'avait aucune raison de descendre du poste
            // où elle était. Ce qui reste — les abordages — est le seul moment où le niveau
            // demandait autre chose, et c'est lui qu'il fallait garder.
            for (int i = 1; i <= 30; i++)
            {
                DestroyByName($"CannonSkiff{i}");
            }

            BuildBoardingSkiffs(controller, shipController, boarderPrefab);
            BuildBosses(controller, spectrePrefab, finish.transform.position);

            // Le bandeau du gardien s'en va, et son canevas avec lui : le nom de celui qu'on
            // affronte et le compte de ce qui tient le pont se lisent sur le pont lui-même.
            DestroyByName("PirateHudCanvas");
        }

        /// <summary>
        /// La mer : un sol très étendu, et mortel. C'est lui qui fait du pont un abri et de la
        /// chute une sanction, là où un simple décor laissait traverser le niveau à pied.
        /// </summary>
        /// <summary>
        /// Ce qu'on voit au loin : des montagnes tout autour, et des étoiles au-dessus.
        ///
        /// <b>Ce n'est pas de l'ornement.</b> Une mer sans bord ni ciel ne donne aucun repère fixe,
        /// et un navire qui vire n'y paraît pas virer — c'est ce qui faisait de la traversée une
        /// avancée dans du vide. Des reliefs à l'horizon rendent le cap lisible sans rien dire de
        /// la route, ce qui est exactement le partage voulu : la boussole tient le nord, les
        /// prisonniers renseignent, et le décor ne fait que donner à l'œil de quoi se tenir.
        ///
        /// Tout est posé sur un cercle très large, sans collisionneur et hors de portée : rien de
        /// ce qui est ici ne doit pouvoir être atteint, ni arrêter un boulet.
        /// </summary>
        private static void BuildHorizon()
        {
            GameObject root = EnsurePrimitive("Horizon", PrimitiveType.Cube, Vector3.zero);
            RemoveCollider(root);
            Renderer marker = root.GetComponent<Renderer>();

            if (marker != null)
            {
                marker.enabled = false;
            }

            // Un tirage à graine fixe, et non le hasard du montage : deux montages successifs
            // donneraient sinon deux horizons, et le dépôt verrait bouger une scène que personne
            // n'a touchée.
            System.Random draw = new System.Random(20260813);

            float center = PirateRouteLength * 0.5f;
            const float Ring = 1400f;

            for (int i = 0; i < 34; i++)
            {
                float angle = (i / 34f) * Mathf.PI * 2f + (float)draw.NextDouble() * 0.09f;
                float distance = Ring * (0.82f + (float)draw.NextDouble() * 0.36f);
                float height = 90f + (float)draw.NextDouble() * 210f;
                float width = height * (0.9f + (float)draw.NextDouble() * 1.1f);

                // Une pyramide n'existe pas en primitive : un cube tourné d'un huitième de tour et
                // aplati se lit comme une crête, ce qui suffit à cette distance.
                GameObject peak = EnsurePrimitiveChild(root.transform, $"Peak{i}", PrimitiveType.Cube);
                peak.transform.position = new Vector3(
                    Mathf.Cos(angle) * distance,
                    height * 0.5f - 20f,
                    center + Mathf.Sin(angle) * distance);
                peak.transform.localRotation = Quaternion.Euler(0f, 45f + (float)draw.NextDouble() * 40f, 0f);
                peak.transform.localScale = new Vector3(width, height, width);
                RemoveCollider(peak);
                MaterialBuilder.Paint(peak, "Horizon", Palette.Horizon);
            }

            // Les étoiles : de petits quads très haut, sans éclairage. Elles ne portent pas de
            // matière — une étoile texturée n'est plus une étoile.
            for (int i = 0; i < 90; i++)
            {
                float angle = (float)draw.NextDouble() * Mathf.PI * 2f;
                float pitch = 0.25f + (float)draw.NextDouble() * 0.7f;
                float distance = Ring * 1.35f;
                float size = 6f + (float)draw.NextDouble() * 16f;

                GameObject star = EnsurePrimitiveChild(root.transform, $"Star{i}", PrimitiveType.Quad);
                star.transform.position = new Vector3(
                    Mathf.Cos(angle) * distance * Mathf.Cos(pitch),
                    260f + Mathf.Sin(pitch) * 620f,
                    center + Mathf.Sin(angle) * distance * Mathf.Cos(pitch));

                // Tournée vers le milieu de la route : un quad garde la face qu'on lui donne, et
                // posé sans être tourné il se présenterait par la tranche — c'est-à-dire pas du
                // tout. Le milieu plutôt que la caméra, qu'aucun montage ne connaît.
                star.transform.rotation = Quaternion.LookRotation(
                    new Vector3(0f, 60f, center) - star.transform.position);

                star.transform.localScale = new Vector3(size, size, size);
                RemoveCollider(star);
                MaterialBuilder.Paint(star, "Star", Palette.Star);
            }
        }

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

            BuildShipRig(ship.transform);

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
        /// Ce qui fait du cube de la coque un navire : une proue effilée, un bastingage, un
        /// gaillard d'arrière, deux mâts et leurs voiles.
        ///
        /// La coque reste le cube qu'elle a toujours été, et ce n'est pas une paresse. C'est lui qui
        /// porte le pont — la couche de sol sur laquelle on marche et sur laquelle on saute —, le
        /// volume qui recense qui est à bord, la teinte qui dit ce qu'il reste de structure, et
        /// l'identité réseau dont la pose est répliquée. Le remplacer par un assemblage de formes
        /// aurait demandé de démêler ces quatre rôles d'un coup, dans un niveau qui tient déjà sur
        /// un équilibre étroit entre la marche, le saut et l'emport du pont. Ce qui s'ajoute ici est
        /// donc du décor, sans collisionneur — sauf le bastingage, qui en a un et qui est
        /// précisément ce qui manquait le plus.
        ///
        /// <b>Le bastingage est la seule pièce qui change quelque chose au jeu.</b> Le pont était
        /// une planche nue : on en tombait en reculant d'un pas pendant un abordage, ce qui était la
        /// sanction la plus dure du niveau et la moins méritée. Il ne ferme pas complètement — les
        /// deux ouvertures de flanc sont là où les chaloupes viennent se ranger à couple — si bien
        /// qu'on peut toujours passer par-dessus bord, mais en le voulant.
        ///
        /// Tout est monté sous un nœud dont l'échelle annule celle de la coque : celle-ci mesure
        /// neuf sur deux sur vingt, et un mât posé directement dessus serait un mât aplati.
        /// </summary>
        private static void BuildShipRig(Transform hull)
        {
            Vector3 scale = hull.localScale;

            GameObject rig = FindOrCreateChild(hull, "ShipRig");
            rig.transform.localPosition = Vector3.zero;
            rig.transform.localRotation = Quaternion.identity;
            rig.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

            // La proue : un coin tourné de quarante-cinq degrés, qui fend l'eau au lieu de la
            // pousser. C'est ce qui distingue de loin l'avant de l'arrière, et donc ce qui dit où
            // l'on va quand on reprend la barre.
            GameObject bow = EnsurePrimitiveChild(rig.transform, "Bow", PrimitiveType.Cube);
            bow.transform.localPosition = new Vector3(0f, 0f, 11f);
            bow.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            bow.transform.localScale = new Vector3(6.4f, 2f, 6.4f);

            // Elle garde son collisionneur et compte comme un sol. Son dessus affleure le pont, et
            // sans lui l'avant du navire était un trompe-l'œil : on marchait dedans, puis on
            // tombait à la mer cinq unités avant la pointe qu'on voyait.
            SetGroundLayer(bow);
            MaterialBuilder.Paint(bow, "ShipHull", Palette.ShipHull);

            // Le gaillard d'arrière s'en va. Il n'était sous la barre que dans son commentaire —
            // celle-ci est à l'avant — et il tombait en réalité sur le canon de poupe, dont il
            // occupait le volume : une masse de huit sur cinq posée par-dessus la pièce et son
            // servant. Traversée faute de collisionneur, elle ne se voyait que comme un bloc au
            // travers duquel on passe ; solide, elle aurait muré le second poste du navire.
            DestroyChild(rig.transform, "SternCastle");

            BuildShipRails(rig.transform);

            float[] masts = { 4.5f, -3f };
            float[] heights = { 15f, 12f };

            for (int i = 0; i < masts.Length; i++)
            {
                GameObject mast = EnsurePrimitiveChild(rig.transform, $"Mast{i + 1}", PrimitiveType.Cylinder);
                mast.transform.localPosition = new Vector3(0f, 1f + heights[i] * 0.5f, masts[i]);
                mast.transform.localScale = new Vector3(0.45f, heights[i] * 0.5f, 0.45f);

                // Le mât garde son collisionneur : c'est le seul obstacle du pont, il pousse à en
                // faire le tour pendant un abordage, et un mât qu'on traverse est ce qui se voit le
                // plus vite sur un pont de vingt unités où il n'y a rien d'autre à heurter. Il n'est
                // pas un sol pour autant — on ne saute pas sur un poteau de quarante-cinq
                // centimètres, et la couche d'appui n'a rien à faire d'une surface de cette taille.
                MaterialBuilder.Paint(mast, "ShipMast", Palette.ShipMast);

                GameObject yard = EnsurePrimitiveChild(rig.transform, $"Yard{i + 1}", PrimitiveType.Cylinder);
                yard.transform.localPosition = new Vector3(0f, 1f + heights[i] * 0.82f, masts[i]);
                yard.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                yard.transform.localScale = new Vector3(0.28f, 4.2f, 0.28f);
                RemoveCollider(yard);
                MaterialBuilder.Paint(yard, "ShipMast", Palette.ShipMast);

                GameObject sail = EnsurePrimitiveChild(rig.transform, $"Sail{i + 1}", PrimitiveType.Cube);
                sail.transform.localPosition = new Vector3(0f, 1f + heights[i] * 0.58f, masts[i] - 0.15f);
                sail.transform.localScale = new Vector3(8f, heights[i] * 0.46f, 0.16f);
                RemoveCollider(sail);
                MaterialBuilder.Paint(sail, "ShipSail", Palette.ShipSail);
            }
        }

        /// <summary>
        /// Le bastingage : quatre tronçons de rambarde, avec deux ouvertures de flanc.
        ///
        /// C'est la seule pièce du navire qui porte un collisionneur, et la seule qui change quelque
        /// chose au jeu. Il est posé assez haut pour arrêter un joueur qui recule et assez bas pour
        /// qu'on puisse le franchir en sautant : tomber à l'eau doit rester possible — c'est ce qui
        /// donne son prix au pont — mais cesser d'être un accident.
        ///
        /// Les ouvertures sont au milieu de chaque flanc, là où les chaloupes viennent se ranger à
        /// couple : c'est par là qu'on aborde et qu'on est abordé, et une rambarde continue aurait
        /// enfermé l'équipe sur son propre pont.
        /// </summary>
        private static void BuildShipRails(Transform rig)
        {
            const float RailHeight = 1.6f;
            const float RailY = 1.8f;

            // Les deux flancs, en deux tronçons chacun : l'ouverture est laissée au milieu.
            for (int side = -1; side <= 1; side += 2)
            {
                for (int end = -1; end <= 1; end += 2)
                {
                    GameObject rail = EnsurePrimitiveChild(
                        rig,
                        side < 0 ? $"RailLeft{(end < 0 ? "Aft" : "Fore")}" : $"RailRight{(end < 0 ? "Aft" : "Fore")}",
                        PrimitiveType.Cube);

                    rail.transform.localPosition = new Vector3(side * 4.3f, RailY, end * 6.5f);
                    rail.transform.localScale = new Vector3(0.4f, RailHeight, 7f);
                    MaterialBuilder.Paint(rail, "ShipRail", Palette.ShipRail);
                }
            }

            // La poupe est fermée : rien ne vient jamais s'y ranger, et c'est le dos du pilote.
            GameObject stern = EnsurePrimitiveChild(rig, "RailStern", PrimitiveType.Cube);
            stern.transform.localPosition = new Vector3(0f, RailY, -9.8f);
            stern.transform.localScale = new Vector3(9f, RailHeight, 0.4f);
            MaterialBuilder.Paint(stern, "ShipRail", Palette.ShipRail);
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

            // La volée réplique sa pose à elle : le pointage du servant se voit tourner sur les
            // quatre écrans, inclinaison comprise, sans qu'aucun message n'ait à porter un angle.
            ReplicateChildPose(barrel);

            ShipCannon cannon = EnsureComponent<ShipCannon>(zone);
            EditorSerialization.SetReference(cannon, "_interactAction", PrefabBuilder.FindPlayerAction("Interact"));
            EditorSerialization.SetReference(cannon, "_fireAction", PrefabBuilder.FindPlayerAction("Attack"));
            EditorSerialization.SetReference(cannon, "_barrel", barrel.transform);
            EditorSerialization.SetReference(cannon, "_muzzle", muzzle.transform);
            EditorSerialization.SetReference(cannon, "_ship", ship.GetComponent<ShipController>());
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
        /// Ce qui fait d'un cube une chaloupe : une proue en coin, un plat-bord, un mât à voile
        /// noire, et la cage où ces gens-là gardent leurs prises.
        ///
        /// Tout est monté sous un nœud dont l'échelle annule celle de la coque, comme le canon du
        /// navire des joueurs : le cube mesure deux et demi sur un sur quatre, et tout ce qu'on lui
        /// accroche sortirait à ces proportions-là.
        ///
        /// La cage n'est pas un ornement, c'est ce qui donne une raison d'aborder plutôt que de
        /// contourner. Elle est posée à la poupe, là où on la voit du navire quand la chaloupe vient
        /// se ranger à couple — sinon on ne saurait pas qu'il y a quelqu'un dedans avant de l'avoir
        /// coulée, et le choix ne se poserait jamais.
        /// </summary>
        private static void BuildSkiffRig(Transform hull, PirateLevelController level)
        {
            Vector3 scale = hull.localScale;

            GameObject rig = FindOrCreateChild(hull, "SkiffRig");
            rig.transform.localPosition = Vector3.zero;
            rig.transform.localRotation = Quaternion.identity;
            rig.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

            GameObject bow = EnsurePrimitiveChild(rig.transform, "Bow", PrimitiveType.Cube);
            bow.transform.localPosition = new Vector3(0f, 0f, 2.2f);
            bow.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            bow.transform.localScale = new Vector3(1.5f, 1.1f, 1.5f);
            RemoveCollider(bow);
            MaterialBuilder.Paint(bow, "BoardingSkiff", Palette.BoardingSkiff);

            // Le plat-bord : deux bordés le long des flancs, qui donnent au cube une épaisseur de
            // coque plutôt qu'une arête franche.
            for (int side = -1; side <= 1; side += 2)
            {
                GameObject rail = EnsurePrimitiveChild(rig.transform, side < 0 ? "RailLeft" : "RailRight", PrimitiveType.Cube);
                rail.transform.localPosition = new Vector3(side * 1.15f, 0.7f, 0f);
                rail.transform.localScale = new Vector3(0.22f, 0.5f, 4f);
                RemoveCollider(rail);
                MaterialBuilder.Paint(rail, "BoardingSkiff", Palette.BoardingSkiff);
            }

            GameObject mast = EnsurePrimitiveChild(rig.transform, "Mast", PrimitiveType.Cylinder);
            mast.transform.localPosition = new Vector3(0f, 2.6f, 0.4f);
            mast.transform.localScale = new Vector3(0.2f, 2.4f, 0.2f);
            RemoveCollider(mast);
            MaterialBuilder.Paint(mast, "GhostMast", Palette.GhostMast);

            GameObject sail = EnsurePrimitiveChild(rig.transform, "Sail", PrimitiveType.Cube);
            sail.transform.localPosition = new Vector3(0f, 3.2f, 0.15f);
            sail.transform.localScale = new Vector3(2.6f, 2.6f, 0.1f);
            RemoveCollider(sail);
            MaterialBuilder.Paint(sail, "PirateSail", Palette.PirateSail);

            BuildSkiffCage(rig.transform, level);
        }

        /// <summary>
        /// La cage de la poupe et son prisonnier : quatre barreaux, une silhouette dedans, et le
        /// panneau par lequel il parle une fois libre.
        ///
        /// Le prisonnier est un enfant de la cage et non de la coque : la chaloupe coulée le
        /// détache d'elle-même, et il resterait sinon accroché à un bateau qui vient de s'éteindre.
        /// </summary>
        private static void BuildSkiffCage(Transform rig, PirateLevelController level)
        {
            GameObject cage = FindOrCreateChild(rig, "Cage");
            cage.transform.localPosition = new Vector3(0f, 1.1f, -1.3f);
            cage.transform.localRotation = Quaternion.identity;
            cage.transform.localScale = Vector3.one;

            GameObject bars = FindOrCreateChild(cage.transform, "Bars");
            bars.transform.localPosition = Vector3.zero;
            bars.SetActive(true);

            // Quatre montants aux coins, et un chapeau : de quoi lire une cage de loin sans qu'elle
            // cache celui qu'elle enferme, qui est tout ce qu'on doit voir.
            for (int i = 0; i < 4; i++)
            {
                float x = (i % 2 == 0 ? -1f : 1f) * 0.55f;
                float z = (i < 2 ? -1f : 1f) * 0.55f;

                GameObject bar = EnsurePrimitiveChild(bars.transform, $"Bar{i + 1}", PrimitiveType.Cylinder);
                bar.transform.localPosition = new Vector3(x, 0f, z);
                bar.transform.localScale = new Vector3(0.1f, 0.85f, 0.1f);
                RemoveCollider(bar);
                MaterialBuilder.Paint(bar, "CageBar", Palette.CageBar);
            }

            GameObject roof = EnsurePrimitiveChild(bars.transform, "Roof", PrimitiveType.Cube);
            roof.transform.localPosition = new Vector3(0f, 0.9f, 0f);
            roof.transform.localScale = new Vector3(1.3f, 0.12f, 1.3f);
            RemoveCollider(roof);
            MaterialBuilder.Paint(roof, "CageBar", Palette.CageBar);

            GameObject captive = EnsurePrimitiveChild(cage.transform, "Captive", PrimitiveType.Capsule);
            captive.transform.localPosition = new Vector3(0f, -0.05f, 0f);
            captive.transform.localScale = new Vector3(0.45f, 0.55f, 0.45f);
            RemoveCollider(captive);
            MaterialBuilder.Paint(captive, "Captive", Palette.Captive);

            CagedPrisoner prisoner = EnsureComponent<CagedPrisoner>(cage);
            EditorSerialization.SetReference(prisoner, "_level", level);
            EditorSerialization.SetReference(prisoner, "_bars", bars);
            EditorSerialization.SetFloat(prisoner, "_speakRadius", 14f);
            EditorSerialization.SetReference(prisoner, "_label", UiBuilder.BuildPrisonerLabel(cage.transform));

            // Un volume, parce que le composant en exige un : c'est ce qui rend le prisonnier
            // repérable et lui donnera, plus tard, de quoi être approché autrement qu'en coulant.
            SphereCollider reach = EnsureComponent<SphereCollider>(cage);
            reach.isTrigger = true;
            reach.radius = 1.2f;
        }

        /// <summary>
        /// Les chaloupes d'abordage, postées entre les canonnières plutôt qu'avec elles : rencontrer
        /// les deux au même endroit ne laisserait jamais le choix de laquelle traiter d'abord, qui
        /// est tout l'intérêt de les avoir montées différentes.
        /// </summary>
        private static void BuildBoardingSkiffs(PirateLevelController controller, ShipController ship, GameObject boarderTemplate)
        {
            // Six abordages semés dans la scène plutôt qu'instanciés : c'est ce qui leur évite de
            // naître de l'hôte. Leurs places ci-dessous ne servent qu'au montage — le contrôleur
            // les replace au démarrage, d'après le tracé tiré de la graine de la partie, et les
            // masse alors vers l'arrivée.
            Vector3[] posts = new Vector3[6];

            for (int i = 0; i < posts.Length; i++)
            {
                float along = Mathf.Lerp(0.18f, 0.92f, i / (float)(posts.Length - 1));
                posts[i] = new Vector3(i % 2 == 0 ? 18f : -20f, 1f, PirateRouteLength * along);
            }

            Transform[] places = new Transform[posts.Length];

            for (int i = 0; i < posts.Length; i++)
            {
                GameObject go = EnsurePrimitive($"BoardingSkiff{i + 1}", PrimitiveType.Cube, posts[i]);
                places[i] = go.transform;
                go.transform.localScale = new Vector3(2.4f, 1.2f, 4f);
                MaterialBuilder.Paint(go, "BoardingSkiff", Palette.BoardingSkiff);

                EnsureComponent<EnemyTelegraph>(go);
                EditorSerialization.SetFloat(EnsureComponent<EnemyHealth>(go), "_maxHealth", 90f);

                BuildSkiffRig(go.transform, controller);

                BoardingSkiff skiff = EnsureComponent<BoardingSkiff>(go);
                EditorSerialization.SetReference(skiff, "_level", controller);
                EditorSerialization.SetReference(skiff, "_ship", ship);
                EditorSerialization.SetReference(skiff, "_boarderTemplate", boarderTemplate);
                EditorSerialization.SetFloat(skiff, "_detectionRange", 70f);

                // Plus rapide que le navire, dont l'allure maximale est de quatorze : une
                // poursuivante plus lente ne serait qu'un décor qui suit.
                EditorSerialization.SetFloat(skiff, "_speed", 17f);

                // Trois unités du bordé, et non plus sept du centre : le centre est à l'intérieur
                // du bateau, et la chaloupe accrochait donc en plein pont. Sa coque en fait quatre
                // de long, ce qui la range à couple sans la coller.
                EditorSerialization.SetFloat(skiff, "_boardingDistance", 3f);
                EditorSerialization.SetInt(skiff, "_boarderCount", 2);
                EditorSerialization.SetFloat(skiff, "_deckHeight", 2.2f);

                // Semée dans sa scène, comme la canonnière : elle n'a donc pas à naître de l'hôte,
                // seulement à recevoir de lui son identité et sa pose. Sans cela, chaque machine
                // aurait décidé seule de sa poursuite et de son abordage — la même divergence que
                // sans la pompe, mais sur la décision elle-même plutôt que sur le déplacement.
                MakeNetworkedEnemy(go);
            }

            // C'est par cette liste que le contrôleur les replace : sans elle, la mer serait tirée
            // et personne ne bougerait.
            EditorSerialization.SetArray(controller, "_skiffs", places);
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

                // C'est le bras, et non le kraken qui le porte, qui a une identité réseau : c'est
                // lui qu'on abat, et sa montée/sa chute ne doivent être décidées que là où il est
                // simulé — sans quoi chaque machine cabrerait et abattrait ses bras à son propre
                // rythme, et l'équipe ne verrait jamais le même coup venir.
                MakeNetworkedEnemy(arm);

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

            // Sa ronde et sa mise en ligne ne doivent être décidées que là où il est simulé : sans
            // identité réseau, chaque machine aurait tourné et chargé à son propre tirage, et la
            // charge serait partie d'un bord chez l'un et de l'autre chez son coéquipier.
            MakeNetworkedEnemy(go);

            go.SetActive(false);
            return boss;
        }

        /// <summary>
        /// Le vaisseau fantôme : une coque blafarde qui se range bord à bord et déverse ses
        /// spectres. Il se coule au canon pendant que le pont se tient à la lame.
        /// </summary>
        private static PirateBoss BuildGhostShip(Vector3 finish, GameObject boarderTemplate)
        {
            const float GhostHullHeight = 2.5f;

            // Sa hauteur ne se prend plus sur l'arrivée mais sur le pont des joueurs : les deux
            // ponts sont mis de niveau, à quoi tient l'abordage. Ses spectres naissent désormais
            // chez lui et traversent sans pesanteur, gardant pour toujours l'altitude où ils sont
            // nés — deux ponts décalés d'un quart d'unité les feraient donc soit s'enfoncer dans
            // le sien, soit flotter au-dessus de celui d'en face pour le reste du combat.
            Vector3 berth = new Vector3(finish.x - 16f, PirateDeckHeight - GhostHullHeight * 0.5f, finish.z + 6f);

            GameObject go = EnsurePrimitive("GhostShip", PrimitiveType.Cube, berth);
            go.transform.localScale = new Vector3(6f, GhostHullHeight, 16f);
            MaterialBuilder.Paint(go, "GhostShip", Palette.GhostShip);

            EnsureComponent<EnemyTelegraph>(go);
            EditorSerialization.SetFloat(EnsureComponent<EnemyHealth>(go), "_maxHealth", 320f);

            BuildGhostShipRig(go.transform);

            GhostShipBoss boss = EnsureComponent<GhostShipBoss>(go);
            EditorSerialization.SetReference(boss, "_boarderTemplate", boarderTemplate);

            // Quatre unités du bordé, et non plus neuf du centre : le centre est à l'intérieur du
            // bateau, et le vaisseau s'y rangeait en le traversant. Sa propre coque en fait six de
            // large, ce qui laisse un bon mètre d'eau entre les deux bords.
            EditorSerialization.SetFloat(boss, "_standoff", 4f);
            EditorSerialization.SetFloat(boss, "_speed", 16f);

            // Un spectre à la fois, très souvent, plutôt que trois toutes les quatre secondes. Trois
            // qui paraissent ensemble ne se combattent pas, ils se subissent : on en tue un, les
            // deux autres sont déjà au contact. Un seul pose la question inverse — celui-là, on le
            // prend maintenant ou on recule d'un pas ? Le débit est le même, la lecture change tout.
            EditorSerialization.SetFloat(boss, "_secondsBetweenWaves", 1.1f);
            EditorSerialization.SetInt(boss, "_perWave", 1);
            EditorSerialization.SetInt(boss, "_maxAlive", 8);
            EditorSerialization.SetFloat(boss, "_boarderHealth", 1f);
            EditorSerialization.SetFloat(boss, "_deckHeight", 2.2f);

            // Une seule machine doit déverser ses spectres et se ranger le long du navire : sans
            // identité réseau, chaque machine aurait posé son propre plafond de spectres, et le pont
            // se serait rempli deux fois plus vite sur un écran que sur l'autre.
            MakeNetworkedEnemy(go);

            go.SetActive(false);
            return boss;
        }

        /// <summary>
        /// Ce qui fait d'un cube blafard un vaisseau fantôme : une proue, un château arrière, trois
        /// mâts et leurs voiles en lambeaux.
        ///
        /// Tout est monté sous un nœud dont l'échelle annule celle de la coque, comme le canon du
        /// navire des joueurs. Le cube mesure six sur deux et demi sur seize, et tout ce qu'on lui
        /// accroche sort à ces proportions-là : une voile posée directement dessus serait un
        /// mouchoir étiré sur seize unités de long.
        ///
        /// Les voiles sont volontairement percées — trois lés séparés plutôt qu'une surface pleine.
        /// C'est ce qui distingue un vaisseau fantôme d'un vaisseau : on doit voir le ciel au
        /// travers, et le voir de loin, puisque c'est à sa silhouette qu'on le reconnaît avant de
        /// savoir lequel des trois gardiens on a tiré.
        /// </summary>
        private static void BuildGhostShipRig(Transform hull)
        {
            Vector3 scale = hull.localScale;

            GameObject rig = FindOrCreateChild(hull, "GhostRig");
            rig.transform.localPosition = Vector3.zero;
            rig.transform.localRotation = Quaternion.identity;
            rig.transform.localScale = new Vector3(1f / scale.x, 1f / scale.y, 1f / scale.z);

            // La proue : un coin effilé à l'avant, tourné de quarante-cinq degrés pour fendre l'eau.
            GameObject bow = EnsurePrimitiveChild(rig.transform, "Bow", PrimitiveType.Cube);
            bow.transform.localPosition = new Vector3(0f, 0f, 9f);
            bow.transform.localRotation = Quaternion.Euler(0f, 45f, 0f);
            bow.transform.localScale = new Vector3(3.6f, 2.4f, 3.6f);
            RemoveCollider(bow);
            MaterialBuilder.Paint(bow, "GhostShip", Palette.GhostShip);

            // Le château arrière, plus haut que le pont : c'est lui qui donne au vaisseau sa
            // silhouette de vieux navire de haut bord.
            GameObject castle = EnsurePrimitiveChild(rig.transform, "SternCastle", PrimitiveType.Cube);
            castle.transform.localPosition = new Vector3(0f, 2.2f, -5.5f);
            castle.transform.localScale = new Vector3(5.4f, 3f, 4.5f);
            RemoveCollider(castle);
            MaterialBuilder.Paint(castle, "GhostShip", Palette.GhostShip);

            float[] masts = { 5f, -0.5f, -5.5f };
            float[] heights = { 11f, 13f, 9f };

            for (int i = 0; i < masts.Length; i++)
            {
                GameObject mast = EnsurePrimitiveChild(rig.transform, $"Mast{i + 1}", PrimitiveType.Cylinder);
                mast.transform.localPosition = new Vector3(0f, heights[i] * 0.5f, masts[i]);
                mast.transform.localScale = new Vector3(0.35f, heights[i] * 0.5f, 0.35f);
                RemoveCollider(mast);
                MaterialBuilder.Paint(mast, "GhostMast", Palette.GhostMast);

                BuildGhostSail(rig.transform, $"Sail{i + 1}", masts[i], heights[i]);
            }
        }

        /// <summary>
        /// Une voile en lambeaux : trois lés verticaux séparés par du vide, pendus à leur vergue.
        ///
        /// Trois lés et non une toile : c'est le vide entre eux qui fait le linceul. Une voile
        /// pleine, quelle que soit sa couleur, se lit comme une voile — et le vaisseau ne serait
        /// alors qu'un navire pâle.
        /// </summary>
        private static void BuildGhostSail(Transform rig, string name, float along, float mastHeight)
        {
            GameObject yard = EnsurePrimitiveChild(rig, $"{name}Yard", PrimitiveType.Cylinder);
            yard.transform.localPosition = new Vector3(0f, mastHeight * 0.78f, along);
            yard.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            yard.transform.localScale = new Vector3(0.22f, 3.4f, 0.22f);
            RemoveCollider(yard);
            MaterialBuilder.Paint(yard, "GhostMast", Palette.GhostMast);

            float[] strips = { -2.1f, 0f, 2.1f };
            float[] lengths = { 3.4f, 4.6f, 2.8f };

            for (int i = 0; i < strips.Length; i++)
            {
                GameObject strip = EnsurePrimitiveChild(rig, $"{name}Strip{i + 1}", PrimitiveType.Cube);
                strip.transform.localPosition = new Vector3(strips[i], mastHeight * 0.78f - lengths[i] * 0.5f, along);
                strip.transform.localScale = new Vector3(1.5f, lengths[i], 0.12f);
                RemoveCollider(strip);
                MaterialBuilder.Paint(strip, "GhostSail", Palette.GhostSail);
            }
        }

        /// <summary>Côté d'une salle d'échecs, murs compris.</summary>
        private const float ChessRoomSize = 16f;

        private const float ChessWallHeight = 5f;
        private const float ChessDoorWidth = 4f;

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

            int roomCount = EnemyPrefabBuilder.ChessProfiles.Length;
            StretchGround(new Vector3(0f, 0f, (roomCount - 1) * ChessRoomSize * 0.5f), new Vector3(3f, 1f, 10f));

            ChessRoom[] rooms = new ChessRoom[roomCount];

            for (int i = 0; i < rooms.Length; i++)
            {
                rooms[i] = BuildChessRoom(i);
            }

            EditorSerialization.SetArray(controller, "_rooms", rooms);
        }

        private static ChessRoom BuildChessRoom(int index)
        {
            EnemyPrefabBuilder.ChessProfile profile = EnemyPrefabBuilder.ChessProfiles[index];

            float centerZ = index * ChessRoomSize;
            float half = ChessRoomSize * 0.5f;
            float wallY = ChessWallHeight * 0.5f;
            bool isLast = index == EnemyPrefabBuilder.ChessProfiles.Length - 1;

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

            ChessPiece piece = BuildPiece(index, new Vector3(0f, 1f, centerZ + 3f));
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

            // L'alien mène son combat chez l'hôte seul, et sa course arrive chez les autres par la
            // réplication de sa transformation. Sans cette identité, chaque machine choisirait sa
            // cible et l'on verrait deux aliens fondre sur deux joueurs différents.
            MakeNetworkedEnemy(go);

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

        /// <summary>
        /// Pose la garde d'une salle, réglée sur son profil et raccordée au prefab dont naîtront
        /// ses doubles.
        ///
        /// Elle reste un objet de la scène : elle est là depuis le montage, sa salle la désigne
        /// déjà, et rien n'oblige à la faire naître. Ce qu'elle reçoit ici, c'est une identité
        /// réseau — sa pose voyage alors d'elle-même et l'hôte en fait autorité — et le renvoi vers
        /// son prefab, sans lequel un pion ne saurait pas se dédoubler pour toute la table.
        /// </summary>
        private static ChessPiece BuildPiece(int index, Vector3 position)
        {
            EnemyPrefabBuilder.ChessProfile profile = EnemyPrefabBuilder.ChessProfiles[index];
            GameObject go = EnsurePrimitive(profile.Name, PrimitiveType.Capsule, position);

            // La couleur qu'elle prend en armant son coup est la même que celle de l'alien : une
            // annonce ne vaut que si elle se lit pareil d'un niveau à l'autre.
            EnsureComponent<EnemyTelegraph>(go);

            ChessPiece piece = EnsureComponent<ChessPiece>(go);
            EnemyPrefabBuilder.ConfigurePiece(piece, profile);

            // Le prefab n'est chargé qu'ici, la scène des échecs étant ouverte depuis longtemps :
            // chargé avant elle, il deviendrait une référence morte qui s'écrirait « None » sans
            // erreur, et le pion cesserait de se dédoubler sans que rien ne le dise.
            EditorSerialization.SetReference(
                piece,
                "_clonePrefab",
                EnemyPrefabBuilder.Load(EnemyPrefabBuilder.ChessPieceName(index)));

            MakeNetworkedEnemy(go);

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

        /// <summary>
        /// Retire un enfant posé par un montage antérieur. Jumelle de <see cref="DestroyByName"/>
        /// pour ce qui pend sous un objet plutôt qu'à la racine : un morceau qu'on cesse de monter
        /// resterait sinon en place, et un modèle habillé le garderait planté dedans.
        /// </summary>
        private static void DestroyChild(Transform parent, string name)
        {
            Transform child = parent.Find(name);

            if (child != null)
            {
                Object.DestroyImmediate(child.gameObject);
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
