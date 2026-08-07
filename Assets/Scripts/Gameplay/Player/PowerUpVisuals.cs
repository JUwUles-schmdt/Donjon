using UnityEngine;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// La couleur de chaque trouvaille, une fois pour tout le jeu.
    ///
    /// Elle vit ici, dans le jeu, et non dans la palette du montage : trois choses la lisent, et
    /// deux d'entre elles ne sont peintes qu'en cours de partie — le butin qui sort d'un coffre et
    /// l'actif affiché sous le viseur. Une couleur recopiée à trois endroits finit toujours par
    /// n'être plus la même à deux d'entre eux, et le joueur apprendrait alors qu'une trouvaille
    /// change de teinte selon l'endroit où on la regarde.
    ///
    /// Les trois passifs se tiennent dans les couleurs posées, les trois actifs dans les couleurs
    /// vives : on distingue ce qui agit tout seul de ce qui attend d'être dépensé avant même
    /// d'avoir lu le nom du symbole.
    /// </summary>
    public static class PowerUpVisuals
    {
        public static Color ColorOf(PowerUpKind kind)
        {
            switch (kind)
            {
                case PowerUpKind.Vigueur:
                    return new Color(0.45f, 0.78f, 0.5f);
                case PowerUpKind.Celerite:
                    return new Color(0.45f, 0.7f, 0.95f);
                case PowerUpKind.Tranchoir:
                    return new Color(0.85f, 0.6f, 0.45f);
                case PowerUpKind.Panacee:
                    return new Color(0.5f, 0.95f, 0.75f);
                case PowerUpKind.Souffle:
                    return new Color(0.78f, 0.6f, 1f);
                default:
                    return new Color(1f, 0.85f, 0.4f);
            }
        }
    }
}
