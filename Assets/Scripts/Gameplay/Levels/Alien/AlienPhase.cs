namespace Donjon.Gameplay.Levels.Alien
{
    /// <summary>
    /// Les trois temps du combat contre l'alien. Chacun ajoute une menace sans retirer la
    /// précédente : l'équipe n'a jamais à désapprendre ce qu'elle vient de comprendre.
    /// </summary>
    public enum AlienPhase
    {
        /// <summary>Il traque et frappe au corps à corps.</summary>
        Traque = 0,

        /// <summary>Il charge en ligne droite, après s'être ramassé.</summary>
        Charge = 1,

        /// <summary>Il charge plus souvent et frappe le sol : plus aucun endroit n'est sûr longtemps.</summary>
        Frenesie = 2
    }
}
