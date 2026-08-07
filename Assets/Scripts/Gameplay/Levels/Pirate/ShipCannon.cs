using Donjon.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Le canon de poupe : s'en approcher et presser la touche d'interaction met un joueur derrière
    /// la culasse, où son regard pointe la volée et où sa touche d'attaque tire.
    ///
    /// C'est la réponse de l'équipe aux chaloupes. Sans lui, tout ce qui vient de la mer était à
    /// subir : on tenait la barre, on encaissait les bordées, et la seule décision du niveau était
    /// la route. Le canon fait de l'équipage deux postes plutôt qu'un — qui pilote ne tire pas — et
    /// c'est ce partage qui rend la traversée jouable à plusieurs.
    ///
    /// La visée est celle du regard, et non une roue à tourner. Le joueur voit déjà où il regarde,
    /// et lui demander d'orienter une pièce d'artillerie à part reviendrait à lui faire viser deux
    /// fois la même chose.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ShipCannon : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference _interactAction;
        [SerializeField] private InputActionReference _fireAction;

        [Header("Pièce")]
        [Tooltip("La volée, qui pivote vers là où vise le servant.")]
        [SerializeField] private Transform _barrel;

        [Tooltip("La bouche, d'où part le boulet. Devant la volée, jamais dedans.")]
        [SerializeField] private Transform _muzzle;

        [Tooltip("Le boulet à recopier, tenu éteint dans la scène.")]
        [SerializeField] private GameObject _ballTemplate;

        [Header("Tir")]
        [SerializeField] private float _damage = 30f;
        [SerializeField] private float _secondsBetweenShots = 1.6f;

        [Header("UI")]
        [SerializeField] private GameObject _promptUI;

        private PlayerMovement _gunner;
        private PlayerMovement _playerInRange;
        private PlayerWeapon _gunnerWeapon;
        private float _nextShotTime;

        /// <summary>Vrai quand un joueur tient la pièce.</summary>
        public bool IsManned => _gunner != null;

        /// <summary>
        /// L'avancement du rechargement, de 0 au moment du coup à 1 quand la pièce est de nouveau
        /// prête. Même forme que la cadence d'une arme, pour qu'un affichage puisse s'y brancher.
        /// </summary>
        public float CooldownProgress
        {
            get
            {
                if (_secondsBetweenShots <= 0f)
                {
                    return 1f;
                }

                return Mathf.Clamp01(1f - (_nextShotTime - Time.time) / _secondsBetweenShots);
            }
        }

        private void OnEnable()
        {
            if (_interactAction != null)
            {
                _interactAction.action.Enable();
                _interactAction.action.performed += OnInteractPerformed;
            }

            if (_fireAction != null)
            {
                _fireAction.action.Enable();
                _fireAction.action.performed += OnFirePerformed;
            }
        }

        private void OnDisable()
        {
            if (_interactAction != null)
            {
                _interactAction.action.performed -= OnInteractPerformed;
            }

            if (_fireAction != null)
            {
                _fireAction.action.performed -= OnFirePerformed;
            }

            // La pièce est lâchée avant tout le reste : un niveau qui se termine pendant qu'un
            // joueur sert le canon le laisserait sinon paralysé et désarmé dans le hub.
            Release();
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

            // S'éloigner de la pièce, c'est la lâcher : sans cela, un joueur tombé à la mer
            // continuerait de canonner depuis l'eau.
            if (_gunner == player)
            {
                Release();
            }

            _playerInRange = null;
            ShowPrompt(false);
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            if (_gunner != null)
            {
                Release();
                ShowPrompt(_playerInRange != null);
                return;
            }

            if (_playerInRange == null)
            {
                return;
            }

            _gunner = _playerInRange;
            _gunner.SetControlLocked(true);

            // Sa propre arme est bridée le temps du service : c'est la même touche qui tire, et
            // sans cela chaque boulet s'accompagnerait d'un coup d'épée dans le vide.
            _gunnerWeapon = _gunner.GetComponent<PlayerWeapon>();
            _gunnerWeapon?.SetAttackLocked(true);

            ShowPrompt(false);
        }

        private void OnFirePerformed(InputAction.CallbackContext context)
        {
            if (_gunner == null || Time.time < _nextShotTime || _ballTemplate == null || _muzzle == null)
            {
                return;
            }

            _nextShotTime = Time.time + _secondsBetweenShots;

            // Le boulet naît hors de toute hiérarchie : rattaché au navire, il aurait hérité de son
            // échelle et aurait voyagé avec sa coque au lieu de la quitter.
            GameObject ball = Instantiate(_ballTemplate, _muzzle.position, _muzzle.rotation);
            ball.name = "CannonBall";
            ball.SetActive(true);
            // La coque qui porte la pièce est écartée du contact : le boulet part de son bordé.
            ball.GetComponent<CannonBall>()?.Launch(AimDirection(), _gunner.gameObject, _damage, true, transform.root);
        }

        private void Release()
        {
            if (_gunner != null)
            {
                _gunner.SetControlLocked(false);
                _gunner = null;
            }

            _gunnerWeapon?.SetAttackLocked(false);
            _gunnerWeapon = null;
        }

        private void Update()
        {
            if (_barrel == null)
            {
                return;
            }

            // La volée ne suit le regard que servie : lâchée, elle garde son dernier pointage
            // plutôt que de tourner toute seule au gré de qui passe devant.
            if (_gunner != null)
            {
                _barrel.rotation = Quaternion.LookRotation(AimDirection());
            }
        }

        /// <summary>
        /// Là où vise le servant : le regard de sa caméra, hauteur comprise. La caméra du joueur
        /// local fait foi — elle est la seule à savoir où il lève ou baisse les yeux, le corps de
        /// l'avatar ne tournant qu'autour de l'axe vertical.
        /// </summary>
        private Vector3 AimDirection()
        {
            Camera camera = Camera.main;

            if (camera != null)
            {
                return camera.transform.forward;
            }

            return _muzzle != null ? _muzzle.forward : transform.forward;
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
