namespace Donjon.Gameplay.Levels.Hunt
{
    /// <summary>
    /// Les espèces de rats de la cave. Une seule conduite les sert toutes : ce qui les distingue
    /// tient dans leurs chiffres, leur couleur, et la réponse à une question — mordent-elles ?
    ///
    /// La cave n'avait qu'une bête, qui détalait et ne rendait jamais un coup. C'était le sujet du
    /// niveau et cela le reste, mais un niveau entier où rien ne peut vous atteindre n'a qu'une
    /// façon d'être raté : trop lentement. Ces trois espèces ajoutent la seule chose qui manquait —
    /// une raison de regarder ce qu'on poursuit avant de le poursuivre.
    ///
    /// Leur rang ne voyage pas sur le fil : une espèce est écrite dans le prefab dont la bête naît,
    /// et un prefab arrive chez tout le monde tel qu'il a été monté. Ce qui voyage est ce que la
    /// bête fait, et cela passe par sa posture, comme pour tout le bestiaire.
    /// </summary>
    public enum RatBreed
    {
        /// <summary>
        /// Le rat de cave ordinaire : il détale, il ne mord pas, et il est la grande majorité de ce
        /// qu'on trouve en bas. Il ne devient dangereux que mené par un alpha, et redevient un
        /// fuyard à la mort de celui-ci.
        /// </summary>
        Commun = 0,

        /// <summary>
        /// Le rat enragé : il fonce, il mord, et rien ne le fait décrocher. Il n'attend l'ordre de
        /// personne — c'est ce qui le distingue du commun, et ce qui fait qu'on ne peut pas
        /// désamorcer une cave entière d'un seul coup.
        /// </summary>
        Enrage = 1,

        /// <summary>
        /// Le rat toxique : il mord aussi, moins fort, mais ce qu'il laisse continue de descendre
        /// après la morsure. C'est le seul de la cave dont le coup ne se règle pas en reculant.
        /// </summary>
        Toxique = 2,

        /// <summary>
        /// L'alpha : rare, gros, solide, et il entraîne les communs qui l'entourent. Tant qu'il
        /// vit, la cave mord ; il tombe, et elle redevient une chasse. C'est la seule bête du
        /// niveau qui change ce que font les autres, et donc la seule qui pose une question — le
        /// chercher d'abord, ou le laisser pour la fin.
        /// </summary>
        Alpha = 3
    }
}
