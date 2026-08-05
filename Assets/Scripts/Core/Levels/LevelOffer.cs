using System.Collections.Generic;

namespace Donjon.Core.Levels
{
    /// <summary>
    /// Les propositions offertes à l'équipe au hub : au plus une par pool de difficulté.
    /// Un pool vide se traduit par une proposition absente, pas par une offre invalide.
    /// </summary>
    public class LevelOffer
    {
        private readonly Dictionary<Difficulty, LevelDefinition> _byDifficulty = new Dictionary<Difficulty, LevelDefinition>();
        private readonly List<LevelDefinition> _proposals = new List<LevelDefinition>();

        public LevelOffer(IEnumerable<LevelDefinition> proposals)
        {
            foreach (LevelDefinition proposal in proposals)
            {
                if (proposal == null || _byDifficulty.ContainsKey(proposal.Difficulty))
                {
                    continue;
                }

                _byDifficulty.Add(proposal.Difficulty, proposal);
                _proposals.Add(proposal);
            }
        }

        public IReadOnlyList<LevelDefinition> Proposals => _proposals;

        public int Count => _proposals.Count;

        public bool TryGet(Difficulty difficulty, out LevelDefinition proposal)
        {
            return _byDifficulty.TryGetValue(difficulty, out proposal);
        }

        public bool Has(Difficulty difficulty) => _byDifficulty.ContainsKey(difficulty);
    }
}
