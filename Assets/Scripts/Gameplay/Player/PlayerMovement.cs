using Donjon.Core.Audio;
using Donjon.Core.Net;
using Donjon.Core.Session;
using Donjon.Gameplay.Audio;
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

        /// <summary>
        /// Le plancher mobile sous les pieds du joueur, et la pose qu'il avait au dernier pas de
        /// celui-ci.
        ///
        /// <b>C'est le joueur qui va chercher son transport, et non le plancher qui le lui
        /// applique.</b> La différence est tout sauf cosmétique, et c'est elle qui manquait aux
        /// trois corrections précédentes : un avatar porte son propre <c>NetworkTransform</c>, et
        /// une position qu'on lui écrit depuis le pas d'un <i>autre</i> objet du réseau est effacée
        /// avant d'être vue — exactement ce que <c>LevelSceneBuilder.MakeNetworked</c> dit déjà de
        /// ce qui s'écrivait dans <c>Update</c>. Le pont ne fait donc plus que désigner : il dit
        /// « tu es sur moi », et l'avatar mesure lui-même de combien ce plancher a bougé depuis la
        /// dernière fois qu'il s'en est occupé.
        ///
        /// Mesurer plutôt que recevoir a un second mérite : l'ordre d'exécution n'a plus d'
        /// importance. Que le navire joue son pas avant ou après celui-ci, la pose relevée est
        /// consommée une fois et une seule, et rien ne se perd en route.
        /// </summary>
        private Transform _platform;

        private Vector3 _platformPosition;

        private Quaternion _platformRotation;

        /// <summary>
        /// Une poussée ponctuelle demandée du dehors — une coque qui rattrape le joueur — en attente
        /// du prochain pas de celui-ci. Pour la même raison que ci-dessus : elle ne peut pas
        /// s'appliquer depuis le pas de la coque.
        /// </summary>
        private Vector3 _pendingPush;
        private Vector3 _knockback;

        /// <summary>Vitesse verticale en partie : la pesanteur y est intégrée à la main.</summary>
        private float _fallSpeed;

        /// <summary>
        /// Où regarde la machine qui tient cet avatar, à l'image et sans passer par le réseau.
        ///
        /// <b>C'est la vue, pas le cap.</b> Le cap du corps reste celui que l'hôte écrit et
        /// réplique ; ces deux angles-ci ne pilotent que la caméra de celui qui est assis devant
        /// l'écran, et n'existent que sur sa machine.
        ///
        /// Ils règlent deux défauts qui n'en font qu'un. Un client ne pouvait pas lever les yeux :
        /// l'inclinaison n'était intégrée que dans <see cref="FixedUpdateNetwork"/>, qui rend la
        /// main dès la première ligne chez qui n'a pas l'autorité — son pivot recevait donc zéro
        /// pour toujours. Et sa vue latérale était saccadée : elle se lisait sur la rotation du
        /// corps, qui fait l'aller-retour jusqu'à l'hôte et ne revient qu'au rythme des pas de
        /// simulation, soit une vue qui avance par crans pendant que la souris glisse.
        ///
        /// Découpler la vue du corps est le remède ordinaire, et il ne coûte rien de juste : ce que
        /// les autres voient de vous reste ce que l'hôte a validé, et vous seul tournez la tête sans
        /// attendre. Le corps rattrape au pas suivant, ce qui est exactement ce qu'on veut voir.
        /// </summary>
        private float _viewYaw;

        private float _viewPitch;

        /// <summary>Le temps qui sépare deux pas entendus. Purement sonore : ne règle aucune vitesse de jeu.</summary>
        private const float FootstepInterval = 0.42f;

        /// <summary>Compte à rebours avant le prochain pas entendu.</summary>
        private float _nextFootstepTime;

        /// <summary>La touche de saut du pas précédent, pour ne sauter qu'au moment où elle s'enfonce.</summary>
        private bool _wasJumpPressed;

        /// <summary>
        /// L'intention de déplacement telle qu'elle arrive, avant tout verrou.
        ///
        /// C'est par elle que le gouvernail est piloté en partie : le pilote est immobilisé à son
        /// poste, son déplacement est donc à zéro, mais ce qu'il demande continue d'arriver chez
        /// l'hôte par le chemin ordinaire des intentions. Le navire n'a ainsi besoin d'aucun message
        /// à lui.
        /// </summary>
        public Vector2 RawMoveIntent { get; private set; }

        /// <summary>
        /// La touche d'interaction, telle qu'elle arrive de la machine du joueur. C'est par elle que
        /// l'hôte sait qu'un client prend la barre : les postes du navire sont des objets du monde,
        /// et c'est l'hôte qui décide qui les tient.
        /// </summary>
        public bool InteractHeld { get; private set; }

        /// <summary>
        /// La touche d'attaque, telle qu'elle arrive de la machine du joueur.
        ///
        /// Elle est relevée ici pour la même raison que la précédente : le canon de poupe tire chez
        /// l'hôte, et l'hôte n'a pas d'autre moyen de savoir que le servant a pressé la détente. La
        /// frappe à l'arme, elle, ne passe pas par là — elle part de la machine de celui qui frappe.
        /// </summary>
        public bool AttackHeld { get; private set; }

        /// <summary>
        /// Où regarde le joueur : son cap et son inclinaison, en repère du monde.
        ///
        /// Le cap se lirait sur la rotation de l'avatar, qui est répliquée ; l'inclinaison, non —
        /// elle vit dans un pivot de caméra que seule la machine du joueur allume. Elle arrive
        /// pourtant chez l'hôte avec les intentions, et c'est de là qu'un canon pointe : viser au
        /// seul cap ferait tirer à plat une pièce que son servant lève vers un vaisseau fantôme.
        /// </summary>
        public Vector3 LookDirection => Quaternion.Euler(_pitch, _yaw, 0f) * Vector3.forward;

        /// <summary>L'identifiant du joueur qui tient cet avatar, ou moins un hors ligne.</summary>
        public int NetworkPlayerId => NetworkAuthority.PlayerIdOf(Object);

        // L'état que le pas de simulation modifie tient dans des champs ordinaires, et non dans de
        // l'état répliqué.
        //
        // Ce n'est pas un raccourci : dans cette version de Fusion, une propriété [Networked] écrite
        // dans une assembly de jeu produit un accès au champ interne `NetworkBehaviour.Ptr`, que
        // rien n'autorise depuis chez nous — l'accès échoue à l'exécution, au premier pas de
        // simulation. Fusion n'en emploie elle-même aucune dans sa partie Unity.
        //
        // Ces champs suffisent parce que seul l'hôte simule les avatars : il est le seul à les
        // écrire, et ce que les autres machines doivent en voir — la position et le cap — voyage
        // par le NetworkTransform.

        private float Yaw
        {
            get => _yaw;
            set => _yaw = value;
        }

        private float FallSpeed
        {
            get => _fallSpeed;
            set => _fallSpeed = value;
        }

        private bool JumpHeld
        {
            get => _wasJumpPressed;
            set => _wasJumpPressed = value;
        }

        private CapsuleCollider _body;
        private readonly RaycastHit[] _sweep = new RaycastHit[8];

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
        /// Vrai quand le joueur tient un poste — la barre, le canon — et non plus ses jambes.
        ///
        /// Ce n'est pas qu'une affaire de déplacement : à la barre, on ne saute pas, on ne frappe
        /// pas et on ne lance pas son tour. Le pilote sautait par-dessus le bastingage sans lâcher
        /// le gouvernail, et donnait des coups d'épée dans le vide en manœuvrant.
        /// </summary>
        public bool IsControlLocked => _isControlLocked;

        /// <summary>
        /// Le déplacement du support sur lequel le joueur se tient, ajouté au sien.
        ///
        /// Ajouté à sa vitesse plutôt qu'appliqué à sa position : le déplacement écrase la vitesse
        /// du corps à chaque pas de physique, et un joueur poussé par ailleurs serait ramené sur
        /// place dans la même image.
        /// </summary>
        public void SetPlatform(Transform platform, Vector3 velocity)
        {
            if (platform == null)
            {
                return;
            }

            // Le repère ne se reprend qu'en montant à bord. Le reprendre à chaque pas effacerait le
            // déplacement du plancher avant qu'on ait eu l'occasion de le lire, ce qui revient à ne
            // transporter personne.
            if (_platform != platform)
            {
                _platform = platform;
                _platformPosition = platform.position;
                _platformRotation = platform.rotation;
            }

            _platformVelocity = velocity;
            _isRidingPlatform = true;
        }

        /// <summary>
        /// La coque a rattrapé le joueur : elle demande qu'il soit déposé là. Mis en attente du
        /// prochain pas de l'avatar, seul moment où sa position peut être écrite sans être effacée.
        /// </summary>
        public void PushBy(Vector3 deltaPosition)
        {
            _pendingPush += deltaPosition;
        }

        /// <summary>
        /// De combien le plancher a emmené le joueur depuis la dernière fois qu'on a posé la
        /// question, et remet le repère à zéro. Rend un déplacement nul quand il n'y a pas de
        /// plancher, ou qu'il n'a pas bougé.
        ///
        /// Le transport comprend l'arc du virage, et pas seulement la route : c'est
        /// <see cref="Donjon.Core.Levels.DeckRide.Carry"/> qui le calcule, et il est éprouvé.
        /// </summary>
        private Vector3 ConsumeCarry()
        {
            Vector3 carry = _pendingPush;
            _pendingPush = Vector3.zero;

            if (_platform == null)
            {
                return carry;
            }

            Vector3 position = transform.position;

            carry += Donjon.Core.Levels.DeckRide.Carry(
                _platformPosition,
                _platformRotation,
                _platform.position,
                _platform.rotation,
                position) - position;

            _platformPosition = _platform.position;
            _platformRotation = _platform.rotation;

            return carry;
        }

        /// <summary>
        /// L'élan qu'un support a laissé au joueur, et qui s'ajoute à son pas — <b>seulement une
        /// fois le support quitté</b>.
        ///
        /// Tant qu'il se tient dessus, le pont le transporte lui-même, en déplacement (voir
        /// <see cref="ConsumeCarry"/>) : ajouter en plus la vitesse du navire à son pas le ferait avancer
        /// deux fois et l'enverrait par-dessus l'étrave. L'élan ne sert donc qu'en l'air, et c'est
        /// exactement ce à quoi il est bon — sauter du pont d'un navire lancé sans lui, c'est sauter
        /// à la mer. Il s'éteint à la retombée, sur un sol qui ne porte plus.
        /// </summary>
        private Vector3 CarriedMomentum => _isRidingPlatform ? Vector3.zero : _platformVelocity;

        /// <summary>
        /// Le rayon du corps et sa demi-hauteur, en unités du monde. Ce que doit savoir une coque
        /// pour repousser quelqu'un sans le laisser à moitié dedans.
        /// </summary>
        public float BodyRadius => _body == null
            ? 0.5f
            : _body.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z);

        public float BodyHalfHeight => _body == null
            ? 1f
            : Mathf.Max(BodyRadius, _body.height * 0.5f * transform.lossyScale.y);

        /// <summary>
        /// Emmène le joueur de ce que son plancher a parcouru, hors ligne, à la cadence de l'image.
        ///
        /// <b>À l'image, et non au pas de physique.</b> C'est ce qui fait la différence entre un
        /// pont et un pont qui tremble : hors ligne le navire avance dans <c>Update</c>, à la
        /// cadence de l'affichage, et un passager déplacé au pas de physique — cinquante fois par
        /// seconde quand l'écran en affiche cent cinquante — le suit par à-coups d'un quart de
        /// mètre. Rien ne vibre en réalité, c'est le décalage entre les deux cadences qu'on voit.
        ///
        /// Le cap n'est pas emporté. Un navire qui vire fait décrire un arc à ses passagers — leur
        /// position suit — mais ne leur tourne pas la tête : le cap du corps est celui que le joueur
        /// regarde, et le lui réécrire reviendrait à lui arracher la souris des mains à chaque coup
        /// de barre.
        /// </summary>
        private void CarryOffline()
        {
            Vector3 carry = ConsumeCarry();

            if (carry.sqrMagnitude > 0.0000001f)
            {
                _rigidbody.position += carry;
            }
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
            _platform = null;
            _isRidingPlatform = false;
        }

        /// <summary>
        /// Repose l'avatar ailleurs, d'un seul coup, et coupe tout ce qui l'emportait — sa chute,
        /// la poussée qu'il subissait, l'élan du support qu'il vient de quitter.
        ///
        /// <b>Seule la machine qui simule cet avatar le replace.</b> C'est la même règle que le pas
        /// de simulation, et pour la même raison : un client n'a que l'autorité d'entrée sur son
        /// avatar, jamais celle d'écrire son état répliqué. Une téléportation tentée chez lui serait
        /// effacée au tick suivant, après avoir fait sauter le personnage d'un écran pour rien. Chez
        /// l'hôte, elle part répliquée et vaut pour tout le monde.
        ///
        /// Ce qui l'emportait est coupé, sinon un joueur repêché à la mer arriverait sur le pont
        /// avec la vitesse de chute qu'il avait acquise, et le traverserait.
        /// </summary>
        public void Teleport(Vector3 position)
        {
            if (!NetworkAuthority.Simulates(Object))
            {
                return;
            }

            transform.position = position;
            FallSpeed = 0f;
            _knockback = Vector3.zero;
            _platformVelocity = Vector3.zero;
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
            _body = GetComponent<CapsuleCollider>();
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
        /// L'avatar vient de naître du réseau. Son corps physique devient cinématique — sur toutes
        /// les machines, y compris celle qui fait autorité.
        ///
        /// En partie, un avatar ne se déplace plus par la physique d'Unity mais par sa position,
        /// écrite au pas de simulation. Les deux ne peuvent pas cohabiter : la physique tourne à sa
        /// propre cadence et le réseau à la sienne, si bien que la position répliquée arrivait par
        /// à-coups entre deux pas de physique qui la contredisaient — d'où des coéquipiers qui
        /// avançaient par saccades et un avatar à soi qui répondait avec un aller-retour de retard.
        /// Le déplacement écrit au tick est prédit chez celui qui le pilote et interpolé chez les
        /// autres, ce qui est exactement ce qu'on veut voir.
        /// </summary>
        public override void Spawned()
        {
            RefreshLocalAuthority();

            if (_rigidbody != null)
            {
                _rigidbody.isKinematic = true;
            }

            // Le cap de départ est celui de la position d'apparition. Chez les autres machines, il
            // arrivera par la rotation répliquée.
            _yaw = transform.eulerAngles.y;
            _viewYaw = _yaw;
            _viewPitch = 0f;

            if (!_isLocalPlayer)
            {
                return;
            }

            // La vue part du cap du point d'apparition. Sans cet alignement, un avatar qui naît face
            // au sud verrait sa caméra pointer au nord jusqu'au premier mouvement de souris — et son
            // corps pivoterait d'un coup pour la rejoindre au premier pas de simulation.
            LocalInputSource.Instance?.AlignTo(_yaw);

            // La vue est allumée ici et non dans OnEnable : celui-ci passe à la naissance de
            // l'objet, avant que le simulateur ait dit à qui il appartient. Un client y voyait donc
            // _isLocalPlayer encore faux, n'allumait jamais son action de vue, et se retrouvait
            // avec une souris qui ne commandait rien.
            _lookAction.action.Enable();
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }

        /// <summary>
        /// Le pas de simulation, joué à la même cadence sur toutes les machines. Les intentions
        /// viennent du joueur qui tient cet avatar, où qu'il soit assis.
        /// </summary>
        public override void FixedUpdateNetwork()
        {
            // Seul l'hôte simule les avatars, y compris ceux des autres.
            //
            // C'est une correction d'une correction : j'avais laissé chaque machine simuler le sien
            // pour qu'il réponde sans attendre. Un client n'a pourtant pas le droit d'écrire l'état
            // répliqué d'un objet dont il n'a que l'autorité d'entrée — il n'en a que l'usage — et
            // sa tentative interrompait le pas de simulation à la première ligne. Les clients ne
            // pouvaient plus jouer du tout.
            //
            // Le prix est un aller-retour de latence sur ses propres gestes, la position revenant de
            // l'hôte. C'est le comportement d'un jeu où l'hôte fait autorité, et il est correct ; le
            // rendre instantané demande de la prédiction, c'est-à-dire de rejouer chez le client les
            // pas non encore confirmés — un chantier à part, à faire pour de bon ou pas du tout.
            if (!HasStateAuthority)
            {
                return;
            }

            if (!GetInput(out PlayerNetworkInput input))
            {
                // Pas d'intentions pour ce pas : celles du pas précédent ne sont pas rejouées, ce
                // qui ferait avancer tout seul un joueur dont la connexion hoquette.
                _moveInput = Vector2.zero;
                return;
            }

            float delta = Runner.DeltaTime;

            // Ce que le joueur demande, avant le verrou : c'est ce que lit le gouvernail chez
            // l'hôte pour manœuvrer, un pilote étant précisément un joueur immobilisé.
            RawMoveIntent = input.Move;
            InteractHeld = input.IsPressed(PlayerNetworkInput.InteractBit);
            AttackHeld = input.IsPressed(PlayerNetworkInput.AttackBit);

            _moveInput = IsDowned || _isControlLocked ? Vector2.zero : input.Move;

            Transform checkPoint = _groundCheck != null ? _groundCheck : transform;
            _isGrounded = Physics.CheckSphere(checkPoint.position, _groundCheckRadius, _groundLayer);

            // L'élan d'un support quitté ne s'éteint qu'à la retombée, et sur un sol qu'on ne porte
            // plus. Hors ligne, c'est l'image qui s'en charge ; en partie, cette image-là rend la
            // main avant d'y arriver, et l'élan restait acquis pour de bon — qui sautait du pont
            // gardait la vitesse du navire jusqu'à la fin du niveau et dérivait au-dessus de la mer.
            if (!_isRidingPlatform && _isGrounded)
            {
                _platformVelocity = Vector3.zero;
            }

            // La vue arrive faite, et n'est plus recomposée ici. Le corps porte donc exactement le
            // cap de la caméra du joueur, ce qui est la condition pour qu'avancer mène là où l'on
            // regarde — deux intégrations séparées du même mouvement de souris s'écartaient à la
            // première image sautée, et rien ne les refermait ensuite.
            Yaw = input.Look.x;
            _pitch = input.Look.y;

            // Le saut part au moment où la touche s'enfonce, et pas tant qu'elle est tenue. Les
            // intentions du réseau disent l'état d'un bouton, non son changement : une touche gardée
            // enfoncée relançait l'élan à chacun des soixante-quatre pas de la seconde, et l'on
            // partait dans le ciel.
            bool jumpPressed = input.IsPressed(PlayerNetworkInput.JumpBit);
            bool jumpStarted = jumpPressed && !JumpHeld;
            JumpHeld = jumpPressed;

            float fall = FallSpeed;

            if (_isGrounded && fall <= 0f)
            {
                // Une petite adhérence vers le bas plutôt que zéro : elle plaque l'avatar sur les
                // pentes et les plateformes au lieu de le laisser flotter d'un pas sur l'autre.
                fall = -2f;
            }

            if (jumpStarted && _isGrounded && !IsDowned && !_isControlLocked)
            {
                fall = _jumpForce;
            }

            fall += Physics.gravity.y * delta;
            _knockback *= Mathf.Exp(-_knockbackDamping * delta);

            // Le cap est écrit dans la rotation, qui est répliquée : c'est lui qui décide de la
            // direction du pas, et les deux machines doivent partir du même.
            transform.rotation = Quaternion.Euler(0f, Yaw, 0f);

            FallSpeed = fall;

            Vector3 direction = transform.right * _moveInput.x + transform.forward * _moveInput.y;
            Vector3 velocity = direction * _moveSpeed + CarriedMomentum + _knockback + Vector3.up * fall;

            // Le transport du plancher est relevé ici, dans le pas de l'avatar lui-même, et ajouté
            // à ce qu'il demande. C'est le seul endroit où sa position peut être écrite sans être
            // effacée : elle voyage par son NetworkTransform, et une écriture venue du pas d'un
            // autre objet du réseau — le navire — disparaissait avant d'être vue.
            Vector3 motion = velocity * delta + ConsumeCarry();

            // Le glissement peut encore couper la chute : c'est lui qui sait qu'on vient de poser
            // le pied sur quelque chose, et il l'écrit à son tour.
            Glide(motion);
        }

        /// <summary>
        /// Déplace l'avatar en le faisant glisser le long de ce qu'il rencontre.
        ///
        /// Écrire la position sans rien demander à personne ferait traverser les murs : le corps est
        /// cinématique en partie, et plus rien ne l'arrête. Le pas est donc balayé en avant — une
        /// capsule poussée dans le vide — puis rejoué sur ce qui reste après un contact, projeté le
        /// long de la surface. Deux passes suffisent : la première arrête le pas, la seconde le
        /// laisse filer le long du mur au lieu de s'y coller.
        /// </summary>
        private void Glide(Vector3 motion)
        {
            const float Skin = 0.02f;

            for (int pass = 0; pass < 2 && motion.sqrMagnitude > 0.000001f; pass++)
            {
                float distance = motion.magnitude;
                Vector3 direction = motion / distance;

                if (!TryHit(direction, distance + Skin, out RaycastHit hit))
                {
                    transform.position += motion;
                    return;
                }

                float travelled = Mathf.Max(0f, hit.distance - Skin);
                transform.position += direction * travelled;

                // Ce qui restait du pas est rabattu sur la surface : c'est ce qui fait qu'on longe
                // un mur pris de biais au lieu de s'y arrêter net.
                Vector3 remaining = motion - direction * travelled;
                motion = Vector3.ProjectOnPlane(remaining, hit.normal);

                if (Vector3.Dot(Vector3.up, hit.normal) > 0.5f)
                {
                    FallSpeed = Mathf.Max(FallSpeed, 0f);
                }
            }
        }

        /// <summary>
        /// Le balayage du corps dans une direction, en ignorant ce qui n'arrête personne : les
        /// volumes de déclenchement, et l'avatar lui-même.
        /// </summary>
        private bool TryHit(Vector3 direction, float distance, out RaycastHit hit)
        {
            hit = default;

            if (_body == null)
            {
                return false;
            }

            float radius = _body.radius * Mathf.Max(transform.lossyScale.x, transform.lossyScale.z);
            float half = Mathf.Max(radius, _body.height * 0.5f * transform.lossyScale.y);
            Vector3 center = transform.position + _body.center;
            Vector3 top = center + Vector3.up * (half - radius);
            Vector3 bottom = center - Vector3.up * (half - radius);

            int count = Physics.CapsuleCastNonAlloc(
                top,
                bottom,
                radius,
                direction,
                _sweep,
                distance,
                ~0,
                QueryTriggerInteraction.Ignore);

            float best = float.MaxValue;
            bool found = false;

            for (int i = 0; i < count; i++)
            {
                if (_sweep[i].collider == null
                    || _sweep[i].collider.transform.IsChildOf(transform)
                    || _sweep[i].distance >= best)
                {
                    continue;
                }

                best = _sweep[i].distance;
                hit = _sweep[i];
                found = true;
            }

            return found;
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

            // Les actions ne sont pas éteintes : elles sont partagées par tous les avatars présents
            // sur cette machine. En partie, la copie d'un coéquipier qui s'en va — ou qu'une scène
            // emporte — coupait le déplacement, le saut et la vue de celui qu'on pilote, et plus
            // rien ne les rallumait.
            if (_isLocalPlayer)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        /// <summary>
        /// Le transport du plancher, hors ligne, une fois que tout le monde a joué son image.
        ///
        /// Dans <c>LateUpdate</c> et non dans <c>Update</c> : le navire avance dans son propre
        /// <c>Update</c>, et Unity ne promet aucun ordre entre deux composants. Relevé ici, le
        /// plancher a forcément fini de bouger pour cette image-ci, et le passager le suit sans
        /// retard d'une image — c'est-à-dire sans le tremblement qu'on lui voyait.
        ///
        /// En partie, rien : le transport y est relevé dans le pas de simulation, seul endroit où
        /// la position d'un avatar peut être écrite sans être effacée par sa réplication.
        /// </summary>
        private void LateUpdate()
        {
            if (IsNetworked)
            {
                return;
            }

            CarryOffline();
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

            if (IsNetworked)
            {
                // La caméra lit l'angle là où il est tenu — chez la source d'intentions — au lieu de
                // l'intégrer une seconde fois pour son compte. C'est la même valeur que celle qui
                // part chez l'hôte, à l'image près : la vue ne peut donc plus s'écarter du corps.
                //
                // Elle est écrite en repère du monde pour se détacher du cap répliqué, qui n'arrive
                // qu'au rythme des pas de simulation : c'est ce qui rend la vue franche chez un
                // client, et l'inclinaison possible tout court.
                LocalInputSource source = LocalInputSource.Instance;

                if (source != null)
                {
                    _viewYaw = source.ViewYaw;
                    _viewPitch = source.ViewPitch;
                }

                _cameraPivot.rotation = Quaternion.Euler(_viewPitch, _viewYaw, 0f);
            }
            else
            {
                // Hors ligne, le corps tourne sur place et le pivot n'a que l'inclinaison à porter.
                _cameraPivot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }

            UpdateFootsteps();
            return true;
        }

        /// <summary>
        /// Le pas du joueur local, à la cadence, et seulement au sol.
        ///
        /// Décidé ici et non au pas de simulation : en partie, seul l'hôte exécute
        /// <see cref="FixedUpdateNetwork"/>, y compris pour les avatars des autres joueurs — un
        /// client n'y passerait donc jamais, et n'entendrait jamais ses propres pas. Le geste est
        /// local par nature, comme la caméra qu'il accompagne dans cette même méthode : chacun
        /// entend les siens, sur sa propre machine, qu'il tienne l'hôte ou non.
        ///
        /// Les pas des coéquipiers restent silencieux par ce chemin : aucun canal ne les réplique,
        /// et lire l'intention brute et la position d'un avatar distant pour leur faire un tour
        /// séparé demanderait la même chose qu'un geste d'arme lointain — hors du périmètre de ce
        /// chantier, voir <see cref="Donjon.Gameplay.Player.PlayerWeapon.TryAttack"/>.
        /// </summary>
        private void UpdateFootsteps()
        {
            Vector2 moveInput = _moveAction.action.ReadValue<Vector2>();

            Transform checkPoint = _groundCheck != null ? _groundCheck : transform;
            bool grounded = Physics.CheckSphere(checkPoint.position, _groundCheckRadius, _groundLayer);

            if (!grounded || IsDowned || moveInput.sqrMagnitude <= 0.0001f)
            {
                // Un pas repart franc à la reprise plutôt que de continuer un compte entamé avant
                // l'arrêt : sans quoi le premier pas d'une nouvelle marche arriverait en avance,
                // au prorata du temps passé immobile.
                _nextFootstepTime = 0f;
                return;
            }

            _nextFootstepTime -= Time.deltaTime;

            if (_nextFootstepTime > 0f)
            {
                return;
            }

            _nextFootstepTime = FootstepInterval;
            SoundDirector.Instance?.Play(SoundRoles.PasJoueur, transform.position);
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
            Vector3 horizontalVelocity = direction * _moveSpeed + CarriedMomentum + _knockback;

            _rigidbody.linearVelocity = new Vector3(horizontalVelocity.x, _rigidbody.linearVelocity.y, horizontalVelocity.z);
        }

        private void OnJumpPerformed(InputAction.CallbackContext context)
        {
            // En réseau, le saut voyage dans les intentions : le prendre aussi ici le ferait partir
            // deux fois sur la machine qui pilote cet avatar. Et qui tient un poste ne saute pas :
            // on ne quitte pas la barre en sautant, on la lâche.
            if (IsNetworked || !_isGrounded || IsDowned || _isControlLocked)
            {
                return;
            }

            _rigidbody.AddForce(Vector3.up * _jumpForce, ForceMode.Impulse);
        }
    }
}
