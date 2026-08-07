using System.Collections.Generic;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using Donjon.Core.Net;
using Donjon.Gameplay.Levels.Alien;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Vault
{
    /// <summary>
    /// Niveau du pool difficile : ressortir d'un dédale immense, en s'y équipant de ce qu'on y
    /// trouve.
    ///
    /// Rien n'est à abattre pour en atteindre le fond, et c'est ce qui le distingue des trois autres
    /// difficiles : ce qu'il oppose à l'équipe est le plan lui-même. Un dédale de quinze cases de
    /// côté ne se retient pas, se retraverse mal, et sépare une équipe qui se disperse — trois
    /// choses qu'aucun combat n'avait encore demandées.
    ///
    /// Le trésor du fond n'est pas la sortie, c'est l'appât : l'atteindre fait tomber les murs et
    /// lâche le minotaure dans la salle nue qu'ils laissent. Le niveau se joue donc en deux temps
    /// qui ne demandent pas la même chose — traverser sans se perdre, puis se battre à découvert
    /// avec ce que les coffres ont donné en chemin.
    ///
    /// Les coffres sont ce qui rend l'exploration payante plutôt que perdue. Sans eux, s'écarter du
    /// chemin le plus court n'aurait aucune raison d'être, et le niveau se jouerait en longeant un
    /// mur jusqu'à la sortie. Avec eux, chaque détour est un pari : du temps et du risque contre
    /// une trouvaille qu'on ne connaît pas d'avance.
    ///
    /// Le dédale est creusé à chaque visite : c'est le même générateur que la chasse de l'alien, et
    /// pour la même raison — un plan dessiné une fois s'apprend, et ne se perd plus.
    ///
    /// Des géants y rôdent, et ils ne gardent rien. Ils sont trop lents pour rattraper qui les voit
    /// venir et trop larges pour qu'on les contourne dans un couloir : les croiser ne demande pas de
    /// se battre, cela demande de faire demi-tour, c'est-à-dire de refaire du chemin. C'est la seule
    /// chose qu'un dédale puisse vraiment coûter, et ils sont là pour la faire payer.
    ///
    /// À plusieurs, le niveau se répartit en trois régimes, et la ligne de partage n'est pas où on
    /// l'attendrait. Ce qui se <b>reproduit</b> — le plan, l'emplacement des coffres, celui des
    /// géants — descend de la graine du niveau et se rebâtit à l'identique de chaque côté, sans
    /// qu'un octet ne circule. Ce qui se <b>simule</b> — la ronde des géants — n'a lieu que chez
    /// l'hôte, dont la pose voyage. Ce qui se <b>récolte</b>, enfin, n'appartient qu'à celui qui
    /// l'ouvre : c'est la seule exception du chantier, et elle est écrite dans <see cref="Chest"/>.
    /// </summary>
    public class VaultLevelController : LevelController
    {
        [Header("Dédale")]
        [SerializeField] private AlienMaze _maze;

        [Tooltip("Le coffre à recopier, tenu éteint dans la scène.")]
        [SerializeField] private GameObject _chestTemplate;

        [Tooltip("Nombre de coffres semés dans le dédale.")]
        [SerializeField] private int _chestCount = 8;

        [Header("Géants")]
        [Tooltip("Le prefab du géant. C'est l'hôte qui le fait naître, et les autres le reçoivent.")]
        [SerializeField] private GameObject _beastTemplate;

        [Tooltip("Nombre de géants lâchés dans le dédale.")]
        [SerializeField] private int _beastCount = 4;

        [Tooltip("Cases de dédale à laisser libres autour de l'entrée : de quoi ne pas naître au contact.")]
        [SerializeField] private float _beastSafeDistance = 18f;

        [Header("Objectif")]
        [Tooltip("Le trésor posé à la sortie, recopié à chaque plan tiré.")]
        [SerializeField] private GameObject _treasureTemplate;

        // La distance à laquelle la sortie compte pour atteinte n'est pas réglée ici : c'est le
        // dédale qui la porte, et lui seul qui répond à la question. Ce niveau en gardait une copie
        // que personne ne lisait — deux réglages pour une même mesure, dont l'un pouvait mentir.

        [Header("Minotaure")]
        [Tooltip("Ce qui attendait au bout. Éteint jusqu'à ce que le dédale tombe.")]
        [SerializeField] private AdaptiveAlien _minotaur;

        [Tooltip("Temps laissé entre la chute des murs et l'entrée du minotaure.")]
        [SerializeField] private float _minotaurDelaySeconds = 2f;

        private readonly List<GameObject> _chests = new List<GameObject>();
        private readonly List<GameObject> _beasts = new List<GameObject>();
        private GameObject _treasure;
        private Vector3 _arenaCenter;
        private float _minotaurEntersAt;
        private int _chestsOpened;
        private bool _isMinotaurFight;

        /// <summary>Coffres ouverts depuis le début de la descente.</summary>
        public int ChestsOpened => _chestsOpened;

        public int ChestCount => _chests.Count;

        /// <summary>Vrai une fois les murs tombés, quand il ne reste que le minotaure.</summary>
        public bool IsMinotaurFight => _isMinotaurFight;

        protected override void OnLevelStarted()
        {
            if (_maze == null)
            {
                Debug.LogWarning($"{nameof(VaultLevelController)} : aucun dédale monté.");
                ReportFailure();
                return;
            }

            _chestsOpened = 0;
            _isMinotaurFight = false;

            if (_minotaur != null)
            {
                // Il attend hors jeu : posé éveillé, il traverserait les murs du dédale — rien ne
                // l'y retient — et viendrait chercher l'équipe au premier couloir.
                _minotaur.gameObject.SetActive(false);
                _minotaur.Defeated += OnMinotaurDefeated;
            }

            // La suite de hasard du niveau est ouverte avant tout tirage. Tout ce qui suit y puise
            // dans le même ordre sur chaque machine — le plan, puis les coffres, puis les géants —
            // et c'est cet ordre, autant que la graine, qui fait que les deux équipiers descendent
            // le même dédale. Ajouter un tirage entre deux de ces appels les décalerait tous.
            SessionRandom.BeginLevel(Definition != null ? Definition.Id : gameObject.scene.name);

            _maze.Generate(SessionRandom.Level.Next(int.MaxValue));
            PlaceTreasure();
            ScatterChests();
            ScatterBeasts();
            MovePlayersToEntrance();
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            Clear(_chests);
            Clear(_beasts);

            if (_treasure != null)
            {
                NetSpawner.Despawn(_treasure);
                _treasure = null;
            }

            if (_minotaur != null)
            {
                _minotaur.Defeated -= OnMinotaurDefeated;
            }

            _maze?.Clear();
        }

        /// <summary>
        /// Reprend ce que le niveau a semé. Par le service de naissance et non par une destruction
        /// directe : ce qui est né de l'hôte doit mourir de lui, sinon un géant repris chez celui
        /// qui décide continuerait de rôder chez les autres. Chez un client la liste est vide, et
        /// c'est normal — il n'a rien créé, il a tout reçu.
        /// </summary>
        private void Clear(List<GameObject> spawned)
        {
            foreach (GameObject go in spawned)
            {
                if (go != null)
                {
                    NetSpawner.Despawn(go);
                }
            }

            spawned.Clear();
        }

        private void Update()
        {
            if (!IsRunning)
            {
                return;
            }

            if (_isMinotaurFight)
            {
                // L'entrée est retardée de quelques secondes : les murs viennent de tomber, la
                // salle apparaît d'un coup, et il faut ce temps-là pour comprendre où l'on est
                // avant d'avoir à s'en servir.
                if (_minotaur != null && !_minotaur.gameObject.activeSelf && Time.time >= _minotaurEntersAt)
                {
                    ReleaseMinotaur();
                }

                return;
            }

            if (_maze == null || !_maze.IsBuilt)
            {
                return;
            }

            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player != null && !player.IsDowned && _maze.HasReachedExit(player.transform.position))
                {
                    BeginMinotaurFight();
                    return;
                }
            }
        }

        /// <summary>
        /// Abat le dédale et annonce le minotaure.
        ///
        /// Le trésor n'était pas la sortie, il était l'appât. Atteindre le fond fait tomber les
        /// murs d'un coup : les quatre-vingt-dix unités de couloirs deviennent une salle nue, et ce
        /// qu'on a passé le niveau à éviter n'a soudain plus rien derrière quoi se cacher. C'est le
        /// même retournement que la muraille du colisée, à ceci près qu'ici c'est le niveau qui
        /// disparaît, et non l'adversaire qui entre.
        ///
        /// Les géants s'en vont avec les murs. Quatre montagnes lentes dans un couloir sont un
        /// obstacle ; les mêmes en terrain découvert autour d'un boss ne seraient qu'une mêlée
        /// confuse, et le dernier temps du niveau appartient au minotaure.
        /// </summary>
        private void BeginMinotaurFight()
        {
            _isMinotaurFight = true;
            _arenaCenter = _maze.ExitPosition;

            Clear(_beasts);
            Clear(_chests);
            _maze.Clear();

            if (_minotaur == null)
            {
                // Un dédale sans minotaure se gagne à la sortie plutôt que de rester ouvert : mieux
                // vaut un niveau qui s'achève trop tôt qu'un niveau dont on ne sort pas.
                Debug.LogWarning($"{nameof(VaultLevelController)} : aucun minotaure monté, la sortie suffit à gagner.");
                ReportSuccess();
                return;
            }

            _minotaurEntersAt = Time.time + _minotaurDelaySeconds;
        }

        /// <summary>
        /// Lâche le minotaure au milieu de ce qui fut le dédale.
        ///
        /// Au centre et non sur l'équipe : il faut qu'il vienne, et qu'on le voie venir. Ses points
        /// de vie suivent l'effectif comme partout ailleurs, et se fixent à son entrée — c'est le
        /// moment où l'on sait combien d'équipiers ont survécu au plan pour l'accueillir.
        /// </summary>
        private void ReleaseMinotaur()
        {
            Vector3 center = _maze != null
                ? (_maze.EntrancePosition + _arenaCenter) * 0.5f
                : _arenaCenter;

            _minotaur.transform.position = center + Vector3.up * _minotaur.transform.localScale.y;
            _minotaur.gameObject.SetActive(true);
            _minotaur.ApplyTeamScaling();
        }

        private void OnMinotaurDefeated(AdaptiveAlien minotaur)
        {
            ReportSuccess();
        }

        /// <summary>
        /// Sème les coffres dans les cases du dédale, jamais deux dans la même.
        ///
        /// Ni à l'entrée ni à la sortie : un coffre posé sur le chemin obligé serait ramassé par
        /// tout le monde sans avoir rien coûté, et c'est le détour qu'on veut faire payer.
        ///
        /// Les cases sont tirées de la suite du niveau, si bien que les deux équipiers trouvent les
        /// mêmes coffres aux mêmes endroits sans qu'un seul octet ne l'annonce. Ce qu'ils y
        /// prennent, en revanche, reste l'affaire de chacun : voir <see cref="Chest"/>.
        /// </summary>
        private void ScatterChests()
        {
            if (_chestTemplate == null)
            {
                Debug.LogWarning($"{nameof(VaultLevelController)} : aucun modèle de coffre, le dédale sera vide.");
                return;
            }

            List<Vector3> cells = new List<Vector3>(_maze.CellCenters());
            cells.Remove(_maze.EntrancePosition);
            cells.Remove(_maze.ExitPosition);

            int count = Mathf.Min(_chestCount, cells.Count);

            for (int i = 0; i < count; i++)
            {
                int index = SessionRandom.Level.Next(cells.Count);
                GameObject chest = NetSpawner.Spawn(_chestTemplate, cells[index] + Vector3.up * 0.5f);
                cells.RemoveAt(index);

                if (chest == null)
                {
                    continue;
                }

                chest.name = $"Coffre {i + 1}";

                Chest component = chest.GetComponent<Chest>();

                if (component != null)
                {
                    component.Opened += OnChestOpened;
                }

                _chests.Add(chest);
            }
        }

        /// <summary>
        /// Pose le trésor à la sortie.
        ///
        /// Le dédale s'achevait sur une case vide : on en sortait sans savoir qu'on y était, et
        /// rien, de loin, ne distinguait la bonne direction d'une autre. Le trésor est ce repère —
        /// une masse d'or qui éclaire son couloir et qu'on aperçoit deux tournants avant d'y être.
        /// Il ne se ramasse pas et ne s'ouvre pas : l'atteindre est déjà l'objectif du niveau, et
        /// lui demander un geste de plus ne ferait qu'ajouter une touche à presser sur une victoire
        /// déjà acquise.
        /// </summary>
        private void PlaceTreasure()
        {
            if (_treasureTemplate == null)
            {
                Debug.LogWarning($"{nameof(VaultLevelController)} : aucun trésor monté, la sortie ne se verra pas.");
                return;
            }

            _treasure = NetSpawner.Spawn(_treasureTemplate, _maze.ExitPosition);

            if (_treasure != null)
            {
                _treasure.name = "Trésor";
            }
        }

        /// <summary>
        /// Lâche les géants dans les cases du dédale, loin de l'entrée.
        ///
        /// Loin, parce qu'un géant né dans le premier couloir prendrait l'équipe avant qu'elle
        /// n'ait vu à quoi elle a affaire — et parce que le dédale doit d'abord se laisser explorer
        /// pour que le tomber dessus signifie quelque chose.
        ///
        /// Les cases sont tirées de la suite du niveau sur chaque machine, mais la naissance
        /// n'appartient qu'à l'hôte : le tirage a lieu partout pour que la suite avance du même pas
        /// des deux côtés, et le géant, lui, ne paraît qu'une fois. Sauter le tirage chez un client
        /// décalerait tout ce que le niveau tirerait ensuite.
        /// </summary>
        private void ScatterBeasts()
        {
            if (_beastTemplate == null || _beastCount <= 0)
            {
                return;
            }

            List<Vector3> cells = new List<Vector3>();

            foreach (Vector3 cell in _maze.CellCenters())
            {
                if (Vector3.Distance(cell, _maze.EntrancePosition) >= _beastSafeDistance)
                {
                    cells.Add(cell);
                }
            }

            int count = Mathf.Min(_beastCount, cells.Count);

            for (int i = 0; i < count; i++)
            {
                int index = SessionRandom.Level.Next(cells.Count);

                // Le géant est posé à mi-hauteur de son corps : rien ne le fait tomber — il écrit sa
                // position sans passer par la physique — et celle qu'on lui donne est définitive.
                GameObject beast = NetSpawner.Spawn(
                    _beastTemplate,
                    cells[index] + Vector3.up * _beastTemplate.transform.localScale.y);

                cells.RemoveAt(index);

                if (beast == null)
                {
                    continue;
                }

                beast.name = $"Géant {i + 1}";
                _beasts.Add(beast);
            }
        }

        /// <summary>
        /// Pose l'équipe à l'entrée. C'est le seul niveau qui la transporte, et il n'a pas le
        /// choix : le dédale n'existe pas avant que la partie ne commence, et son entrée non plus.
        /// </summary>
        private void MovePlayersToEntrance()
        {
            int index = 0;

            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player == null)
                {
                    continue;
                }

                float angle = index * 90f * Mathf.Deg2Rad;
                Vector3 spread = index == 0 ? Vector3.zero : new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * 1.4f;

                player.transform.position = _maze.EntrancePosition + spread + Vector3.up * 1.2f;
                index++;
            }
        }

        private void OnChestOpened(Chest chest, PowerUpKind found)
        {
            _chestsOpened++;
        }
    }
}
