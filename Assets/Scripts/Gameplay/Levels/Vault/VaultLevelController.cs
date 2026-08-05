using System.Collections.Generic;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using Donjon.Gameplay.Levels.Alien;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Vault
{
    /// <summary>
    /// Niveau du pool difficile : ressortir d'un dédale immense, en s'y équipant de ce qu'on y
    /// trouve.
    ///
    /// Il n'y a rien à abattre pour en sortir, et c'est ce qui le distingue des trois autres
    /// difficiles : ce qu'il oppose à l'équipe est le plan lui-même. Un dédale de quinze cases de
    /// côté ne se retient pas, se retraverse mal, et sépare une équipe qui se disperse — trois
    /// choses qu'aucun combat n'avait encore demandées.
    ///
    /// Les coffres sont ce qui rend l'exploration payante plutôt que perdue. Sans eux, s'écarter du
    /// chemin le plus court n'aurait aucune raison d'être, et le niveau se jouerait en longeant un
    /// mur jusqu'à la sortie. Avec eux, chaque détour est un pari : du temps et du risque contre
    /// une trouvaille qu'on ne connaît pas d'avance.
    ///
    /// Le dédale est creusé à chaque visite : c'est le même générateur que la chasse de l'alien, et
    /// pour la même raison — un plan dessiné une fois s'apprend, et ne se perd plus.
    /// </summary>
    public class VaultLevelController : LevelController
    {
        [Header("Dédale")]
        [SerializeField] private AlienMaze _maze;

        [Tooltip("Le coffre à recopier, tenu éteint dans la scène.")]
        [SerializeField] private GameObject _chestTemplate;

        [Tooltip("Nombre de coffres semés dans le dédale.")]
        [SerializeField] private int _chestCount = 8;

        [Header("Objectif")]
        [Tooltip("Distance à laquelle la sortie est considérée atteinte.")]
        [SerializeField] private float _exitReach = 3.5f;

        private readonly List<GameObject> _chests = new List<GameObject>();
        private int _chestsOpened;

        /// <summary>Coffres ouverts depuis le début de la descente.</summary>
        public int ChestsOpened => _chestsOpened;

        public int ChestCount => _chests.Count;

        protected override void OnLevelStarted()
        {
            if (_maze == null)
            {
                Debug.LogWarning($"{nameof(VaultLevelController)} : aucun dédale monté.");
                ReportFailure();
                return;
            }

            _chestsOpened = 0;
            _maze.Generate(Random.Range(int.MinValue, int.MaxValue));
            ScatterChests();
            MovePlayersToEntrance();
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            foreach (GameObject chest in _chests)
            {
                if (chest != null)
                {
                    Destroy(chest);
                }
            }

            _chests.Clear();
            _maze?.Clear();
        }

        private void Update()
        {
            if (!IsRunning || _maze == null || !_maze.IsBuilt)
            {
                return;
            }

            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player != null && !player.IsDowned && _maze.HasReachedExit(player.transform.position))
                {
                    ReportSuccess();
                    return;
                }
            }
        }

        /// <summary>
        /// Sème les coffres dans les cases du dédale, jamais deux dans la même.
        ///
        /// Ni à l'entrée ni à la sortie : un coffre posé sur le chemin obligé serait ramassé par
        /// tout le monde sans avoir rien coûté, et c'est le détour qu'on veut faire payer.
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
                int index = Random.Range(0, cells.Count);
                GameObject chest = Instantiate(_chestTemplate, cells[index] + Vector3.up * 0.5f, Quaternion.identity);
                chest.name = $"Coffre {i + 1}";
                chest.SetActive(true);
                cells.RemoveAt(index);

                Chest component = chest.GetComponent<Chest>();

                if (component != null)
                {
                    component.Opened += OnChestOpened;
                }

                _chests.Add(chest);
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
