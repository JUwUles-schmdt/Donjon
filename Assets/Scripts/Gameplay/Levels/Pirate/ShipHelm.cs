using Donjon.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Le gouvernail : s'en approcher et presser la touche d'interaction met le joueur à la barre,
    /// où ses touches de déplacement pilotent le navire au lieu de ses jambes.
    ///
    /// C'est la même action de déplacement que d'ordinaire, et non un jeu de touches à part : sur
    /// un clavier AZERTY elle tombe déjà sur Z, Q et D, l'Input System liant les touches par leur
    /// position physique. En inventer d'autres n'aurait fait qu'ajouter une chose à apprendre.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ShipHelm : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference _interactAction;
        [SerializeField] private InputActionReference _moveAction;

        [Header("Bateau")]
        [SerializeField] private ShipController _ship;

        [Header("UI")]
        [SerializeField] private GameObject _promptUI;

        private PlayerMovement _pilot;
        private PlayerMovement _playerInRange;

        /// <summary>Le joueur actuellement à la barre, ou null si personne ne tient le gouvernail.</summary>
        public PlayerMovement Pilot => _pilot;

        private void OnEnable()
        {
            if (_interactAction != null)
            {
                _interactAction.action.Enable();
                _interactAction.action.performed += OnInteractPerformed;
            }

            _moveAction?.action.Enable();
        }

        private void OnDisable()
        {
            if (_interactAction != null)
            {
                _interactAction.action.performed -= OnInteractPerformed;
            }

            // La barre est lâchée avant tout le reste : un niveau qui se termine pendant qu'un
            // joueur tient le gouvernail le laisserait sinon paralysé dans le hub.
            ReleaseHelm();
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerMovement player = other.GetComponentInParent<PlayerMovement>();

            if (player == null || !player.IsLocalPlayer)
            {
                return;
            }

            _playerInRange = player;
            ShowPrompt(true);
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerMovement player = other.GetComponentInParent<PlayerMovement>();

            if (player == null || player != _playerInRange)
            {
                return;
            }

            // S'éloigner du gouvernail, c'est le lâcher : sans cela un joueur tombé à la mer
            // continuerait de piloter depuis l'eau.
            if (_pilot == player)
            {
                ReleaseHelm();
            }

            _playerInRange = null;
            ShowPrompt(false);
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            if (_pilot != null)
            {
                ReleaseHelm();
                ShowPrompt(_playerInRange != null);
                return;
            }

            if (_playerInRange == null)
            {
                return;
            }

            _pilot = _playerInRange;
            _pilot.SetControlLocked(true);
            ShowPrompt(false);
        }

        private void ReleaseHelm()
        {
            if (_pilot != null)
            {
                _pilot.SetControlLocked(false);
                _pilot = null;
            }

            _ship?.ReleaseHelm();
        }

        private void Update()
        {
            if (_pilot == null || _ship == null || _moveAction == null)
            {
                return;
            }

            Vector2 input = _moveAction.action.ReadValue<Vector2>();

            // Seule la poussée en avant est transmise : le navire n'a pas de marche arrière.
            _ship.SetHelmInput(Mathf.Max(0f, input.y), input.x);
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
