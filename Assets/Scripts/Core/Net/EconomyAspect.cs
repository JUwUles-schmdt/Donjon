namespace Donjon.Core.Net
{
    /// <summary>
    /// De quoi parle un message d'économie. C'est la même famille dans les deux sens du fil — l'hôte
    /// dit l'état, un client demande un achat, l'hôte refuse — et l'aspect est ce qui les distingue.
    ///
    /// Un genre de message pour les trois plutôt que trois genres : le répertoire du canal est un
    /// contrat que les deux bouts partagent, il doit rester court et stable, alors que le détail
    /// d'une conversation ne regarde que ceux qui la tiennent.
    ///
    /// <b>Ces numéros voyagent : on ajoute à la fin, on ne réordonne pas.</b>
    /// </summary>
    public enum EconomyAspect : byte
    {
        /// <summary>La cagnotte et les paliers, tels que l'hôte les tient. De l'hôte vers les autres.</summary>
        Etat = 0,

        /// <summary>Une demande d'achat. D'un client vers l'hôte, et jamais répétée à la table.</summary>
        Demande = 1,

        /// <summary>Le refus d'une demande, et sa raison. De l'hôte vers le seul demandeur.</summary>
        Refus = 2
    }
}
