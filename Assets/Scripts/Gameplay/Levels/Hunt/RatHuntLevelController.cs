using System.Collections.Generic;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Hunt
{
    /// <summary>
    /// Niveau du pool facile : vider la cave de ses rats avant la fin du minuteur.
    ///
    /// Il se joue comme le ménage — un compte à faire tomber à zéro, un temps pour le faire — mais
    /// il ne se gagne pas de la même façon. Une tache de poussière attend qu'on vienne la balayer ;
    /// un rat s'en va. Le minuteur n'y punit donc pas la lenteur mais la mauvaise arme et la
    /// mauvaise approche, ce qui en fait le premier niveau où le choix de l'armurerie se paie.
    ///
    /// Les rats ne sont plus posés dans la scène mais lâchés par l'hôte à l'ouverture, depuis un
    /// prefab réseau. Le compte, lui, se fait chez chacun : il suffit de recenser ce qui est en jeu,
    /// et ce qui est en jeu est déjà le même partout puisque c'est le simulateur qui le distribue.
    /// Rien n'a donc à voyager pour que les deux joueurs voient le même nombre — seule la conclusion
    /// appartient à l'hôte.
    /// </summary>
    public class RatHuntLevelController : LevelController
    {
        [Header("Objectif")]
        [Tooltip("Temps accordé pour vider la cave, en secondes.")]
        [SerializeField] private float _timeLimitSeconds = 150f;

        [Header("Peuplement")]
        [Tooltip("Le rat commun, qui détale. Prefab réseau produit par la fabrique.")]
        [SerializeField] private GameObject _ratPrefab;

        [Tooltip("Le rat enragé, qui vient de lui-même. Prefab réseau produit par la fabrique.")]
        [SerializeField] private GameObject _ragingRatPrefab;

        [Tooltip("Le rat toxique, dont la morsure empoisonne. Prefab réseau produit par la fabrique.")]
        [SerializeField] private GameObject _toxicRatPrefab;

        [Tooltip("L'alpha, qui entraîne les communs. Prefab réseau produit par la fabrique.")]
        [SerializeField] private GameObject _alphaRatPrefab;

        [Tooltip("Les terriers d'où ils sortent, un rat par terrier.")]
        [SerializeField] private List<Transform> _burrows = new List<Transform>();

        [Header("Composition de la meute")]
        [Tooltip("Chance qu'une visite compte un alpha. Un seul au plus, quel que soit le tirage.")]
        [SerializeField, Range(0f, 1f)] private float _alphaChance = 0.35f;

        [Tooltip("Part des terriers qui lâchent un enragé.")]
        [SerializeField, Range(0f, 1f)] private float _ragingShare = 0.2f;

        [Tooltip("Part des terriers qui lâchent un toxique.")]
        [SerializeField, Range(0f, 1f)] private float _toxicShare = 0.15f;

        private readonly List<EnemyHealth> _rats = new List<EnemyHealth>();
        private float _timeLeft;

        /// <summary>
        /// Rats restant à attraper. Recompté à la demande plutôt que tenu à jour : un rat vaincu
        /// est repris par le simulateur, et une entrée morte est plus fiable qu'un compteur qu'il
        /// faudrait décrémenter au bon moment sur chacune des machines.
        /// </summary>
        public int Remaining
        {
            get
            {
                int alive = 0;

                foreach (EnemyHealth rat in _rats)
                {
                    if (rat != null && rat.IsAlive)
                    {
                        alive++;
                    }
                }

                return alive;
            }
        }

        public float TimeLeft => _timeLeft;

        protected override void OnEnable()
        {
            base.OnEnable();

            // Chez un client, les rats arrivent sans qu'il ait rien demandé : c'est le registre des
            // créatures qui l'en avertit, et c'est ainsi qu'il compte la même chose que l'hôte.
            NetworkedEnemy.Appeared += OnEnemyAppeared;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            NetworkedEnemy.Appeared -= OnEnemyAppeared;
        }

        protected override void OnLevelStarted()
        {
            _rats.Clear();
            _timeLeft = _timeLimitSeconds;

            // La suite de hasard du niveau est ouverte ici, avant tout tirage : c'est elle qui rend
            // identiques, d'une machine à l'autre, tout ce que ce niveau tirera au sort.
            SessionRandom.BeginLevel(CatalogLevelId);

            SpawnRats();
            Recense();

            // Le constat de cave vide ne vaut que hors ligne, et c'est tout le défaut qu'il portait.
            //
            // Hors ligne, NetSpawner instancie sur-le-champ : le recensement qui suit voit les rats,
            // et une cave vide est bien un défaut de montage. En partie, non — le simulateur ne rend
            // pas la bête recensable dans l'image où on la lui demande. L'hôte recensait donc zéro
            // rat une fraction de seconde après les avoir tous lâchés, et prononçait l'échec
            // aussitôt : le niveau se terminait avant que le premier rat ne paraisse, ce qui se
            // voyait comme des rats qui n'apparaissent jamais.
            //
            // Ce qu'on perd : un montage fautif ne se signale plus par un échec immédiat en partie.
            // Ce qu'on gagne : le niveau se joue. Le validateur de montage couvre déjà le premier,
            // et il le couvre mieux — il le dit avant qu'on lance le jeu.
            if (NetworkAuthority.IsOffline && _rats.Count == 0)
            {
                Debug.LogWarning($"{nameof(RatHuntLevelController)} : aucun rat lâché dans la cave.");
                ReportFailure();
            }
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            _rats.Clear();
        }

        /// <summary>
        /// L'identifiant sous lequel ce niveau puise son hasard. Celui du catalogue quand la boucle
        /// l'a lancé, le nom de la scène quand on l'ouvre seule dans l'éditeur — où il n'y a pas de
        /// définition, et où le niveau doit rester jouable.
        /// </summary>
        private string CatalogLevelId => Definition != null ? Definition.Id : gameObject.scene.name;

        /// <summary>
        /// Lâche un rat par terrier, d'une espèce tirée au sort. Sans effet chez un client :
        /// <see cref="NetSpawner"/> ne fait naître que chez celui qui décide, et les rats des autres
        /// arrivent par le simulateur — espèce comprise, puisque l'espèce est écrite dans le prefab
        /// dont la bête naît et non posée après coup.
        ///
        /// L'alpha se tire une fois pour toute la cave et non terrier par terrier. Avec une chance
        /// par terrier, une cave de dix-huit terriers en aurait presque toujours eu un, et souvent
        /// trois : il aurait cessé d'être une rencontre pour devenir un ingrédient. Un seul tirage,
        /// et l'on a un alpha ou l'on n'en a pas — c'est ce qui fait que deux visites de ce niveau ne
        /// se racontent pas pareil.
        ///
        /// Tout cela puise dans la suite de hasard du niveau, ouverte au démarrage : elle est la
        /// même chez les deux joueurs. Qu'elle n'avance ici que chez l'hôte est sans conséquence —
        /// lui seul fait naître, et ce qui en sort part répliqué.
        /// </summary>
        private void SpawnRats()
        {
            if (_ratPrefab == null)
            {
                Debug.LogWarning($"{nameof(RatHuntLevelController)} : aucun prefab de rat, la cave restera vide.", this);
                return;
            }

            // Le terrier de l'alpha est choisi avant les autres pour qu'il ne dépende pas de leurs
            // tirages : la meute se compose autour de lui, jamais l'inverse.
            int alphaBurrow = _alphaRatPrefab != null && SessionRandom.Level.Chance(_alphaChance)
                ? SessionRandom.Level.Range(0, _burrows.Count)
                : -1;

            for (int i = 0; i < _burrows.Count; i++)
            {
                Transform burrow = _burrows[i];

                if (burrow != null)
                {
                    NetSpawner.Spawn(PickBreed(i == alphaBurrow), burrow.position);
                }
            }
        }

        /// <summary>
        /// Choisit le prefab que lâche un terrier.
        ///
        /// Le repli sur le commun n'est pas une précaution de style : une scène montée avant que ces
        /// espèces n'existent n'a que le prefab du rat ordinaire, et le niveau doit rester jouable
        /// telle quelle plutôt que de lâcher des bêtes manquantes. C'est la même règle que partout
        /// ici — ce qui n'a pas été monté ne casse pas ce qui l'a été.
        /// </summary>
        private GameObject PickBreed(bool isAlphaBurrow)
        {
            if (isAlphaBurrow)
            {
                return _alphaRatPrefab;
            }

            float draw = SessionRandom.Level.Range(0f, 1f);

            if (_ragingRatPrefab != null && draw < _ragingShare)
            {
                return _ragingRatPrefab;
            }

            if (_toxicRatPrefab != null && draw < _ragingShare + _toxicShare)
            {
                return _toxicRatPrefab;
            }

            return _ratPrefab;
        }

        /// <summary>Recense les rats déjà en jeu, ceux que l'hôte vient de lâcher comme les autres.</summary>
        private void Recense()
        {
            foreach (Rat rat in FindObjectsByType<Rat>(FindObjectsSortMode.None))
            {
                Remember(rat.GetComponent<EnemyHealth>());
            }
        }

        private void OnEnemyAppeared(NetworkedEnemy enemy)
        {
            if (enemy != null && enemy.GetComponent<Rat>() != null)
            {
                Remember(enemy.GetComponent<EnemyHealth>());
            }
        }

        private void Remember(EnemyHealth health)
        {
            // Les rats sont recensés par ce qu'ils portent et non par leur composant de conduite :
            // c'est leur barre de vie qui annonce leur chute, et c'est elle qu'il faut écouter.
            if (health == null || _rats.Contains(health))
            {
                return;
            }

            _rats.Add(health);
            health.Defeated += OnRatCaught;
        }

        private void Update()
        {
            if (!IsRunning)
            {
                return;
            }

            _timeLeft -= Time.deltaTime;

            // Le minuteur tourne partout pour que les deux écrans l'affichent, mais lui non plus ne
            // conclut rien chez un client : deux horloges ne tombent pas à zéro au même instant, et
            // c'est celle de l'hôte qui fait foi.
            if (_timeLeft <= 0f && NetworkAuthority.IsHost)
            {
                ReportFailure();
            }
        }

        private void OnRatCaught(EnemyHealth rat)
        {
            // Un client voit tomber les mêmes rats, mais ne conclut rien : l'issue d'un niveau se
            // prononce une seule fois pour toute l'équipe, et c'est l'hôte qui la prononce.
            if (NetworkAuthority.IsHost && Remaining <= 0)
            {
                ReportSuccess();
            }
        }
    }
}
