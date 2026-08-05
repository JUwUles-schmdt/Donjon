using System;
using System.Collections.Generic;

namespace Donjon.Core.Levels
{
    /// <summary>
    /// Tire les propositions du hub : plusieurs niveaux au hasard dans chaque pool.
    /// La source d'aléa est injectable, ce qui rend le tirage reproductible en test.
    /// </summary>
    public class LevelOfferGenerator
    {
        /// <summary>
        /// Nombre de propositions par pool. Trois : assez pour qu'un pool offre un vrai choix,
        /// assez peu pour que le tableau se lise d'un coup d'œil.
        /// </summary>
        public const int DefaultProposalsPerPool = 3;

        private static readonly Difficulty[] s_pools =
        {
            Difficulty.Facile,
            Difficulty.Moyen,
            Difficulty.Difficile
        };

        private readonly LevelCatalog _catalog;
        private readonly Random _random;
        private readonly int _proposalsPerPool;

        public LevelOfferGenerator(LevelCatalog catalog, Random random = null, int proposalsPerPool = DefaultProposalsPerPool)
        {
            _catalog = catalog;
            _random = random ?? new Random();
            _proposalsPerPool = Math.Max(1, proposalsPerPool);
        }

        /// <summary>
        /// Produit une nouvelle offre. Un pool vide est simplement absent de l'offre, et un pool
        /// qui contient moins de niveaux que demandé les propose tous : ajouter un niveau au
        /// catalogue suffit à étoffer le tableau, sans toucher au tirage.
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
                DrawFrom(_catalog.GetByDifficulty(pool), proposals);
            }

            return new LevelOffer(proposals);
        }

        /// <summary>
        /// Tire sans remise dans un pool. Sans remise, faute de quoi un pool bien fourni pourrait
        /// proposer trois fois le même niveau et ne laisser aucun choix malgré ses trois cartes.
        ///
        /// Le tirage se fait sur une copie de la liste du catalogue : elle appartient à l'asset, et
        /// la mélanger sur place changerait l'ordre des niveaux pour tout le monde.
        /// </summary>
        private void DrawFrom(IReadOnlyList<LevelDefinition> candidates, List<LevelDefinition> proposals)
        {
            if (candidates.Count == 0)
            {
                return;
            }

            List<LevelDefinition> pool = new List<LevelDefinition>(candidates);
            int draws = Math.Min(_proposalsPerPool, pool.Count);

            for (int i = 0; i < draws; i++)
            {
                int index = _random.Next(pool.Count);
                proposals.Add(pool[index]);
                pool.RemoveAt(index);
            }
        }
    }
}
