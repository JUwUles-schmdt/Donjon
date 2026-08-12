namespace Donjon.Core.Audio
{
    /// <summary>
    /// Les molettes de volume, en nombre restreint : trois ou quatre, pas une par son.
    ///
    /// Un réglage par famille doit pouvoir faire taire les pas sans toucher aux coups de massue, ou
    /// baisser la boutique sans assourdir la cave : c'est le critère d'acceptation de la spec, et
    /// c'est pour cela que le découpage reste grossier. Même discipline que
    /// <see cref="Donjon.Core.Net.NetMessageKind"/> : ces valeurs ne se renumérotent jamais, une
    /// famille abandonnée garde son numéro plutôt que de le céder à la suivante.
    /// </summary>
    public enum SoundFamily : byte
    {
        /// <summary>Ce que le joueur fait lui-même : pas, gestes d'arme, coups encaissés.</summary>
        Geste = 0,

        /// <summary>Ce que les créatures font : coups encaissés, morts, annonces.</summary>
        Creature = 1,

        /// <summary>Le décor et ce qu'on y manipule : coffres, portes, objets du niveau.</summary>
        Decor = 2,

        /// <summary>Ce qui n'a pas de lieu dans le monde : boutique, fin de niveau.</summary>
        Interface = 3
    }
}
