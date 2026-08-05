using System;
using Donjon.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.Gameplay.Levels.Vault
{
    /// <summary>
    /// Un coffre du dédale : on s'en approche, on l'ouvre, on prend ce qu'il y a.
    ///
    /// Ce qu'il contient est tiré à son ouverture et non au montage. Un dédale dont les coffres
    /// seraient garnis d'avance s'apprendrait par cœur : on saurait où aller chercher le soin, et
    /// le reste du plan ne servirait plus à rien. Tiré à l'ouverture, chaque coffre est un pari,
    /// et le détour qu'on fait pour l'atteindre en est un aussi.
    ///
    /// Il ne se referme jamais. Ce qui a été pris est pris — c'est ce qui fait qu'explorer plus
    /// loin vaut mieux que revenir sur ses pas.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Chest : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference _interactAction;

        [Header("Aspect")]
        [Tooltip("Ce qui change de couleur une fois le coffre vidé.")]
        [SerializeField] private Renderer _lid;

        [SerializeField] private Color _openedColor = new Color(0.28f, 0.26f, 0.24f);

        [Header("UI")]
        [SerializeField] private GameObject _promptUI;

        private static readonly int s_baseColor = Shader.PropertyToID("_BaseColor");

        private PlayerPowerUps _playerInRange;
        private MaterialPropertyBlock _block;
        private bool _isOpened;

        /// <summary>Émis à l'ouverture, avec ce qui en est sorti.</summary>
        public event Action<Chest, PowerUpKind> Opened;

        public bool IsOpened => _isOpened;

        private void OnEnable()
        {
            if (_interactAction != null)
            {
                _interactAction.action.Enable();
                _interactAction.action.performed += OnInteractPerformed;
            }
        }

        private void OnDisable()
        {
            if (_interactAction != null)
            {
                _interactAction.action.performed -= OnInteractPerformed;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerPowerUps player = other.GetComponentInParent<PlayerPowerUps>();

            if (player == null || _isOpened)
            {
                return;
            }

            _playerInRange = player;
            ShowPrompt(true);
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerPowerUps player = other.GetComponentInParent<PlayerPowerUps>();

            if (player != null && player == _playerInRange)
            {
                _playerInRange = null;
                ShowPrompt(false);
            }
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            if (_isOpened || _playerInRange == null)
            {
                return;
            }

            _isOpened = true;
            ShowPrompt(false);

            PowerUpKind found = (PowerUpKind)UnityEngine.Random.Range(0, Enum.GetValues(typeof(PowerUpKind)).Length);
            _playerInRange.Collect(found);
            Paint(_openedColor);

            Opened?.Invoke(this, found);
        }

        /// <summary>
        /// Teinte le couvercle sans toucher au matériau : il est partagé par tous les coffres, et
        /// l'écrire ici les ouvrirait tous d'un coup.
        /// </summary>
        private void Paint(Color color)
        {
            if (_lid == null)
            {
                return;
            }

            _block ??= new MaterialPropertyBlock();
            _lid.GetPropertyBlock(_block);
            _block.SetColor(s_baseColor, color);
            _lid.SetPropertyBlock(_block);
        }

        private void ShowPrompt(bool visible)
        {
            if (_promptUI != null)
            {
                _promptUI.SetActive(visible);
            }
        }
    }
}
