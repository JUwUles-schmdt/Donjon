using Donjon.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.UI
{
    [RequireComponent(typeof(Collider))]
    public class ShopInteractable : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference _interactAction;

        [Header("UI")]
        [SerializeField] private GameObject _promptUI;
        [SerializeField] private GameObject _shopPanel;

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
            bool isOpen = !_shopPanel.activeSelf;
            _shopPanel.SetActive(isOpen);
            _promptUI.SetActive(!isOpen);
        }

        private void CloseShop()
        {
            _shopPanel.SetActive(false);
        }
    }
}
