using System.Collections.Generic;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Cleaning
{
    /// <summary>
    /// Niveau du pool facile : nettoyer toutes les zones du château avant la fin du minuteur.
    /// Le plus simple des quatre, il sert de patron aux trois autres.
    ///
    /// Le compte des taches restantes n'est annoncé à personne, et c'est délibéré : les taches sont
    /// elles-mêmes répliquées, si bien que les deux machines comptent la même chose sans échanger un
    /// octet. Y ajouter un message aurait créé un second état à tenir d'accord avec le premier —
    /// pour rien. Seule la conclusion du niveau appartient à l'hôte.
    /// </summary>
    public class CleaningLevelController : LevelController
    {
        [Header("Objectif")]
        [Tooltip("Temps accordé pour tout nettoyer, en secondes.")]
        [SerializeField] private float _timeLimitSeconds = 120f;

        [Header("Peuplement")]
        [Tooltip("La tache à faire naître. Prefab réseau produit par la fabrique.")]
        [SerializeField] private GameObject _pilePrefab;

        [Tooltip("Les emplacements où les taches sont posées, une par emplacement.")]
        [SerializeField] private List<Transform> _spots = new List<Transform>();

        private readonly List<DustPile> _piles = new List<DustPile>();
        private float _timeLeft;

        /// <summary>
        /// Zones restant à nettoyer. Recomptées à la demande plutôt que tenues à jour : une tache
        /// faite est reprise par le simulateur, et une entrée morte est plus sûre qu'un compteur
        /// qu'il faudrait décrémenter au bon moment sur chacune des machines.
        /// </summary>
        public int Remaining
        {
            get
            {
                int left = 0;

                foreach (DustPile pile in _piles)
                {
                    if (pile != null && pile.IsAlive)
                    {
                        left++;
                    }
                }

                return left;
            }
        }

        public float TimeLeft => _timeLeft;

        protected override void OnEnable()
        {
            base.OnEnable();

            // Chez un client, les taches arrivent sans qu'il ait rien demandé : c'est le registre
            // des créatures qui l'en avertit, et c'est ainsi qu'il compte comme l'hôte.
            NetworkedEnemy.Appeared += OnEnemyAppeared;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            NetworkedEnemy.Appeared -= OnEnemyAppeared;
        }

        protected override void OnLevelStarted()
        {
            _piles.Clear();
            _timeLeft = _timeLimitSeconds;

            SpawnPiles();
            Recense();

            if (NetworkAuthority.IsHost && _piles.Count == 0)
            {
                // Une scène sans zone à nettoyer est un défaut de montage, pas une victoire. Un
                // client, lui, peut n'en voir aucune à cet instant : les siennes n'ont pas encore
                // traversé.
                Debug.LogWarning($"{nameof(CleaningLevelController)} : aucune zone à nettoyer dans la scène.");
                ReportFailure();
            }
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            foreach (DustPile pile in _piles)
            {
                if (pile != null)
                {
                    pile.Cleaned -= OnPileCleaned;
                }
            }

            _piles.Clear();
        }

        /// <summary>
        /// Pose une tache par emplacement. Sans effet chez un client : c'est l'hôte qui fait naître,
        /// et les taches des autres arrivent par le simulateur.
        /// </summary>
        private void SpawnPiles()
        {
            if (_pilePrefab == null)
            {
                Debug.LogWarning($"{nameof(CleaningLevelController)} : aucun prefab de tache, le château restera propre.", this);
                return;
            }

            foreach (Transform spot in _spots)
            {
                if (spot != null)
                {
                    NetSpawner.Spawn(_pilePrefab, spot.position, spot.rotation);
                }
            }
        }

        private void Recense()
        {
            foreach (DustPile pile in FindObjectsByType<DustPile>(FindObjectsSortMode.None))
            {
                Remember(pile);
            }
        }

        private void OnEnemyAppeared(NetworkedEnemy enemy)
        {
            if (enemy != null)
            {
                Remember(enemy.GetComponent<DustPile>());
            }
        }

        private void Remember(DustPile pile)
        {
            if (pile == null || _piles.Contains(pile))
            {
                return;
            }

            _piles.Add(pile);
            pile.Cleaned += OnPileCleaned;
        }

        private void Update()
        {
            if (!IsRunning)
            {
                return;
            }

            _timeLeft -= Time.deltaTime;

            // Le minuteur tourne partout pour que les deux écrans l'affichent, mais il ne conclut
            // rien chez un client : deux horloges ne tombent pas à zéro au même instant, et c'est
            // celle de l'hôte qui fait foi.
            if (_timeLeft <= 0f && NetworkAuthority.IsHost)
            {
                ReportFailure();
            }
        }

        private void OnPileCleaned(DustPile pile)
        {
            if (NetworkAuthority.IsHost && Remaining <= 0)
            {
                ReportSuccess();
            }
        }
    }
}
