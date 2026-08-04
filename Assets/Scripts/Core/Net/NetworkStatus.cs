namespace Donjon.Core.Net
{
    /// <summary>
    /// L'état de la connexion, tel que l'interface a besoin de le connaître.
    /// Volontairement plus grossier que celui de Fusion : l'écran de session n'a que trois
    /// choses à montrer — on attend, on est dans une partie, ou ça a échoué.
    /// </summary>
    public enum NetworkStatus
    {
        /// <summary>Aucune partie en ligne : le jeu tourne en solo.</summary>
        Hors,

        /// <summary>Ouverture ou jonction en cours.</summary>
        Connexion,

        /// <summary>Dans une partie, hôte ou client.</summary>
        Connecte,

        /// <summary>La dernière tentative a échoué ; le message qui accompagne dit pourquoi.</summary>
        Echec
    }
}
