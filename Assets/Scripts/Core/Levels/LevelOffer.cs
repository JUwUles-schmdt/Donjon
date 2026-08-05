using System.Collections.Generic;

namespace Donjon.Core.Levels
{
    /// <summary>
    /// Les propositions offertes à l'équipe au hub : plusieurs par pool de difficulté.
    ///
    /// Plusieurs et non une seule, parce qu'une proposition unique par pool ne laissait pas de
    /// choix mais un verdict : on prenait le niveau tiré ou on prenait une autre difficulté. Avec
    /// deux ou trois par pool, choisir sa difficulté et choisir son niveau redeviennent deux
    /// décisions distinctes.
    ///
    /// Un pool vide se traduit par une liste vide, jamais par une offre invalide : ajouter un
    /// niveau au catalogue suffit à le faire apparaître dans les tirages.
    /// </summary>
    public class LevelOffer
    {
        private static readonly LevelDefinition[] s_empty = new LevelDefinition[0];

        private readonly Dictionary<Difficulty, List<LevelDefinition>> _byDifficulty =
            new Dictionary<Difficulty, List<LevelDefinition>>();

        private readonly List<LevelDefinition> _proposals = new List<LevelDefinition>();

        public LevelOffer(IEnumerable<LevelDefinition> proposals)
        {
            foreach (LevelDefinition proposal in proposals)
            {
                // Un même niveau ne peut être proposé deux fois : le tirage le garantit déjà, mais
                // une offre construite à la main dans un test ne le garantit pas.
                if (proposal == null || _proposals.Contains(proposal))
                {
                    continue;
                }

                if (!_byDifficulty.TryGetValue(proposal.Difficulty, out List<LevelDefinition> pool))
                {
                    pool = new List<LevelDefinition>();
                    _byDifficulty.Add(proposal.Difficulty, pool);
                }

                pool.Add(proposal);
                _proposals.Add(proposal);
            }
        }

        /// <summary>Toutes les propositions, tous pools confondus.</summary>
        public IReadOnlyList<LevelDefinition> Proposals => _proposals;

        public int Count => _proposals.Count;

        /// <summary>Les propositions d'un pool, dans l'ordre où elles ont été tirées.</summary>
        public IReadOnlyList<LevelDefinition> ForDifficulty(Difficulty difficulty)
        {
            return _byDifficulty.TryGetValue(difficulty, out List<LevelDefinition> pool) ? pool : s_empty;
        }

        /// <summary>Vrai quand ce niveau fait partie de l'offre. C'est ce qui autorise son lancement.</summary>
        public bool Contains(LevelDefinition level)
        {
            return level != null && _proposals.Contains(level);
        }

        public bool Has(Difficulty difficulty) => ForDifficulty(difficulty).Count > 0;
    }
}
