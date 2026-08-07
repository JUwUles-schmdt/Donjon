namespace Donjon.Core.Net
{
    /// <summary>
    /// Le répertoire de ce que les machines d'une partie ont à se dire.
    ///
    /// Un genre par famille, et non un par événement : c'est le genre qui décide à quel morceau de
    /// jeu le canal remet un message, et une famille trop fine multiplierait les abonnements sans
    /// rien apprendre à personne. Le détail — de quel ennemi, de quel joueur, de combien — vit dans
    /// la charge utile, que la famille sait relire.
    ///
    /// <b>Ces numéros ne se renumérotent jamais.</b> Ils voyagent tels quels d'une machine à
    /// l'autre : décaler une valeur ferait lire à un joueur des points de vie là où l'autre a écrit
    /// une issue de niveau. On ajoute à la fin, on ne réordonne pas, et un genre abandonné garde son
    /// numéro plutôt que de le céder au suivant.
    /// </summary>
    public enum NetMessageKind : byte
    {
        /// <summary>Aucun genre. Ne voyage pas : sert de valeur par défaut et de garde.</summary>
        Aucun = 0,

        /// <summary>La graine dont descendent tous les tirages au sort de la partie.</summary>
        Graine = 1,

        /// <summary>Un coup, un tour ou un souffle qu'un joueur vient de jouer.</summary>
        GesteAvatar = 2,

        /// <summary>Ce qu'un ennemi est devenu : ses points de vie, sa posture, sa mort.</summary>
        EtatEnnemi = 3,

        /// <summary>Les points de vie d'un joueur, sa mise à terre et sa relève.</summary>
        PvJoueur = 4,

        /// <summary>L'issue d'un niveau et le montant qu'elle verse.</summary>
        IssueNiveau = 5,

        /// <summary>La cagnotte et les paliers d'amélioration, tels que l'hôte les tient.</summary>
        Economie = 6,

        /// <summary>La composition de la session : qui est là, et sous quel nom.</summary>
        Roster = 7,

        /// <summary>
        /// Un ennemi vient de tomber. Distinct de son état parce que c'est la seule chose dont on ne
        /// peut pas se passer : des points de vie manqués se rattrapent au message suivant, une mort
        /// manquée laisse une créature debout chez l'un et morte chez l'autre.
        /// </summary>
        EnnemiVaincu = 8
    }
}
