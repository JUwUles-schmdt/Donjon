using Donjon.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.UI
{
    /// <summary>
    /// Le point de vente du hub : affiche une invite quand le joueur s'approche, ouvre le shop
    /// piloté par la progression, et le referme dès qu'il s'éloigne.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ShopInteractable : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference _interactAction;

        [Header("UI")]
        [SerializeField] private GameObject _promptUI;
        [SerializeField] private ShopPanel _shopPanel;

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
            CloseShop();
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            if (!_playerInRange)
            {
                return;
            }

            ToggleShop();
        }

        private void ToggleShop()
        {
            if (_shopPanel == null)
            {
                return;
            }

            if (_shopPanel.IsOpen)
            {
                CloseShop();
                return;
            }

            _shopPanel.Open();
            _promptUI.SetActive(false);
            SetCursorFree(true);
        }

        private void CloseShop()
        {
            if (_shopPanel == null || !_shopPanel.IsOpen)
            {
                return;
            }

            _shopPanel.Close();
            _promptUI.SetActive(_playerInRange);
            SetCursorFree(false);
        }

        /// <summary>
        /// Libère le curseur pendant qu'un panneau est ouvert, et le reverrouille à la fermeture,
        /// pour que la caméra ne pivote pas pendant qu'on clique dans le shop.
        /// </summary>
        private static void SetCursorFree(bool isFree)
        {
            Cursor.lockState = isFree ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = isFree;
        }
    }
}
