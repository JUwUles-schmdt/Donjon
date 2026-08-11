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
        /// Le rang qu'un pool vide occupe dans une liste de tirages. Il y figure plutôt que d'en
        /// être absent : c'est la position dans la liste qui dit de quel pool on parle, et un pool
        /// sauté décalerait tous les suivants.
        /// </summary>
        public const int NoPick = -1;

        /// <summary>
        /// Produit une nouvelle offre. Un pool vide est simplement absent de l'offre :
        /// ajouter un niveau à un pool suffit à le faire apparaître dans les tirages.
        ///
        /// Les rangs tirés sont notés dans <paramref name="picks"/> quand on en fournit une liste :
        /// c'est ce qui permet à l'hôte de dire à ses clients l'offre qu'il vient de tirer sans leur
        /// transmettre les niveaux eux-mêmes. Un rang par pool, et dans l'ordre des pools.
        /// </summary>
        public LevelOffer Generate(List<int> picks = null)
        {
            List<LevelDefinition> proposals = new List<LevelDefinition>();
            picks?.Clear();

            if (_catalog == null)
            {
                return new LevelOffer(proposals);
            }

            foreach (Difficulty pool in s_pools)
            {
                IReadOnlyList<LevelDefinition> candidates = _catalog.GetByDifficulty(pool);

                if (candidates.Count == 0)
                {
                    picks?.Add(NoPick);
                    continue;
                }

                int pick = _random.Next(candidates.Count);
                picks?.Add(pick);
                proposals.Add(candidates[pick]);
            }

            return new LevelOffer(proposals);
        }

        /// <summary>
        /// Rebâtit l'offre que ces rangs désignent, dans le catalogue de cette machine. C'est par là
        /// qu'un client adopte l'offre de l'hôte.
        ///
        /// Un rang qui ne désigne rien — pool vide chez l'hôte, ou catalogue plus court ici — laisse
        /// simplement sa proposition absente. Deux catalogues qui ne se ressemblent pas donneraient
        /// deux offres différentes, mais c'est déjà une partie entre deux versions du jeu, et rien
        /// ici ne peut la rattraper.
        /// </summary>
        public LevelOffer Compose(IReadOnlyList<int> picks)
        {
            List<LevelDefinition> proposals = new List<LevelDefinition>();

            if (_catalog == null || picks == null)
            {
                return new LevelOffer(proposals);
            }

            for (int i = 0; i < s_pools.Length && i < picks.Count; i++)
            {
                IReadOnlyList<LevelDefinition> candidates = _catalog.GetByDifficulty(s_pools[i]);
                int pick = picks[i];

                if (pick >= 0 && pick < candidates.Count)
                {
                    proposals.Add(candidates[pick]);
                }
            }

            return new LevelOffer(proposals);
        }
    }
}
