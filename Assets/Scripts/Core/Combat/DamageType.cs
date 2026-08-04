namespace Donjon.Core.Combat
{
    /// <summary>
    /// La nature d'un coup, indépendante de l'arme qui le porte.
    ///
    /// Distinguer le type du <see cref="Donjon.Core.Economy.WeaponType"/> permet à un ennemi de
    /// réagir à la façon dont on le frappe sans rien savoir de l'armurerie : deux armes différentes
    /// qui tranchent lui sont une seule et même menace.
    /// </summary>
    public enum DamageType
    {
        Tranchant = 0,
        Percant = 1,
        Contondant = 2
    }
}
