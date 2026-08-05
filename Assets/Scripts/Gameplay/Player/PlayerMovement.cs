using Donjon.Core.Net;
using Donjon.Core.Session;
using Fusion;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// Le déplacement de l'avatar, sous deux régimes selon que la partie est en réseau ou non.
    ///
    /// Hors ligne, il lit les périphériques et bouge dans <see cref="Update"/> et
    /// <see cref="FixedUpdate"/> : c'est le jeu tel qu'il a toujours fonctionné, et rien n'y change.
    ///
    /// En ligne, il ne lit plus rien : il reçoit les intentions du joueur par le simulateur et les
    /// applique dans <see cref="FixedUpdateNetwork"/>. La différence n'est pas cosmétique — le pas
    /// de simulation est le même sur toutes les machines, ce qui n'est vrai d'aucune image
    /// d'affichage, et c'est la seule façon que deux joueurs voient la même chose se produire.
    ///
    /// Les deux régimes cohabitent dans le même composant plutôt que dans deux, parce que tout ce
    /// qui suit la lecture des touches — l'orientation, la projection, l'élan d'un pont — est
    /// identique. En écrire deux versions les aurait fait diverger au premier réglage.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class PlayerMovement : NetworkBehaviour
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

        /// <summary>
        /// Vrai quand cet avatar est né du réseau et y est vivant. C'est ce qui départage les deux
        /// régimes : un avatar posé par le montage n'a pas d'objet réseau, et se pilote seul.
        /// </summary>
        private bool IsNetworked => Object != null && Object.IsValid;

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

        /// <summary>
        /// Accélère le pas, pour de bon. Les trouvailles d'un niveau vivent sur l'avatar, et c'est
        /// le retour au hub qui le remet d'aplomb — pas la fin du niveau.
        /// </summary>
        public void AddSpeedBonus(float amount)
        {
            _moveSpeed = Mathf.Max(0.5f, _moveSpeed + amount);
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

        /// <summary>
        /// Prend note de ce qui est piloté sur cette machine. C'est cette réponse qui allume la
        /// caméra — et l'écouteur audio qu'elle porte — sur un seul avatar : allumés sur les
        /// quatre, ils donneraient quatre points de vue et quatre fois le son.
        /// </summary>
        private void RefreshLocalAuthority()
        {
            if (IsNetworked)
            {
                // En réseau, la question est tranchée par le simulateur : est local celui dont
                // cette machine fournit les intentions, et lui seul.
                _isLocalPlayer = Object.HasInputAuthority;
                _cameraPivot.gameObject.SetActive(_isLocalPlayer);
                return;
            }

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
                _sessionPlayer ??= session.LocalPlayer;
                _isLocalPlayer = _sessionPlayer == null || _sessionPlayer == session.LocalPlayer;
            }

            _cameraPivot.gameObject.SetActive(_isLocalPlayer);
        }

        /// <summary>
        /// L'avatar vient de naître du réseau. Son corps physique est rendu cinématique partout où
        /// il n'est qu'une copie : le simulateur y écrit la position venue de l'hôte, et une
        /// physique locale qui continuerait de le pousser se disputerait chaque image avec elle.
        /// </summary>
        public override void Spawned()
        {
            RefreshLocalAuthority();

            if (_rigidbody != null)
            {
                _rigidbody.isKinematic = !HasStateAuthority;
            }
        }

        /// <summary>
        /// Le pas de simulation, joué à la même cadence sur toutes les machines. Les intentions
        /// viennent du joueur qui tient cet avatar, où qu'il soit assis.
        /// </summary>
        public override void FixedUpdateNetwork()
        {
            if (!GetInput(out PlayerNetworkInput input))
            {
                // Pas d'intentions pour ce pas : celles du pas précédent ne sont pas rejouées, ce
                // qui ferait avancer tout seul un joueur dont la connexion hoquette.
                _moveInput = Vector2.zero;
                return;
            }

            _moveInput = IsDowned || _isControlLocked ? Vector2.zero : input.Move;

            Transform checkPoint = _groundCheck != null ? _groundCheck : transform;
            _isGrounded = Physics.CheckSphere(checkPoint.position, _groundCheckRadius, _groundLayer);

            _yaw += input.Look.x * _mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch - input.Look.y * _mouseSensitivity, _minPitch, _maxPitch);

            if (input.IsPressed(PlayerNetworkInput.JumpBit) && _isGrounded && !IsDowned)
            {
                _rigidbody.AddForce(Vector3.up * _jumpForce, ForceMode.Impulse);
            }

            _knockback *= Mathf.Exp(-_knockbackDamping * Runner.DeltaTime);

            _rigidbody.MoveRotation(Quaternion.Euler(0f, _yaw, 0f));
            Move();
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
            // En réseau, les intentions sont relevées par l'amorce et appliquées au pas de
            // simulation : il ne reste ici que ce qui appartient à cette machine seule — son
            // curseur et l'inclinaison de sa propre caméra.
            if (IsNetworked)
            {
                UpdateLocalView();
                return;
            }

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

            if (!UpdateLocalView())
            {
                return;
            }

            Vector2 lookInput = _lookAction.action.ReadValue<Vector2>();
            _yaw += lookInput.x * _mouseSensitivity;
            _pitch = Mathf.Clamp(_pitch - lookInput.y * _mouseSensitivity, _minPitch, _maxPitch);
            _cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
        }

        /// <summary>
        /// Ce qui ne regarde que cette machine : son curseur et l'inclinaison de sa caméra. Rend
        /// vrai quand le joueur a la main, c'est-à-dire quand il reste quelque chose à lire.
        ///
        /// Un panneau ouvert la lui retire : ni pivot de caméra, ni reverrouillage du curseur,
        /// sinon cliquer dans le shop ferait tourner le joueur sur lui-même.
        /// </summary>
        private bool UpdateLocalView()
        {
            if (!_isLocalPlayer || IsDowned || UI.InteractablePanel.IsAnyOpen)
            {
                return false;
            }

            if (Cursor.lockState != CursorLockMode.Locked && Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
            }

            // L'inclinaison est appliquée à chaque image et non au pas de simulation : la vue doit
            // suivre la souris sans attendre, y compris entre deux pas.
            _cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            return true;
        }

        private void FixedUpdate()
        {
            // En réseau, le déplacement se joue au pas de simulation et nulle part ailleurs :
            // le rejouer ici le ferait avancer deux fois sur la machine qui le pilote.
            if (IsNetworked)
            {
                return;
            }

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
            // En réseau, le saut voyage dans les intentions : le prendre aussi ici le ferait partir
            // deux fois sur la machine qui pilote cet avatar.
            if (IsNetworked || !_isGrounded || IsDowned)
            {
                return;
            }

            _rigidbody.AddForce(Vector3.up * _jumpForce, ForceMode.Impulse);
        }
    }
}
