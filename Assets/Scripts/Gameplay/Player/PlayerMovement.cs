using Donjon.Core.Session;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.Gameplay.Player
{
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerMovement : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference _moveAction;
        [SerializeField] private InputActionReference _lookAction;
        [SerializeField] private InputActionReference _jumpAction;

        [Header("Mouvement")]
        [SerializeField] private float _moveSpeed = 5f;

        [Tooltip("Vitesse à laquelle une projection s'éteint. Plus haut, plus court.")]
        [SerializeField] private float _knockbackDamping = 4f;

        [Header("Saut")]
        [SerializeField] private float _jumpForce = 5f;
        [SerializeField] private LayerMask _groundLayer;
        [SerializeField] private Transform _groundCheck;
        [SerializeField] private float _groundCheckRadius = 0.2f;

        [Header("Caméra")]
        [SerializeField] private float _mouseSensitivity = 0.1f;
        [SerializeField] private float _minPitch = -80f;
        [SerializeField] private float _maxPitch = 80f;
        [SerializeField] private Transform _cameraPivot;

        private Rigidbody _rigidbody;
        private Vector2 _moveInput;
        private bool _isGrounded;
        private float _yaw;
        private float _pitch;
        private bool _isLocalPlayer;
        private SessionPlayer _sessionPlayer;
        private PlayerHealth _health;
        private bool _isControlLocked;
        private Vector3 _platformVelocity;
        private bool _isRidingPlatform;
        private Vector3 _knockback;

        /// <summary>Un joueur à terre est immobilisé jusqu'à ce qu'un coéquipier le relève.</summary>
        private bool IsDowned => _health != null && _health.IsDowned;

        public bool IsLocalPlayer => _isLocalPlayer;

        /// <summary>
        /// Retire ses jambes au joueur sans lui retirer sa vue : c'est ce qui permet à un
        /// gouvernail de prendre ses touches de déplacement pendant qu'il regarde où il va.
        /// </summary>
        public void SetControlLocked(bool locked)
        {
            _isControlLocked = locked;
        }

        /// <summary>
        /// Le déplacement du support sur lequel le joueur se tient, ajouté au sien.
        ///
        /// Ajouté à sa vitesse plutôt qu'appliqué à sa position : le déplacement écrase la vitesse
        /// du corps à chaque pas de physique, et un joueur poussé par ailleurs serait ramené sur
        /// place dans la même image.
        /// </summary>
        public void SetPlatformVelocity(Vector3 velocity)
        {
            _platformVelocity = velocity;
            _isRidingPlatform = true;
        }

        /// <summary>
        /// Le joueur quitte son support, sans perdre l'élan qu'il en avait.
        ///
        /// C'est ce qui rend le saut praticable sur un bateau en marche : sans cet élan conservé,
        /// quitter le pont couperait net la vitesse du navire, qui poursuivrait sa route pendant
        /// que le sauteur retomberait sur place — c'est-à-dire à la mer. L'élan ne s'éteint qu'au
        /// contact d'un sol immobile.
        /// </summary>
        public void ReleasePlatform()
        {
            _isRidingPlatform = false;
        }

        /// <summary>
        /// Projette le joueur, le temps que la poussée s'éteigne.
        ///
        /// Une impulsion sur le corps ne servirait à rien : le déplacement réécrit la vitesse
        /// horizontale à chaque pas de physique, et l'aurait effacée avant la fin de l'image.
        /// La poussée est donc tenue à part, ajoutée au mouvement et amortie d'elle-même.
        /// </summary>
        public void ApplyKnockback(Vector3 velocity)
        {
            _knockback = velocity;
        }

        /// <summary>
        /// La direction que le joueur demande, à plat et en repère du monde, ou celle de son regard
        /// quand il ne demande rien.
        ///
        /// C'est de là que part une ruée : s'élancer toujours droit devant obligerait à se tourner
        /// pour esquiver de côté, c'est-à-dire à perdre de vue ce qu'on esquive.
        /// </summary>
        public Vector3 IntendedDirection
        {
            get
            {
                Vector3 direction = transform.right * _moveInput.x + transform.forward * _moveInput.y;
                direction.y = 0f;

                return direction.sqrMagnitude <= 0.0001f ? transform.forward : direction.normalized;
            }
        }

        /// <summary>Le joueur de session que cet avatar incarne, une fois assigné.</summary>
        public SessionPlayer SessionPlayer => _sessionPlayer;

        private void Awake()
        {
            _rigidbody = GetComponent<Rigidbody>();
            _rigidbody.freezeRotation = true;
            _yaw = transform.eulerAngles.y;
            _health = GetComponent<PlayerHealth>();

            RefreshLocalAuthority();
        }

        /// <summary>
        /// Rattache cet avatar à un joueur de la session. Sans assignation explicite, l'avatar
        /// incarne le joueur local, ce qui couvre le cas d'une partie solo.
        /// </summary>
        public void AssignSessionPlayer(SessionPlayer sessionPlayer)
        {
            _sessionPlayer = sessionPlayer;
            RefreshLocalAuthority();
        }

        private void RefreshLocalAuthority()
        {
            GameSession session = GameSession.Instance;

            if (session == null)
            {
                // Cas d'une scène ouverte sans session, typiquement en cours de montage :
                // l'avatar reste pilotable pour ne pas bloquer les essais dans l'éditeur.
                Debug.LogWarning($"{nameof(PlayerMovement)} : aucune session active, l'avatar est traité comme local.", this);
                _isLocalPlayer = true;
            }
            else
            {
                // TODO(Fusion) : une fois Photon Fusion 2 intégré, remplacer cette comparaison par
                // _isLocalPlayer = _networkObject.HasInputAuthority;
                // pour n'activer la caméra (et l'AudioListener qu'elle porte) que sur le
                // joueur local — sinon chaque client instancie une caméra/AudioListener
                // actifs par joueur distant. Voir CLAUDE.md, section "Multijoueur".
                _sessionPlayer ??= session.LocalPlayer;
                _isLocalPlayer = _sessionPlayer == null || _sessionPlayer == session.LocalPlayer;
            }

            _cameraPivot.gameObject.SetActive(_isLocalPlayer);
        }

        private void OnEnable()
        {
            _moveAction.action.Enable();
            _jumpAction.action.Enable();
            _jumpAction.action.performed += OnJumpPerformed;

            if (!_isLocalPlayer)
            {
                return;
            }

            _lookAction.action.Enable();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        private void OnDisable()
        {
            _jumpAction.action.performed -= OnJumpPerformed;
            _moveAction.action.Disable();
            _jumpAction.action.Disable();
            _lookAction.action.Disable();

            if (_isLocalPlayer)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void Update()
        {
            // À terre, le joueur ne pilote plus rien : ni déplacement, ni caméra. Il reste visible
            // et attend qu'un coéquipier vienne le relever.
            _moveInput = IsDowned || _isControlLocked ? Vector2.zero : _moveAction.action.ReadValue<Vector2>();

            // Assigner un Transform "GroundCheck" (vide, placé aux pieds du personnage) donne une détection plus précise.
            Transform checkPoint = _groundCheck != null ? _groundCheck : transform;
            _isGrounded = Physics.CheckSphere(checkPoint.position, _groundCheckRadius, _groundLayer);

            // L'élan d'un support quitté ne s'éteint qu'à la retombée, et sur un sol qu'on ne
            // porte plus : le couper en l'air rendrait tout saut mortel à bord.
            if (!_isRidingPlatform && _isGrounded)
            {
                _platformVelocity = Vector3.zero;
            }

            // Amortissement exponentiel : la projection est vive au départ puis s'éteint sans
            // jamais s'arrêter net, ce qu'une soustraction linéaire donnerait.
            _knockback *= Mathf.Exp(-_knockbackDamping * Time.deltaTime);

            // Un panneau ouvert prend la main : ni pivot de caméra, ni reverrouillage du curseur,
            // sinon cliquer dans le shop ferait tourner le joueur sur lui-même.
            if (!_isLocalPlayer || IsDowned || UI.InteractablePanel.IsAnyOpen)
            {
                return;
            }

            if (Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            Vector2 lookInput = _lookAction.action.ReadValue<Vector2>();
            _yaw += lookInput.x * _mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch - lookInput.y * _mouseSensitivity, _minPitch, _maxPitch);
            _cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        private void FixedUpdate()
        {
            _rigidbody.MoveRotation(Quaternion.Euler(0f, _yaw, 0f));
            Move();
        }

        private void Move()
        {
            // Déplacement relatif à l'orientation du personnage (pilotée par la souris ci-dessus).
            Vector3 direction = transform.right * _moveInput.x + transform.forward * _moveInput.y;
            Vector3 horizontalVelocity = direction * _moveSpeed + _platformVelocity + _knockback;

            _rigidbody.linearVelocity = new Vector3(horizontalVelocity.x, _rigidbody.linearVelocity.y, horizontalVelocity.z);
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            if (!_isGrounded || IsDowned)
            {
                return;
            }

            _rigidbody.AddForce(Vector3.up * _jumpForce, ForceMode.Impulse);
        }
    }
}
