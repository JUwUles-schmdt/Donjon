namespace Donjon.Core.Levels
{
    /// <summary>
    /// Le barème des récompenses. Seul endroit du code qui sait combien vaut une difficulté :
    /// aucune autre classe ne recopie ces montants.
    /// </summary>
    public static class LevelReward
    {
        public const int Facile = 100;
        public const int Moyen = 200;
        public const int Difficile = 350;

        /// <summary>Montant versé à la réussite d'un niveau du pool demandé.</summary>
        public static int ForDifficulty(Difficulty difficulty)
        {
            switch (difficulty)
            {
                case Difficulty.Facile:
                    return Facile;
                case Difficulty.Moyen:
                    return Moyen;
                case Difficulty.Difficile:
                    return Difficile;
                default:
                    return 0;
            }
        }
    }
}
