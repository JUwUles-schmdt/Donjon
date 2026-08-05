using System.Collections.Generic;
using UnityEngine;

namespace Donjon.UI
{
    /// <summary>
    /// Un panneau du hub qu'un point d'intérêt ouvre et referme. Tenir la liste des panneaux
    /// ouverts ici plutôt que dans chacun d'eux est ce qui permet au déplacement de savoir qu'une
    /// interface a pris la main, sans connaître ni le shop ni le tableau de quêtes.
    ///
    /// La liste sert aussi à les refermer tous d'un coup : la touche d'échappement doit pouvoir
    /// faire marche arrière sans avoir à connaître ce qui est ouvert.
    /// </summary>
    public abstract class InteractablePanel : MonoBehaviour
    {
        private static readonly List<InteractablePanel> s_openPanels = new List<InteractablePanel>();

        /// <summary>
        /// Vrai tant qu'un panneau est ouvert, quel qu'il soit. Le déplacement s'en sert pour ne pas
        /// faire pivoter la caméra ni reverrouiller le curseur pendant qu'on clique dans une interface.
        /// </summary>
        public static bool IsAnyOpen => s_openPanels.Count > 0;

        public bool IsOpen => gameObject.activeSelf;

        public void Open() => gameObject.SetActive(true);

        public void Close() => gameObject.SetActive(false);

        /// <summary>
        /// Referme tout ce qui est ouvert. Parcouru à l'envers : chaque fermeture retire son
        /// panneau de la liste, et la parcourir à l'endroit en sauterait un sur deux.
        /// </summary>
        public static void CloseAll()
        {
            for (int i = s_openPanels.Count - 1; i >= 0; i--)
            {
                if (s_openPanels[i] != null)
                {
                    s_openPanels[i].Close();
                }
            }

            s_openPanels.Clear();
        }

        protected virtual void OnEnable()
        {
            if (!s_openPanels.Contains(this))
            {
                s_openPanels.Add(this);
            }

            RefreshCursor();
        }

        protected virtual void OnDisable()
        {
            // Un panneau détruit alors qu'il est ouvert ne doit pas rester compté, sinon plus aucun
            // panneau ne serait jamais considéré comme fermé et la vue ne répondrait plus.
            s_openPanels.Remove(this);
            RefreshCursor();
        }

        /// <summary>
        /// Libère le curseur tant qu'un panneau est ouvert, et le reverrouille quand le dernier se
        /// referme, pour que la caméra ne pivote pas pendant qu'on clique dans une interface.
        ///
        /// La règle vit ici, et non chez le point d'intérêt qui ouvre le panneau : chaque panneau
        /// porte aussi son propre bouton « Fermer », qui ne repasse pas par lui. Le curseur restait
        /// alors libre, et la vue ne répondait plus.
        /// </summary>
        private static void RefreshCursor()
        {
            bool isFree = IsAnyOpen;
            Cursor.lockState = isFree ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = isFree;
        }
    }
}
