using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.UI
{
    /// <summary>
    /// La touche d'échappement, et ce qu'elle fait : faire marche arrière.
    ///
    /// Elle referme d'abord ce qui est ouvert — shop, armurerie, tableau de quêtes — et n'ouvre le
    /// menu que lorsqu'il n'y a plus rien à refermer. Une touche qui ouvrirait le menu par-dessus
    /// un panneau déjà ouvert empilerait deux interfaces sur le même écran, et il faudrait deux
    /// gestes pour revenir au jeu là où l'on en attendait un.
    ///
    /// Le composant est à part du menu qu'il ouvre, et c'est nécessaire : un panneau fermé est un
    /// objet éteint, qui ne reçoit plus rien. Il ne pourrait donc pas guetter la touche qui le
    /// rallume.
    /// </summary>
    public class PauseMenuToggle : MonoBehaviour
    {
        [SerializeField] private InputActionReference _cancelAction;
        [SerializeField] private PausePanel _panel;

        private void OnEnable()
        {
            if (_cancelAction != null)
            {
                _cancelAction.action.Enable();
                _cancelAction.action.performed += OnCancelPerformed;
            }
        }

        private void OnDisable()
        {
            if (_cancelAction != null)
            {
                _cancelAction.action.performed -= OnCancelPerformed;
            }
        }

        private void OnCancelPerformed(InputAction.CallbackContext context)
        {
            if (_panel == null)
            {
                return;
            }

            if (InteractablePanel.IsAnyOpen)
            {
                InteractablePanel.CloseAll();
                return;
            }

            _panel.Open();
        }
    }
}
