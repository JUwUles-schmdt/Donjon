using System;
using System.Collections.Generic;
using UnityEngine;

namespace Donjon.Gameplay.Combat
{
    /// <summary>
    /// Lâche des ennemis par fournées et dit quand la fournée est tombée.
    ///
    /// Deux niveaux en ont besoin pour des raisons opposées — le convoi, où les vagues arrivent
    /// parce qu'on avance, et le colisée, où elles arrivent parce que la précédente est finie — et
    /// c'est justement pour cela qu'il ne décide de rien : il ne sait ni quand lâcher, ni combien,
    /// ni ce que la fin d'une fournée doit déclencher. Il recopie, il compte, il annonce.
    ///
    /// Les modèles sont recopiés depuis la scène plutôt que chargés depuis des prefabs : c'est ce
    /// que fait déjà tout le montage du jeu, et cela permet à un niveau de mélanger des ennemis
    /// venus d'ailleurs sans qu'aucun d'eux ait à exister en tant qu'asset.
    /// </summary>
    public class WaveSpawner : MonoBehaviour
    {
        [Tooltip("Les ennemis à recopier, tenus éteints dans la scène.")]
        [SerializeField] private List<GameObject> _templates = new List<GameObject>();

        [Tooltip("Les endroits où ils apparaissent. À défaut, autour de ce composant.")]
        [SerializeField] private List<Transform> _spawnPoints = new List<Transform>();

        [Tooltip("Écart autour du point choisi, pour que deux ennemis ne naissent pas l'un dans l'autre.")]
        [SerializeField] private float _spread = 2.5f;

        private readonly List<GameObject> _spawned = new List<GameObject>();

        /// <summary>Émis quand le dernier ennemi de la fournée est tombé.</summary>
        public event Action WaveCleared;

        /// <summary>Nombre d'ennemis encore debout.</summary>
        public int AliveCount => _spawned.Count;

        /// <summary>
        /// Ceux qui sont encore debout, un par un. Le compte ne suffit pas à tout le monde : le
        /// convoi a besoin de savoir non pas combien il en reste, mais où ils sont — un assaillant
        /// au contact de la charrette l'arrête, et c'est la distance qui le dit.
        /// </summary>
        public IReadOnlyList<GameObject> Alive => _spawned;

        /// <summary>Vrai tant qu'une fournée est en cours.</summary>
        public bool HasWave { get; private set; }

        /// <summary>
        /// Lâche une fournée. Les modèles sont tirés au hasard : c'est ce qui fait qu'une vague
        /// n'annonce pas la suivante, et que se préparer à ce qui vient de tomber ne sert à rien.
        /// </summary>
        public void SpawnWave(int count)
        {
            if (_templates.Count == 0)
            {
                Debug.LogWarning($"{nameof(WaveSpawner)} : aucun modèle d'ennemi sur {name}, la vague sera vide.", this);
                return;
            }

            for (int i = 0; i < count; i++)
            {
                GameObject template = _templates[UnityEngine.Random.Range(0, _templates.Count)];

                if (template == null)
                {
                    continue;
                }

                GameObject spawned = Instantiate(template, SpawnPosition(), Quaternion.identity);
                spawned.name = $"{template.name} (vague)";
                spawned.SetActive(true);
                _spawned.Add(spawned);
            }

            HasWave = _spawned.Count > 0;
        }

        /// <summary>Retire ce qui reste debout. La fin d'un niveau n'a pas à laisser traîner sa dernière vague.</summary>
        public void Clear()
        {
            foreach (GameObject spawned in _spawned)
            {
                if (spawned != null)
                {
                    Destroy(spawned);
                }
            }

            _spawned.Clear();
            HasWave = false;
        }

        private void Update()
        {
            if (!HasWave)
            {
                return;
            }

            // Un ennemi vaincu s'éteint sans se détruire : le compte se fait donc sur ce qui est
            // encore allumé, et non sur ce qui existe encore.
            _spawned.RemoveAll(enemy => enemy == null || !enemy.activeInHierarchy);

            if (_spawned.Count > 0)
            {
                return;
            }

            HasWave = false;
            WaveCleared?.Invoke();
        }

        private Vector3 SpawnPosition()
        {
            Vector3 origin = _spawnPoints.Count > 0
                ? _spawnPoints[UnityEngine.Random.Range(0, _spawnPoints.Count)].position
                : transform.position;

            Vector2 offset = UnityEngine.Random.insideUnitCircle * _spread;
            return origin + new Vector3(offset.x, 0f, offset.y);
        }
    }
}
