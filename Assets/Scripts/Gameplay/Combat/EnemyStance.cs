namespace Donjon.Gameplay.Combat
{
    /// <summary>
    /// Ce qu'un ennemi est en train de faire, dit dans les termes du joueur : rien, il vient, il
    /// prépare, il frappe, il est à découvert.
    ///
    /// Un vocabulaire commun aux quatre niveaux, et volontairement grossier. Chaque ennemi garde le
    /// détail de sa conduite pour lui — l'alien sait s'il bondit ou s'il rue, la pièce sait si elle
    /// se dédouble ou si elle disparaît — mais tous ramènent leur état à ces quatre-là pour l'annoncer.
    ///
    /// Aucun n'annonce plus d'ouverture après son coup. Un ennemi qui se déclare à découvert dit à
    /// l'équipe quand frapper, et lui retire du même coup la seule chose qu'elle avait à apprendre
    /// de lui : quand il ne peut pas riposter. Cela se déduit de ses délais, cela ne s'affiche pas.
    /// C'est ce qui fait qu'une couleur veut dire la même chose d'un niveau à l'autre : sans ce
    /// palier commun, l'équipe devrait réapprendre à lire chaque ennemi qu'elle rencontre.
    /// </summary>
    public enum EnemyStance
    {
        /// <summary>Il ne prépare rien et ne vient pas : il n'y a rien à craindre de lui.</summary>
        Veille = 0,

        /// <summary>Il se rapproche ou il vise. Menaçant, mais rien n'est encore parti.</summary>
        Traque = 1,

        /// <summary>Il prépare un coup. C'est le temps qu'on a pour s'écarter.</summary>
        Annonce = 2,

        /// <summary>Le coup part. Il est trop tard pour l'éviter, sauf à ne plus être là.</summary>
        Coup = 3
    }
}
