using System.Collections.Generic;
using Donjon.Core.Net;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Alien
{
    /// <summary>
    /// Le dédale de la chasse, creusé au moment où elle commence.
    ///
    /// Généré et non monté : c'est la seule partie du jeu que le montage ne peut pas produire, et
    /// pour une raison de fond. Un labyrinthe dessiné une fois se retient — à la deuxième visite,
    /// l'équipe ne fuit plus, elle emprunte un chemin qu'elle connaît. Un labyrinthe tiré à chaque
    /// chasse ne se retient pas, et c'est ce qui fait que la phase reste une fuite.
    ///
    /// Le creusement est un parcours en profondeur : on part d'une case, on va chez une voisine non
    /// visitée en abattant le mur entre les deux, et on revient sur ses pas quand on est coincé.
    /// Le résultat est un labyrinthe parfait — un seul chemin entre deux cases quelconques, aucune
    /// boucle — ce qui garantit qu'une sortie existe sans avoir à la vérifier.
    /// </summary>
    public class AlienMaze : MonoBehaviour
    {
        [Header("Grille")]
        [SerializeField] private int _columns = 7;
        [SerializeField] private int _rows = 7;

        [Tooltip("Côté d'une case. Assez large pour qu'on y coure, assez étroit pour qu'on y soit rattrapé.")]
        [SerializeField] private float _cellSize = 6f;

        [Header("Murs")]
        [SerializeField] private float _wallHeight = 5f;
        [SerializeField] private float _wallThickness = 0.6f;
        [SerializeField] private Material _wallMaterial;
        [SerializeField] private Material _floorMaterial;

        [Tooltip("Pose un plancher sous le dédale. À décocher là où la scène en fournit déjà un.")]
        [SerializeField] private bool _buildFloor = true;

        [Header("Sortie")]
        [Tooltip("Distance à laquelle la sortie est considérée atteinte.")]
        [SerializeField] private float _exitReach = 3f;

        [Tooltip("Hauteur de la lueur de sortie. Au-dessus des murs, sans quoi elle ne se voit pas.")]
        [SerializeField] private float _exitBeaconHeight = 7f;

        [Tooltip("Portée de la lueur. Large : elle doit se deviner de plusieurs couloirs.")]
        [SerializeField] private float _exitBeaconRange = 46f;

        [Tooltip("Couleur de la lueur de sortie.")]
        [SerializeField] private Color _exitBeaconColor = new Color(0.55f, 0.95f, 0.7f);

        private readonly List<GameObject> _built = new List<GameObject>();

        /// <summary>Murs entre deux cases voisines en colonne : _wallEast[c, r] sépare (c,r) de (c+1,r).</summary>
        private bool[,] _wallEast;

        /// <summary>Murs entre deux cases voisines en rangée : _wallNorth[c, r] sépare (c,r) de (c,r+1).</summary>
        private bool[,] _wallNorth;

        private bool _isBuilt;

        /// <summary>Là où l'équipe entre, au coin le plus proche de l'origine du dédale.</summary>
        public Vector3 EntrancePosition => CellCenter(0, 0);

        /// <summary>Là où elle doit ressortir, au coin opposé.</summary>
        public Vector3 ExitPosition => CellCenter(_columns - 1, _rows - 1);

        /// <summary>Le fond du dédale, où l'on lâche ce qui chasse : le plus loin de l'entrée.</summary>
        public Vector3 HunterStart => CellCenter(_columns - 1, 0);

        public bool IsBuilt => _isBuilt;

        /// <summary>
        /// Creuse un dédale. La graine est reçue plutôt que tirée ici, et c'est ce qui met deux
        /// joueurs dans le même plan : le tracé est <b>reproduit</b> de part et d'autre, jamais
        /// transmis — deux cent vingt-cinq cases de couloirs coûteraient bien plus cher à envoyer
        /// que les quatre octets dont elles descendent.
        /// </summary>
        public void Generate(int seed)
        {
            Clear();

            _columns = Mathf.Max(2, _columns);
            _rows = Mathf.Max(2, _rows);

            // Le tirage vient de la suite de la partie et non de celle du moteur : celui de
            // <c>System.Random</c> n'est défini par aucun contrat — deux exécutions ne sont tenues
            // d'en tirer la même chose que sur la même version du même moteur — quand celui-ci
            // l'est au bit près. C'est toute la différence entre un dédale reproductible et un
            // dédale qui se trouve être le même la plupart du temps.
            Carve(new SessionRandom(seed));
            BuildFloor();
            BuildWalls();
            BuildExitBeacon();
            _isBuilt = true;
        }

        /// <summary>
        /// Une lueur au-dessus de la case de sortie, visible par-dessus les murs.
        ///
        /// Sans elle, la chasse n'a pas de but visible. L'alien s'y terre sans rien tenter — c'est
        /// sa conduite pendant cette phase, et elle est voulue — si bien que le dédale ne dit rien
        /// de ce qu'on y cherche : deux cent vingt-cinq cases de couloirs identiques, aucune raison
        /// d'aller à droite plutôt qu'à gauche, et une équipe qui tourne en rond finit par croire
        /// que le niveau s'est arrêté. C'est le même remède que le trésor du dédale aux coffres, et
        /// pour la même raison — une lueur au bout d'un couloir est la seule chose qui distingue la
        /// bonne direction sans rien afficher ni expliquer.
        ///
        /// Elle est portée assez haut pour dépasser les cloisons : au ras du sol, elle n'éclairerait
        /// que la case où elle se trouve, c'est-à-dire celle qu'on a déjà trouvée.
        /// </summary>
        private void BuildExitBeacon()
        {
            GameObject beacon = new GameObject("MazeExitBeacon");
            beacon.transform.SetParent(transform, false);
            beacon.transform.position = ExitPosition + Vector3.up * _exitBeaconHeight;

            Light light = beacon.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = _exitBeaconColor;
            light.range = _exitBeaconRange;
            light.intensity = 4f;
            light.shadows = LightShadows.None;

            // Recensée avec le reste du dédale : elle disparaît quand il s'efface, sans quoi la
            // salle du combat final resterait éclairée par une sortie qui n'existe plus.
            _built.Add(beacon);
        }

        /// <summary>Efface le dédale. La chasse finie, il n'a plus rien à faire dans la scène.</summary>
        public void Clear()
        {
            foreach (GameObject piece in _built)
            {
                if (piece != null)
                {
                    Destroy(piece);
                }
            }

            _built.Clear();
            _isBuilt = false;
        }

        /// <summary>
        /// Le centre de chaque case, pour qui veut semer quelque chose dans le dédale. Rendus dans
        /// l'ordre de la grille : c'est à l'appelant de tirer au sort ce qu'il en fait, le dédale
        /// ne connaît que sa géométrie.
        /// </summary>
        public IEnumerable<Vector3> CellCenters()
        {
            for (int c = 0; c < _columns; c++)
            {
                for (int r = 0; r < _rows; r++)
                {
                    yield return CellCenter(c, r);
                }
            }
        }

        /// <summary>Vrai quand la position donnée est arrivée à la sortie.</summary>
        public bool HasReachedExit(Vector3 position)
        {
            if (!_isBuilt)
            {
                return false;
            }

            Vector3 delta = position - ExitPosition;
            delta.y = 0f;
            return delta.magnitude <= _exitReach;
        }

        /// <summary>
        /// Abat les murs le long d'un parcours en profondeur. La pile remplace la récursion :
        /// un dédale de quelques centaines de cases creuserait autrement une pile d'appels
        /// aussi profonde que lui.
        /// </summary>
        private void Carve(SessionRandom random)
        {
            _wallEast = new bool[_columns, _rows];
            _wallNorth = new bool[_columns, _rows];
            bool[,] visited = new bool[_columns, _rows];

            for (int c = 0; c < _columns; c++)
            {
                for (int r = 0; r < _rows; r++)
                {
                    _wallEast[c, r] = true;
                    _wallNorth[c, r] = true;
                }
            }

            Stack<Vector2Int> path = new Stack<Vector2Int>();
            Vector2Int current = Vector2Int.zero;
            visited[0, 0] = true;
            path.Push(current);

            List<Vector2Int> candidates = new List<Vector2Int>(4);

            while (path.Count > 0)
            {
                current = path.Peek();
                candidates.Clear();

                AddIfUnvisited(candidates, visited, current.x + 1, current.y);
                AddIfUnvisited(candidates, visited, current.x - 1, current.y);
                AddIfUnvisited(candidates, visited, current.x, current.y + 1);
                AddIfUnvisited(candidates, visited, current.x, current.y - 1);

                if (candidates.Count == 0)
                {
                    path.Pop();
                    continue;
                }

                Vector2Int next = candidates[random.Next(candidates.Count)];
                OpenBetween(current, next);
                visited[next.x, next.y] = true;
                path.Push(next);
            }
        }

        private void AddIfUnvisited(List<Vector2Int> candidates, bool[,] visited, int c, int r)
        {
            if (c >= 0 && c < _columns && r >= 0 && r < _rows && !visited[c, r])
            {
                candidates.Add(new Vector2Int(c, r));
            }
        }

        /// <summary>Abat le mur qui sépare deux cases voisines, quel que soit leur ordre.</summary>
        private void OpenBetween(Vector2Int a, Vector2Int b)
        {
            if (a.x != b.x)
            {
                _wallEast[Mathf.Min(a.x, b.x), a.y] = false;
                return;
            }

            _wallNorth[a.x, Mathf.Min(a.y, b.y)] = false;
        }

        /// <summary>
        /// Pose un plancher sous le dédale, quand la scène n'en a pas déjà un.
        ///
        /// Deux planchers exactement à la même hauteur se disputeraient chaque pixel de sol, et le
        /// dédale scintillerait à chaque pas — mieux vaut n'en poser qu'un.
        /// </summary>
        private void BuildFloor()
        {
            if (!_buildFloor)
            {
                return;
            }

            float width = _columns * _cellSize;
            float depth = _rows * _cellSize;

            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
            floor.name = "MazeFloor";
            floor.transform.SetParent(transform, false);
            floor.transform.localPosition = new Vector3(width * 0.5f, -0.5f, depth * 0.5f);
            floor.transform.localScale = new Vector3(width, 1f, depth);

            // Le sol du dédale compte comme un sol : sans cette couche, la sphère sous les pieds
            // ne rencontre rien et l'équipe traverse la chasse sans pouvoir sauter.
            int ground = LayerMask.NameToLayer("Ground");

            if (ground >= 0)
            {
                floor.layer = ground;
            }

            Paint(floor, _floorMaterial);
            _built.Add(floor);
        }

        private void BuildWalls()
        {
            float thickness = _wallThickness;
            float span = _cellSize + thickness;

            for (int c = 0; c < _columns; c++)
            {
                for (int r = 0; r < _rows; r++)
                {
                    if (c < _columns - 1 && _wallEast[c, r])
                    {
                        AddWall(
                            new Vector3((c + 1) * _cellSize, _wallHeight * 0.5f, (r + 0.5f) * _cellSize),
                            new Vector3(thickness, _wallHeight, span));
                    }

                    if (r < _rows - 1 && _wallNorth[c, r])
                    {
                        AddWall(
                            new Vector3((c + 0.5f) * _cellSize, _wallHeight * 0.5f, (r + 1) * _cellSize),
                            new Vector3(span, _wallHeight, thickness));
                    }
                }
            }

            BuildBorder(thickness, span);
        }

        /// <summary>
        /// Ferme le pourtour, en laissant deux trous : l'entrée au coin d'arrivée, la sortie au coin
        /// opposé. Ils sont percés dans le mur plutôt que posés comme portes — une ouverture qu'on
        /// voit de loin est ce qui fait courir vers elle.
        /// </summary>
        private void BuildBorder(float thickness, float span)
        {
            float width = _columns * _cellSize;
            float depth = _rows * _cellSize;

            for (int c = 0; c < _columns; c++)
            {
                if (c != 0)
                {
                    AddWall(new Vector3((c + 0.5f) * _cellSize, _wallHeight * 0.5f, 0f), new Vector3(span, _wallHeight, thickness));
                }

                if (c != _columns - 1)
                {
                    AddWall(new Vector3((c + 0.5f) * _cellSize, _wallHeight * 0.5f, depth), new Vector3(span, _wallHeight, thickness));
                }
            }

            for (int r = 0; r < _rows; r++)
            {
                AddWall(new Vector3(0f, _wallHeight * 0.5f, (r + 0.5f) * _cellSize), new Vector3(thickness, _wallHeight, span));
                AddWall(new Vector3(width, _wallHeight * 0.5f, (r + 0.5f) * _cellSize), new Vector3(thickness, _wallHeight, span));
            }
        }

        private void AddWall(Vector3 localPosition, Vector3 scale)
        {
            GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "MazeWall";
            wall.transform.SetParent(transform, false);
            wall.transform.localPosition = localPosition;
            wall.transform.localScale = scale;

            Paint(wall, _wallMaterial);
            _built.Add(wall);
        }

        private static void Paint(GameObject go, Material material)
        {
            if (material == null)
            {
                return;
            }

            Renderer renderer = go.GetComponent<Renderer>();

            if (renderer != null)
            {
                renderer.sharedMaterial = material;
            }
        }

        /// <summary>Le centre d'une case, en repère du monde.</summary>
        private Vector3 CellCenter(int column, int row)
        {
            return transform.TransformPoint(new Vector3((column + 0.5f) * _cellSize, 0f, (row + 0.5f) * _cellSize));
        }
    }
}
