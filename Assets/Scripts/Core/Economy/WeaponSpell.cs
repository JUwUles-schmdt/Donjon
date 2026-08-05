namespace Donjon.Core.Economy
{
    /// <summary>
    /// Le tour que porte une arme, employé au clic droit.
    ///
    /// Un tour par type d'arme, et jamais le même : c'est ce qui fait que choisir une arme engage
    /// plus qu'un chiffre de dégâts. L'épée tient sa position, la rapière la quitte, la massue
    /// écarte ce qui s'en approche — trois réponses différentes à la même menace.
    /// </summary>
    public enum WeaponSpell
    {
        /// <summary>Épée : se couvrir tant que le bouton est tenu, et encaisser bien moins.</summary>
        Parade = 0,

        /// <summary>Rapière : une ruée sur ses appuis, pour sortir d'une zone annoncée.</summary>
        Dash = 1,

        /// <summary>Massue : un coup préparé qui frappe fort et repousse ce qu'il touche.</summary>
        CoupLourd = 2,

        /// <summary>
        /// Aucun tour. C'est le cas des outils : un balai n'a rien à faire du clic droit, et lui
        /// prêter une parade inefficace vaudrait moins que de n'avoir rien à presser.
        /// </summary>
        Aucun = 3
    }
}
