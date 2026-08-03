using Donjon.Core.Levels;
using NUnit.Framework;

namespace Donjon.Tests.EditMode
{
    public class LevelRewardTests
    {
        [Test]
        public void LeBareme_EstCeluiDuSpec()
        {
            Assert.AreEqual(100, LevelReward.ForDifficulty(Difficulty.Facile));
            Assert.AreEqual(200, LevelReward.ForDifficulty(Difficulty.Moyen));
            Assert.AreEqual(350, LevelReward.ForDifficulty(Difficulty.Difficile));
        }

        [Test]
        public void LeBareme_EstStrictementCroissantAvecLaDifficulte()
        {
            Assert.Greater(LevelReward.ForDifficulty(Difficulty.Moyen), LevelReward.ForDifficulty(Difficulty.Facile));
            Assert.Greater(LevelReward.ForDifficulty(Difficulty.Difficile), LevelReward.ForDifficulty(Difficulty.Moyen));
        }

        [Test]
        public void UneDifficulteInconnue_NeRapporteRien()
        {
            Assert.AreEqual(0, LevelReward.ForDifficulty((Difficulty)99));
        }
    }
}
