using System;
using System.Collections.Generic;

namespace Donjon.Core.Levels
{
    /// <summary>
    /// Tire les propositions du hub : un niveau au hasard dans chaque pool.
    /// La source d'aléa est injectable, ce qui rend le tirage reproductible en test.
    /// </summary>
    public class LevelOfferGenerator
    {
        private static readonly Difficulty[] s_pools =
        {
            Difficulty.Facile,
            Difficulty.Moyen,
            Difficulty.Difficile
        };

        private readonly LevelCatalog _catalog;
        private readonly Random _random;

        public LevelOfferGenerator(LevelCatalog catalog, Random random = null)
        {
            _catalog = catalog;
            _random = random ?? new Random();
        }

        /// <summary>
        /// Produit une nouvelle offre. Un pool vide est simplement absent de l'offre :
        /// ajouter un niveau à un pool suffit à le faire apparaître dans les tirages.
        /// </summary>
        public LevelOffer Generate()
        {
            List<LevelDefinition> proposals = new List<LevelDefinition>();

            if (_catalog == null)
            {
                return new LevelOffer(proposals);
            }

            foreach (Difficulty pool in s_pools)
            {
                IReadOnlyList<LevelDefinition> candidates = _catalog.GetByDifficulty(pool);

                if (candidates.Count == 0)
                {
                    continue;
                }

                proposals.Add(candidates[_random.Next(candidates.Count)]);
            }

            return new LevelOffer(proposals);
        }
    }
}
