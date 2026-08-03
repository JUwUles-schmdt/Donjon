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
        public SessionPlayer(string id, string displayName)
        {
            Id = id;
            DisplayName = displayName;
        }

        /// <summary>Identifiant stable, unique au sein d'une session.</summary>
        public string Id { get; }

        public string DisplayName { get; }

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
