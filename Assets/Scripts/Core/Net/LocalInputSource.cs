using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.Core.Net
{
    /// <summary>
    /// Ce que cette machine veut faire, relevé sur ses périphériques et mis en forme pour le réseau.
    ///
    /// Posé sur l'amorce et non sur l'avatar, parce qu'il relève les intentions du joueur assis
    /// devant l'écran, pas celles d'un personnage : au moment où le simulateur les réclame, l'avatar
    /// peut ne pas exister encore — c'est même le cas au premier pas de chaque niveau.
    ///
    /// La vue est relevée en cumul plutôt qu'instantanément. Le réseau réclame les intentions à sa
    /// propre cadence, qui n'est pas celle de l'affichage : lire le mouvement de souris de la
    /// dernière image seulement perdrait tout ce qui s'est passé entre deux pas, et la vue
    /// tournerait moins vite en ligne qu'en solo sans qu'on comprenne pourquoi.
    /// </summary>
    public class LocalInputSource : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference _moveAction;
        [SerializeField] private InputActionReference _lookAction;
        [SerializeField] private InputActionReference _jumpAction;
        [SerializeField] private InputActionReference _attackAction;
        [SerializeField] private InputActionReference _spellAction;
        [SerializeField] private InputActionReference _interactAction;

        [Header("Vue")]
        [SerializeField] private float _mouseSensitivity = 0.1f;
        [SerializeField] private float _minPitch = -80f;
        [SerializeField] private float _maxPitch = 80f;

        /// <summary>
        /// Le seul endroit du jeu où la vue du joueur local est intégrée.
        ///
        /// Elle l'était à deux endroits, et c'est ce qui faisait partir la marche de travers. La
        /// caméra intégrait la souris à l'image, chez le joueur ; le corps l'intégrait au pas de
        /// simulation, chez l'hôte, à partir du cumul envoyé. Les deux sommes auraient dû se valoir,
        /// mais toute image où la vue n'était pas intégrée — un panneau ouvert, un joueur à terre —
        /// écartait les deux angles définitivement. Or la marche suit le <b>corps</b> : dès que
        /// l'écart s'installait, avancer ne menait plus là où l'on regardait, et rien ne le
        /// refermait jamais.
        ///
        /// Un seul intégrateur, et l'angle voyage en absolu plutôt qu'en cumul : le corps ne
        /// rattrape plus la vue, il la reçoit. Un paquet perdu ne décale donc plus rien non plus —
        /// le suivant porte l'angle entier, pas ce qui s'est passé depuis le dernier.
        /// </summary>
        public static LocalInputSource Instance
        {
            get
            {
                // Retrouvée au besoin plutôt que seulement posée à l'éveil.
                //
                // Une amorce en double — celle qu'une scène apporte alors que la précédente a
                // survécu — s'éveille, s'inscrit ici, puis se fait détruire par la garde du
                // singleton. Son OnDestroy voyait alors sa propre inscription et l'effaçait, alors
                // que l'amorce d'origine, elle, était toujours là. La caméra lisait donc un néant
                // pendant que le corps, qui tient une référence sérialisée, continuait de tourner :
                // on ne pouvait plus regarder nulle part, mais le personnage suivait la souris.
                if (s_instance == null)
                {
                    s_instance = FindFirstObjectByType<LocalInputSource>();
                }

                return s_instance;
            }
        }

        private static LocalInputSource s_instance;

        private float _viewYaw;
        private float _viewPitch;

        /// <summary>Le cap de la vue, en degrés, tel que la caméra et le corps doivent le porter.</summary>
        public float ViewYaw => _viewYaw;

        /// <summary>L'inclinaison de la vue, déjà bornée.</summary>
        public float ViewPitch => _viewPitch;

        /// <summary>
        /// Aligne la vue sur un cap donné. Appelé à la naissance d'un avatar : il apparaît avec le
        /// cap de son point d'apparition, et la vue doit partir de là plutôt que de zéro.
        /// </summary>
        public void AlignTo(float yaw)
        {
            _viewYaw = Mathf.Repeat(yaw, 360f);
            _viewPitch = 0f;
        }

        private void Awake()
        {
            s_instance = this;
        }

        private void OnDestroy()
        {
            // Effacée seulement si c'est bien celle-ci qui est inscrite. Le getter en retrouvera une
            // autre s'il en reste une, plutôt que de laisser tout le monde sans vue.
            if (s_instance == this)
            {
                s_instance = null;
            }
        }

        private void OnEnable()
        {
            Enable(_moveAction);
            Enable(_lookAction);
            Enable(_jumpAction);
            Enable(_attackAction);
            Enable(_spellAction);
            Enable(_interactAction);
        }

        private void Update()
        {
            if (_lookAction == null || !ViewIsHeld)
            {
                return;
            }

            Vector2 look = _lookAction.action.ReadValue<Vector2>();

            _viewYaw = Mathf.Repeat(_viewYaw + look.x * _mouseSensitivity, 360f);
            _viewPitch = Mathf.Clamp(_viewPitch - look.y * _mouseSensitivity, _minPitch, _maxPitch);
        }

        /// <summary>
        /// Vrai quand la souris commande la vue. Un panneau ouvert la lui retire — sans quoi cliquer
        /// dans le shop ferait pivoter le joueur — et c'est ici que la question se pose désormais,
        /// puisque c'est ici que la vue est tenue.
        /// </summary>
        private static bool ViewIsHeld => !UI.InteractablePanel.IsAnyOpen;

        /// <summary>
        /// Relève les intentions du moment.
        ///
        /// La vue part en <b>absolu</b> — le cap et l'inclinaison, pas ce qui s'est passé depuis la
        /// dernière fois. C'est ce qui garantit que le corps regarde exactement où regarde la
        /// caméra : il ne recompose plus l'angle à partir de morceaux, il le reçoit fait. Un cumul
        /// demandait que rien ne se perde et que les deux côtés intègrent le même nombre de fois,
        /// deux conditions qu'un réseau ne tient pas.
        /// </summary>
        public PlayerNetworkInput Read()
        {
            PlayerNetworkInput input = default;

            input.Move = _moveAction == null ? Vector2.zero : _moveAction.action.ReadValue<Vector2>();
            input.Look = new Vector2(_viewYaw, _viewPitch);

            input.SetPressed(PlayerNetworkInput.JumpBit, IsPressed(_jumpAction));
            input.SetPressed(PlayerNetworkInput.AttackBit, IsPressed(_attackAction));
            input.SetPressed(PlayerNetworkInput.SpellBit, IsPressed(_spellAction));
            input.SetPressed(PlayerNetworkInput.InteractBit, IsPressed(_interactAction));

            return input;
        }

        private static bool IsPressed(InputActionReference reference)
        {
            return reference != null && reference.action.IsPressed();
        }

        private static void Enable(InputActionReference reference)
        {
            reference?.action.Enable();
        }
    }
}
