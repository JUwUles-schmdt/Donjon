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

        private Vector2 _lookAccumulator;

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
            if (_lookAction != null)
            {
                _lookAccumulator += _lookAction.action.ReadValue<Vector2>();
            }
        }

        /// <summary>
        /// Relève les intentions du moment. Le cumul de vue est vidé au passage : ce qui a été
        /// transmis une fois ne doit pas l'être deux, sans quoi la vue partirait en vrille.
        /// </summary>
        public PlayerNetworkInput Read()
        {
            PlayerNetworkInput input = default;

            input.Move = _moveAction == null ? Vector2.zero : _moveAction.action.ReadValue<Vector2>();
            input.Look = _lookAccumulator;
            _lookAccumulator = Vector2.zero;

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
