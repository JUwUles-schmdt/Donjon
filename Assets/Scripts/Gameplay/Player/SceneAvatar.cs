using Donjon.Core.Net;
using UnityEngine;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// L'avatar que le montage laisse dans chaque scène, et qui s'efface dès qu'une partie en
    /// réseau prend la main.
    ///
    /// Les deux façons de jouer ont besoin d'avatars posés autrement : hors ligne, la scène en
    /// contient un, prêt à jouer même ouverte directement dans l'éditeur ; en ligne, c'est l'hôte
    /// qui les crée, un par joueur, et celui de la scène ferait un cinquième personnage que
    /// personne ne pilote et que les autres machines ne verraient pas.
    ///
    /// L'effacement se fait ici et non dans le créateur d'avatars : c'est une propriété de
    /// l'exemplaire posé, qui doit disparaître quel que soit ce qui le remplace.
    /// </summary>
    public class SceneAvatar : MonoBehaviour
    {
        private void Start()
        {
            // En Start et non en Awake : le simulateur démarre avec l'amorce, et l'interroger trop
            // tôt donnerait « hors ligne » sur une machine qui est en train de se connecter.
            if (NetworkLauncher.Instance != null && NetworkLauncher.Instance.IsConnected)
            {
                Destroy(gameObject);
            }
        }
    }
}
