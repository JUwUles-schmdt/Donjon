using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.UI
{
    /// <summary>
    /// Retrouve l'avatar piloté sur cette machine, celui dont l'ATH montre l'état.
    ///
    /// La recherche se refait tant qu'elle échoue plutôt qu'une fois pour toutes : l'ATH est posé
    /// dans la scène, pas sur l'avatar, et rien ne garantit que celui-ci soit déjà là au premier
    /// réveil. C'est ce qui permettra aussi à l'ATH de retrouver un avatar créé par le réseau,
    /// donc après le chargement de la scène.
    /// </summary>
    internal static class LocalAvatar
    {
        public static GameObject Find()
        {
            PlayerMovement[] avatars = Object.FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None);

            foreach (PlayerMovement avatar in avatars)
            {
                if (avatar.IsLocalPlayer)
                {
                    return avatar.gameObject;
                }
            }

            return null;
        }
    }
}
