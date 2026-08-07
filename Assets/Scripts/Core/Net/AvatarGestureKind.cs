namespace Donjon.Core.Net
{
    /// <summary>
    /// Ce qu'un avatar vient de faire de son arme, tel que les autres machines l'apprennent.
    ///
    /// Trois cas et non un par arme : ce qui voyage est la nature du geste, pas sa forme. La forme
    /// est retrouvée sur place, dans <see cref="Gameplay.Player.WeaponAnimator"/>, depuis le type
    /// d'arme qui accompagne le message — c'est ce qui permet à la traînée, aux poses et à la
    /// cadence de rester réglées à un seul endroit.
    /// </summary>
    public enum AvatarGestureKind : byte
    {
        /// <summary>Un coup porté.</summary>
        Frappe = 0,

        /// <summary>Un tour déclenché : la garde qui se lève, la ruée, la préparation du coup lourd.</summary>
        TourCommence = 1,

        /// <summary>Un tour relâché. Seule la garde en a besoin : les autres finissent d'eux-mêmes.</summary>
        TourFini = 2,

        /// <summary>
        /// Le souffle d'une trouvaille, qui écarte tout ce qui entoure le joueur. Il n'est pas de
        /// l'arme, mais il se voit exactement comme un geste et voyage par le même chemin.
        /// </summary>
        Souffle = 3
    }
}
