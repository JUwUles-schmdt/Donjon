using UnityEngine;

namespace Donjon.UI
{
    /// <summary>
    /// Un panneau du hub qu'un point d'intérêt ouvre et referme. Compter les panneaux ouverts ici
    /// plutôt que dans chacun d'eux est ce qui permet au déplacement de savoir qu'une interface a
    /// pris la main, sans connaître ni le shop ni le tableau de quêtes.
    /// </summary>
    public abstract class InteractablePanel : MonoBehaviour
    {
        private static int s_openPanels;

        /// <summary>
        /// Vrai tant qu'un panneau est ouvert, quel qu'il soit. Le déplacement s'en sert pour ne pas
        /// faire pivoter la caméra ni reverrouiller le curseur pendant qu'on clique dans une interface.
        /// </summary>
        public static bool IsAnyOpen => s_openPanels > 0;

        public bool IsOpen => gameObject.activeSelf;

        public void Open() => gameObject.SetActive(true);

        public void Close() => gameObject.SetActive(false);

        protected virtual void OnEnable()
        {
            s_openPanels++;
        }

        protected virtual void OnDisable()
        {
            // Un panneau détruit alors qu'il est ouvert ne doit pas laisser le compteur en négatif,
            // sinon plus aucun panneau ne serait jamais considéré comme fermé.
            s_openPanels = Mathf.Max(0, s_openPanels - 1);
        }
    }
}
