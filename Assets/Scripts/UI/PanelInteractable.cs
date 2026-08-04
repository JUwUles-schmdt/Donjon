using Donjon.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.UI
{
    /// <summary>
    /// Un point d'intérêt du hub : affiche une invite quand le joueur s'approche, ouvre le panneau
    /// qui lui est rattaché, et le referme dès qu'il s'éloigne. Le comptoir du shop et le tableau
    /// de quêtes sont deux instances de ce même composant réglées sur des panneaux différents :
    /// ajouter un point d'intérêt au hub ne demande donc aucune ligne de code.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class PanelInteractable : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference _interactAction;

        [Header("UI")]
        [SerializeField] private GameObject _promptUI;
        [SerializeField] private InteractablePanel _panel;

        private bool _playerInRange;

        private void OnEnable()
        {
            _interactAction.action.Enable();
            _interactAction.action.performed += OnInteractPerformed;
        }

        private void OnDisable()
        {
            _interactAction.action.performed -= OnInteractPerformed;
            _interactAction.action.Disable();
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerMovement player = other.GetComponentInParent<PlayerMovement>();
            if (player == null || !player.IsLocalPlayer)
            {
                return;
            }

            _playerInRange = true;
            _promptUI.SetActive(true);
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerMovement player = other.GetComponentInParent<PlayerMovement>();
            if (player == null || !player.IsLocalPlayer)
            {
                return;
            }

            _playerInRange = false;
            _promptUI.SetActive(false);
            ClosePanel();
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            if (!_playerInRange)
            {
                return;
            }

            TogglePanel();
        }

        private void TogglePanel()
        {
            if (_panel == null)
            {
                return;
            }

            if (_panel.IsOpen)
            {
                ClosePanel();
                return;
            }

            _panel.Open();
            _promptUI.SetActive(false);
        }

        private void ClosePanel()
        {
            if (_panel == null || !_panel.IsOpen)
            {
                return;
            }

            _panel.Close();
            _promptUI.SetActive(_playerInRange);
        }
    }
}
