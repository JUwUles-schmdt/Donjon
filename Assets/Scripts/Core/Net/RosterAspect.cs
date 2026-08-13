namespace Donjon.Core.Net
{
    /// <summary>
    /// Ce qu'un message <see cref="NetMessageKind.Roster"/> a à dire de la composition.
    ///
    /// Un seul contenu voyage ici : les pseudos. Le reste de la composition — qui est là, qui
    /// héberge — n'a pas à être annoncé : le simulateur signale les arrivées et les départs à
    /// chaque machine, et l'hôte est celui dont l'index est le plus grand, ce que chacune déduit
    /// seule. Un nom, lui, n'est écrit nulle part ailleurs que sur la machine qui l'a saisi.
    ///
    /// <b>Ces numéros ne se renumérotent jamais</b> : on ajoute à la fin, on ne réordonne pas.
    /// </summary>
    public enum RosterAspect : byte
    {
        /// <summary>
        /// « Voici comment je m'appelle. » Annoncé par chaque machine pour elle-même, et par elle
        /// seule : c'est la seule qui connaisse son propre pseudo, et personne n'a à en changer un
        /// autre. L'auteur du message dit de qui il parle — l'hôte le réécrit avec l'expéditeur
        /// réel du paquet, si bien qu'aucune machine ne peut renommer sa voisine.
        /// </summary>
        MonNom = 0,

        /// <summary>
        /// Les noms déjà connus, remis à un arrivant et à lui seul.
        ///
        /// Sans cela, un joueur qui rejoint en troisième position ne verrait jamais les noms des
        /// deux premiers : chacun a annoncé le sien à l'instant où il est arrivé, c'est-à-dire
        /// avant que celui-ci ne soit là, et rien ne redit un nom qui n'a pas changé.
        /// </summary>
        Composition = 1
    }
}
