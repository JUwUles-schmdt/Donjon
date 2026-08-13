namespace Donjon.Core.Net
{
    /// <summary>
    /// Ce qu'un message <see cref="NetMessageKind.PvJoueur"/> a à dire d'un avatar.
    ///
    /// Un seul état qui descend, et des demandes qui remontent — le partage de
    /// <see cref="EconomyAspect"/>, et pour la même raison : les points de vie d'un joueur sont
    /// communs à la partie, donc tenus par l'hôte seul, et ce qu'un client veut leur faire vaut une
    /// envie tant que l'hôte ne l'a pas prononcée. Ce qui redescend est un état complet plutôt
    /// qu'une variation, parce qu'une variation perdue ne se rattrape jamais.
    ///
    /// Deux demandes seulement, et ce ne sont pas les mêmes que pour l'économie : elles ne sont là
    /// que pour ce qu'un client déclenche <b>de sa propre main</b> et que l'hôte ne rejoue pas déjà
    /// de son côté. Un coup d'arme n'en fait pas partie — il voyage par le canal des gestes, et
    /// l'hôte le porte lui-même sur la copie de l'avatar, vol de vie compris. Le venin, la mer et
    /// tout ce qui frappe non plus : cela se décide là où la créature est simulée, c'est-à-dire
    /// chez lui.
    ///
    /// <b>Ces numéros ne se renumérotent jamais</b>, comme ceux des genres de message : on ajoute à
    /// la fin, on ne réordonne pas.
    /// </summary>
    public enum PlayerVitalsAspect : byte
    {
        /// <summary>
        /// Les points de vie d'un avatar tels que l'hôte les tient, et s'il est à terre. Descend
        /// vers tout le monde à chaque changement, jamais à chaque image : une barre de vie ne
        /// bouge que quand on la frappe.
        /// </summary>
        Etat = 0,

        /// <summary>
        /// « Je relève ce coéquipier. » Le décompte de la relève court chez celui qui relève, pour
        /// qu'il voie sa propre jauge avancer sans attendre le tour du réseau ; c'est l'hôte qui
        /// remet debout, après avoir vérifié que le demandeur est bien à portée.
        /// </summary>
        DemandeDeReleve = 1,

        /// <summary>
        /// « Je bois ma panacée. » Elle se déclenche à la touche, donc chez celui qui la possède, et
        /// l'hôte n'a aucun moyen de l'apprendre autrement — à la différence du souffle de la même
        /// trouvaille, qui est un geste et se voit.
        ///
        /// La part de vie rendue accompagne la demande, et l'hôte l'applique à <b>son</b> maximum :
        /// le client n'a pas à connaître la barre qu'il demande de remplir, il dit seulement de
        /// combien.
        /// </summary>
        DemandeDeSoin = 2
    }
}
