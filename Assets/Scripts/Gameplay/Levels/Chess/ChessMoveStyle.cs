namespace Donjon.Gameplay.Levels.Chess
{
    /// <summary>
    /// La façon dont une pièce se déplace, telle qu'aux échecs.
    ///
    /// C'est ce qui donne au niveau son identité : une tour qu'on prend en diagonale et un fou
    /// qu'on prend de face ne se combattent pas de la même manière, et se placer devient une
    /// décision. Sans cela, six ennemis qui marchent droit sur l'équipe ne diffèrent que par
    /// leurs chiffres.
    /// </summary>
    public enum ChessMoveStyle
    {
        /// <summary>Une case à la fois, tout droit. Le pion avance, il ne manœuvre pas.</summary>
        Pion = 0,

        /// <summary>En diagonale, sur plusieurs cases.</summary>
        Fou = 1,

        /// <summary>En ligne droite, sur plusieurs cases.</summary>
        Tour = 2,

        /// <summary>En L, par-dessus ce qui gêne. La seule pièce qui saute.</summary>
        Cavalier = 3,

        /// <summary>Les lignes et les diagonales.</summary>
        Dame = 4,

        /// <summary>Une case à la fois, dans les huit directions.</summary>
        Roi = 5
    }
}
