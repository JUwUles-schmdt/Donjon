using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.UI
{
    /// <summary>
    /// La touche de tabulation, et ce qu'elle fait : montrer l'équipe, puis la ranger.
    ///
    /// Elle bascule au lieu de se tenir enfoncée. C'est ce que demandent les infobulles : un panneau
    /// qui ne dure que le temps d'un appui ne se survole pas, et il faudrait tenir la touche d'une
    /// main pendant qu'on cherche une case de l'autre.
    ///
    /// Elle refuse de s'ouvrir par-dessus autre chose. Le shop, l'armurerie et le menu de pause ont
    /// déjà libéré le curseur pour leurs propres boutons ; y superposer une liste ferait deux
    /// interfaces sur le même écran, dont l'une masquerait ce qu'on était en train de faire.
    ///
    /// Le composant est à part du panneau qu'il ouvre, et c'est nécessaire : un panneau fermé est un
    /// objet éteint, qui ne reçoit plus rien. Il ne pourrait donc pas guetter la touche qui le rallume.
    /// </summary>
    public class RosterToggle : MonoBehaviour
    {
        [SerializeField] private InputActionReference _rosterAction;
        [SerializeField] private RosterPanel _panel;

        private void OnEnable()
        {
            if (_rosterAction != null)
            {
                _rosterAction.action.Enable();
                _rosterAction.action.performed += OnRosterPerformed;
            }
        }

        private void OnDisable()
        {
            if (_rosterAction != null)
            {
                _rosterAction.action.performed -= OnRosterPerformed;
            }
        }

        private void OnRosterPerformed(InputAction.CallbackContext context)
        {
            if (_panel == null)
            {
                return;
            }

            if (_panel.IsOpen)
            {
                _panel.Close();
                return;
            }

            if (InteractablePanel.IsAnyOpen)
            {
                return;
            }

            _panel.Open();
        }
    }
}
