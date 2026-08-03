using System.Collections.Generic;
using UnityEngine;

namespace Donjon.Core.Levels
{
    /// <summary>
    /// L'ensemble des niveaux du jeu, interrogeable par pool de difficulté.
    /// Un pool vide est une situation normale : il rend une liste vide, jamais null.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelCatalog", menuName = "Donjon/Level Catalog")]
    public class LevelCatalog : ScriptableObject
    {
        [SerializeField] private List<LevelDefinition> _levels = new List<LevelDefinition>();

        public IReadOnlyList<LevelDefinition> Levels => _levels;

        /// <summary>
        /// Rend les niveaux du pool demandé. Les entrées nulles du catalogue sont ignorées,
        /// pour qu'un asset supprimé ne fasse pas tomber le tirage d'offres.
        /// </summary>
        public IReadOnlyList<LevelDefinition> GetByDifficulty(Difficulty difficulty)
        {
            List<LevelDefinition> matches = new List<LevelDefinition>();

            foreach (LevelDefinition level in _levels)
            {
                if (level != null && level.Difficulty == difficulty)
                {
                    matches.Add(level);
                }
            }

            return matches;
        }

        /// <summary>
        /// Renseigne le catalogue par code. Utilisé par le générateur de montage et par les tests.
        /// </summary>
        public void Configure(IEnumerable<LevelDefinition> levels)
        {
            _levels = new List<LevelDefinition>(levels);
        }
    }
}
