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
        EnnemiVaincu = 8,

        /// <summary>
        /// Où en est le niveau en cours : sa vague, sa route, la structure de ce qu'on escorte.
        ///
        /// Un seul genre pour tous les niveaux, portant un octet d'aspect, et non un genre par
        /// thème. Le répertoire est un contrat de fil partagé par les deux bouts : il doit rester
        /// court et stable, sans quoi ajouter un niveau forcerait les deux machines à changer
        /// ensemble. Les aspects, eux, sont l'affaire d'un niveau et ne regardent personne d'autre.
        /// </summary>
        EtatNiveau = 9,

        /// <summary>
        /// Les trois propositions du hub, telles que l'hôte vient de les tirer.
        ///
        /// Elles voyagent au lieu d'être reproduites à partir de la graine, contrairement à tout ce
        /// que ce jeu réplique d'ordinaire : le tirage a lieu au retour de chaque niveau, c'est-à-dire
        /// à un moment que les deux machines n'atteignent pas ensemble, et une suite de hasard puisée
        /// à contretemps donne deux tableaux de quêtes différents. Trois rangs tiennent dans trois
        /// octets ; c'est moins cher que de garantir la synchronisation d'un compteur de visites.
        /// </summary>
        OffreDuHub = 10
    }
}
