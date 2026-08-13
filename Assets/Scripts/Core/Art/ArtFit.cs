namespace Donjon.Core.Art
{
    /// <summary>
    /// Comment un modèle prend la place de la primitive qu'il habille — et, d'abord, s'il la prend.
    ///
    /// <b>C'est l'interrupteur de l'habillage, et il n'y en a pas d'autre.</b> <see cref="Aucun"/>
    /// vaut zéro, si bien qu'un rôle nouvellement listé arrive éteint, et qu'un modèle déposé sous
    /// <c>Assets/Art/Models</c> ne s'applique nulle part tant que personne ne l'a décidé, rôle par
    /// rôle. Le dépôt a payé une fois l'inverse : la seule convention de nom a fait passer dix-neuf
    /// modèles en production au premier montage, dont des tuiles de mur d'une case étirées sur
    /// quatorze mètres, et cinq niveaux sont devenus injouables d'un coup.
    ///
    /// Le mode dit ensuite <b>sur quoi le modèle se règle</b>. Il n'y a pas de bon réglage unique :
    /// une bête se met à la hauteur de sa capsule, une arme à la longueur de sa lame, un objet rangé
    /// dans un logement ne doit déborder d'aucun côté. C'est ce choix, laissé à un seul champ, qui
    /// remplace l'ajustement automatique qui prétendait convenir à tout.
    /// </summary>
    public enum ArtFit
    {
        /// <summary>
        /// La primitive reste, telle qu'elle a toujours été. L'état de départ de tout rôle, et
        /// celui où l'on revient quand un modèle déçoit — sans rien casser, puisque la primitive
        /// n'a jamais été détruite.
        /// </summary>
        Aucun = 0,

        /// <summary>
        /// Le modèle est mis à la hauteur de la primitive, ses proportions gardées, et posé sur le
        /// plancher de celle-ci. Pour ce qui <b>se tient debout</b> : un personnage, un pirate, un
        /// yéti, un minotaure. Chez eux la hauteur dit la taille, et la capsule ne les déborde que
        /// de peu.
        ///
        /// <b>Pas pour un quadrupède</b> : le rat est trois fois plus long que haut, et le mettre à
        /// la hauteur d'une capsule de soixante-dix centimètres en ferait une bête de deux mètres
        /// de long. Voir <see cref="Volume"/>.
        /// </summary>
        Hauteur = 1,

        /// <summary>
        /// Le modèle est mis à la longueur de la primitive, ses proportions gardées : sa plus grande
        /// dimension sur la plus grande de la primitive. Pour ce qui est long et dont l'orientation
        /// n'est pas garantie — une arme, dont on veut que la lame mesure la lame.
        /// </summary>
        Longueur = 2,

        /// <summary>
        /// Le modèle tient tout entier dans la primitive : le plus petit des trois rapports, et posé
        /// sur son plancher. Pour ce qui est <b>ramassé</b> — un quadrupède, un objet logé dans un
        /// contenant dont il ne doit dépasser d'aucun côté. C'est le réglage des rats : leur capsule
        /// dit leur encombrement, pas leur hauteur.
        ///
        /// <b>Jamais sur une primitive étirée</b> : c'est ainsi qu'il a cassé les niveaux. Appliqué
        /// à un mur, c'est l'épaisseur qui commande, et le modèle se réduit à un panneau perdu au
        /// milieu d'une portée dont le rendu vient d'être éteint.
        /// </summary>
        Volume = 3,

        /// <summary>
        /// Le modèle garde la taille qu'il a sur le disque ; seul <c>Scale</c> la corrige. Pour un
        /// modèle déjà à l'échelle du jeu, et pour les tuiles modulaires, qui ont une taille juste
        /// et une seule.
        /// </summary>
        Taille = 4,
    }
}
