using UnityEngine;

namespace Donjon.Core.Session
{
    /// <summary>
    /// Le pseudo de celui qui joue sur cette machine, retenu d'une partie à l'autre.
    ///
    /// Il vit dans les préférences locales et non dans la sauvegarde : la sauvegarde porte la
    /// progression d'une équipe, et le pseudo appartient à une machine. Deux personnes qui se
    /// prêtent une partie ne se prêtent pas leur nom.
    ///
    /// Il est retenu ici plutôt que dans la session parce qu'il lui survit : la session naît au
    /// lancement d'une partie et meurt avec elle, alors qu'un pseudo se saisit une fois.
    /// </summary>
    public static class PlayerIdentity
    {
        private const string PreferenceKey = "donjon.pseudo";

        /// <summary>
        /// Longueur maximale d'un pseudo. Assez pour un nom, trop court pour une phrase : c'est
        /// aussi une étiquette qui flotte au-dessus d'une tête, et qu'on doit lire d'un coup d'œil.
        /// </summary>
        public const int MaxLength = 16;

        /// <summary>Le pseudo saisi, ou une chaîne vide s'il n'y en a pas encore.</summary>
        public static string Name => PlayerPrefs.GetString(PreferenceKey, string.Empty);

        /// <summary>Vrai quand un pseudo utilisable a été saisi.</summary>
        public static bool HasName => !string.IsNullOrWhiteSpace(Name);

        /// <summary>
        /// Retient un pseudo. Les espaces de bout sont retirés et la longueur est bornée : ce qui
        /// est écrit ici s'affiche au-dessus d'une tête et dans la liste des joueurs, deux endroits
        /// où l'on ne veut ni d'un nom vide d'apparence ni d'un nom qui déborde.
        /// </summary>
        public static void SetName(string name)
        {
            string cleaned = (name ?? string.Empty).Trim();

            if (cleaned.Length > MaxLength)
            {
                cleaned = cleaned.Substring(0, MaxLength);
            }

            PlayerPrefs.SetString(PreferenceKey, cleaned);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Le pseudo, ou le nom de repli donné à un joueur qui n'en a pas saisi. Le repli n'est pas
        /// enregistré : « Joueur 2 » est ce qu'on affiche faute de mieux, pas un choix.
        /// </summary>
        public static string NameOr(string fallback)
        {
            return HasName ? Name : fallback;
        }
    }
}
