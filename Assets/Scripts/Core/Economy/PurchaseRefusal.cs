namespace Donjon.Core.Economy
{
    /// <summary>
    /// Pourquoi un achat n'a pas eu lieu.
    ///
    /// Un code et non la phrase elle-même, parce que ce refus voyage : c'est l'hôte qui arbitre les
    /// achats de toute l'équipe, et sa réponse revient au demandeur par le réseau. Une phrase
    /// coûterait sa longueur en octets et imposerait la langue de l'hôte à tout le monde ; le code,
    /// lui, se traduit chez celui qui l'affiche, avec le prix qu'il lit dans son propre catalogue.
    ///
    /// <b>Ces numéros voyagent : on ajoute à la fin, on ne réordonne pas.</b>
    /// </summary>
    public enum PurchaseRefusal : byte
    {
        /// <summary>Pas de refus : l'achat a eu lieu.</summary>
        Aucun = 0,

        /// <summary>Cette machine n'héberge pas la partie, et n'a donc rien à trancher.</summary>
        AutoriteHote = 1,

        /// <summary>Aucune piste ne porte cette clé, ici.</summary>
        PisteInconnue = 2,

        /// <summary>La piste est déjà à son dernier palier.</summary>
        PalierMaximal = 3,

        /// <summary>La cagnotte ne couvre pas le prix.</summary>
        SoldeInsuffisant = 4,

        /// <summary>Le débit ou l'avancement a échoué après coup. Ne devrait pas se voir.</summary>
        OperationEchouee = 5
    }
}
