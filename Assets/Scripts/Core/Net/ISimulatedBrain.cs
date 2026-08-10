namespace Donjon.Core.Net
{
    /// <summary>
    /// Ce qu'une conduite d'ennemi ou de mobile de scène expose pour être jouée au pas de
    /// simulation, plutôt que dans <c>Update</c>.
    ///
    /// Un seul geste, delta en main : <see cref="SimulationPump"/> l'appelle une fois par pas, avec
    /// la durée de ce pas — celle du simulateur en partie, celle de l'image hors ligne. La conduite
    /// n'a besoin de rien savoir de plus : elle ne sait toujours pas si elle tourne au tick réseau
    /// ou à l'image, seulement combien de temps vient de s'écouler.
    /// </summary>
    public interface ISimulatedBrain
    {
        /// <summary>Joue un pas de la conduite, pour la durée écoulée depuis le pas précédent.</summary>
        void Simulate(float delta);
    }
}
