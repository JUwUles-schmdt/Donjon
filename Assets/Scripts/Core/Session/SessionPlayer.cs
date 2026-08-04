using Donjon.Core.Economy;

namespace Donjon.Core.Session
{
    /// <summary>
    /// Un joueur de la session courante. Ne porte que ce qui lui est propre : son identité,
    /// son autorité et l'arme qu'il a équipée. L'argent et les paliers, eux, sont communs à
    /// l'équipe et vivent dans la progression, pas ici.
    /// </summary>
    public class SessionPlayer
    {
        /// <summary>Valeur de <see cref="NetworkId"/> d'un joueur qui ne vient pas du réseau.</summary>
        public const int NoNetworkId = -1;

        public SessionPlayer(string id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }

        /// <summary>Identifiant stable, unique au sein d'une session.</summary>
        public string Id { get; }

        /// <summary>
        /// Nom affiché. En ligne, c'est la <see cref="GameSession"/> qui le renumérote à chaque
        /// changement de composition, pour que tout le monde voie les mêmes noms.
        /// </summary>
        public string DisplayName { get; internal set; }

        /// <summary>
        /// L'index attribué par Fusion à ce joueur, ou <see cref="NoNetworkId"/> en solo.
        /// C'est la seule trace du réseau dans la session ; elle sert à retrouver un joueur
        /// quand une arrivée ou un départ est signalé.
        /// </summary>
        public int NetworkId { get; internal set; } = NoNetworkId;

        /// <summary>
        /// Seul l'hôte peut lancer un niveau et muter la progression de l'équipe.
        /// Modifiable uniquement par la <see cref="GameSession"/>, qui garantit son unicité.
        /// </summary>
        public bool IsHost { get; internal set; }

        /// <summary>
        /// Le type d'arme porté par ce joueur, indépendant de celui des autres.
        /// Les paliers de ce type, eux, restent communs à toute l'équipe.
        /// </summary>
        public WeaponType EquippedWeapon { get; internal set; } = WeaponType.Epee;

        public override string ToString() => IsHost ? $"{DisplayName} (hôte)" : DisplayName;
    }
}
