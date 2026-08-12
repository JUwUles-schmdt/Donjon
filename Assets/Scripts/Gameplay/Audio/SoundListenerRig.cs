using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Audio
{
    /// <summary>
    /// L'oreille de la scène : garantit qu'un seul <see cref="AudioListener"/> y est allumé, et que
    /// c'est celui de l'avatar local.
    ///
    /// Chaque avatar porte le sien, sur le pivot de caméra que
    /// <see cref="Donjon.Gameplay.Player.PlayerMovement"/> éteint déjà pour tout ce qui n'est pas
    /// piloté ici (<c>RefreshLocalAuthority</c>) — c'est le même critère qui distingue déjà local et
    /// distant pour la caméra, repris ici plutôt qu'inventé une seconde fois. Ce composant en est le
    /// filet de sécurité : si un avatar apparaît, disparaît ou change de main sans que ce réglage
    /// ait encore tourné — une naissance en cours de partie, une scène ouverte hors du montage
    /// habituel — deux écouteurs actifs rendraient le son faux, et Unity le dit dans la console à
    /// chaque image.
    ///
    /// Posé une fois par scène par le montage, à côté du <see cref="SoundDirector"/>.
    /// </summary>
    public class SoundListenerRig : MonoBehaviour
    {
        private void LateUpdate()
        {
            foreach (AudioListener listener in FindObjectsByType<AudioListener>(FindObjectsSortMode.None))
            {
                PlayerMovement owner = listener.GetComponentInParent<PlayerMovement>();

                // Un écouteur qui n'appartient à aucun avatar — celui du menu, posé par
                // SceneBuilder.EnsureCamera dans les scènes sans joueur — n'est pas son affaire :
                // il n'y a là ni local ni distant à départager.
                if (owner == null)
                {
                    continue;
                }

                listener.enabled = owner.IsLocalPlayer;
            }
        }
    }
}
