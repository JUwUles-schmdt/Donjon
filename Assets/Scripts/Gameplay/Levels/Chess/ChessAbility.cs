namespace Donjon.Gameplay.Levels.Chess
{
    /// <summary>
    /// Ce qu'une pièce d'échecs sait faire en plus de frapper.
    ///
    /// Une capacité par valeur, et une pièce en porte une liste : c'est ce qui permet à la dame
    /// d'emprunter le tour d'une pièce rencontrée plus tôt, et au roi de les avoir presque toutes,
    /// sans qu'aucune des deux ait de code à elle.
    ///
    /// <b>Une capacité se joue partout, mais ne se choisit qu'à un seul endroit.</b> Ce que la
    /// pièce arme est décidé par l'hôte et voyage comme une posture ; ce qu'on en voit — le temps
    /// mort, la couleur, le texte de l'annonce — est rejoué de la même façon sur chaque écran. Ces
    /// numéros voyagent donc tels quels d'une machine à l'autre : on ajoute à la fin, on ne
    /// réordonne pas, faute de quoi un joueur verrait charger ce que l'autre voit se dédoubler.
    /// </summary>
    public enum ChessAbility
    {
        /// <summary>Se dédoubler au lieu de frapper. Le propre du pion, et de lui seul.</summary>
        Clonage = 0,

        /// <summary>Réapparaître dans le dos d'un joueur.</summary>
        Teleportation = 1,

        /// <summary>Foncer sur un joueur et le projeter en arrière.</summary>
        Charge = 2
    }
}
