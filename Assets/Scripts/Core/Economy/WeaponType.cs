namespace Donjon.Core.Economy
{
    /// <summary>
    /// Les types d'armes disponibles. Chaque type possède sa propre piste d'amélioration :
    /// améliorer l'un n'améliore aucun autre.
    /// </summary>
    public enum WeaponType
    {
        Epee = 0,
        Rapiere = 1,
        Massue = 2,

        /// <summary>
        /// L'outil du ménage, qu'aucun joueur ne choisit : c'est le niveau qui le met dans les mains
        /// de l'équipe et qui reprend son arme le temps d'une corvée.
        ///
        /// Un type d'arme et non un cas à part, pour que la frappe, le geste et le modèle porté
        /// suivent le même chemin que les trois autres. Il n'a pas de piste d'amélioration : une
        /// clé d'amélioration sans piste vaut zéro, si bien qu'un balai reste un balai.
        /// </summary>
        Balai = 3
    }
}
