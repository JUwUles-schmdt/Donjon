using System;
using Donjon.Core.Combat;
using Donjon.Gameplay.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// Ce que le joueur a trouvé dans les coffres : les passifs qu'il porte, et l'actif qu'il tient.
    ///
    /// Un seul actif à la fois, et ramasser le suivant jette le précédent. C'est ce qui empêche le
    /// dédale de se jouer en accumulant : sans ce plafond, on ouvrirait tous les coffres avant de
    /// dépenser quoi que ce soit, et l'on arriverait au bout avec un inventaire dont on n'aurait
    /// jamais eu à décider. À une place, chaque coffre ouvert pose une question — garder ce qu'on
    /// a, ou prendre ce qu'on voit.
    ///
    /// Rien n'est rendu à la fin : les effets vivent sur l'avatar, qui traverse les niveaux, et
    /// c'est le retour au hub qui le remet d'aplomb.
    /// </summary>
    [RequireComponent(typeof(PlayerHealth))]
    public class PlayerPowerUps : MonoBehaviour
    {
        [Header("Input Actions")]
        [Tooltip("La touche qui dépense l'actif tenu en main.")]
        [SerializeField] private InputActionReference _powerAction;

        [Header("Passifs")]
        [SerializeField] private float _vigourBonus = 40f;
        [SerializeField] private float _celerityBonus = 1.2f;
        [SerializeField] private float _cleaverBonus = 6f;

        [Header("Actifs")]
        [Tooltip("Part des points de vie maximum que la panacée rend.")]
        [SerializeField, Range(0.1f, 1f)] private float _panaceaRatio = 0.5f;

        [SerializeField] private float _blastRadius = 7f;
        [SerializeField] private float _blastDamage = 40f;
        [SerializeField] private float _blastKnockback = 16f;
        [SerializeField] private float _surgeSpeed = 26f;

        [Tooltip("L'onde du souffle. Facultative : sans elle, le coup porte sans se voir.")]
        [SerializeField] private RingVfx _blastVfx;

        private readonly Collider[] _hits = new Collider[24];

        private PlayerHealth _health;
        private PlayerMovement _movement;
        private PlayerWeapon _weapon;
        private bool _hasActive;
        private PowerUpKind _active;

        /// <summary>Émis quand l'actif tenu change, ou qu'il est dépensé.</summary>
        public event Action<PlayerPowerUps> ActiveChanged;

        /// <summary>Vrai quand le joueur tient un actif prêt à être dépensé.</summary>
        public bool HasActive => _hasActive;

        /// <summary>L'actif tenu. N'a de sens que si <see cref="HasActive"/> est vrai.</summary>
        public PowerUpKind Active => _active;

        /// <summary>
        /// Ramasse une trouvaille. Un passif s'applique tout de suite et pour de bon ; un actif
        /// prend la place de celui qu'on tenait.
        /// </summary>
        public void Collect(PowerUpKind kind)
        {
            switch (kind)
            {
                case PowerUpKind.Vigueur:
                    _health.AddMaxHealthBonus(_vigourBonus);
                    break;

                case PowerUpKind.Celerite:
                    _movement?.AddSpeedBonus(_celerityBonus);
                    break;

                case PowerUpKind.Tranchoir:
                    _weapon?.AddDamageBonus(_cleaverBonus);
                    break;

                default:
                    _hasActive = true;
                    _active = kind;
                    ActiveChanged?.Invoke(this);
                    break;
            }
        }

        /// <summary>Le nom d'une trouvaille, tel qu'on l'annonce au joueur qui vient de l'ouvrir.</summary>
        public static string NameOf(PowerUpKind kind)
        {
            switch (kind)
            {
                case PowerUpKind.Vigueur:
                    return "Vigueur";
                case PowerUpKind.Celerite:
                    return "Célérité";
                case PowerUpKind.Tranchoir:
                    return "Tranchoir";
                case PowerUpKind.Panacee:
                    return "Panacée";
                case PowerUpKind.Souffle:
                    return "Souffle";
                default:
                    return "Élan";
            }
        }

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _movement = GetComponent<PlayerMovement>();
            _weapon = GetComponent<PlayerWeapon>();
        }

        private void OnEnable()
        {
            if (_powerAction != null)
            {
                _powerAction.action.Enable();
                _powerAction.action.performed += OnPowerPerformed;
            }
        }

        private void OnDisable()
        {
            if (_powerAction != null)
            {
                _powerAction.action.performed -= OnPowerPerformed;
            }
        }

        private void OnPowerPerformed(InputAction.CallbackContext context)
        {
            // Rien ne se dépense à terre : un joueur au sol attend qu'on le relève, et laisser sa
            // panacée le remettre debout retirerait à la relève sa raison d'être.
            if (!_hasActive || _health == null || _health.IsDowned || UI.InteractablePanel.IsAnyOpen)
            {
                return;
            }

            _hasActive = false;

            switch (_active)
            {
                case PowerUpKind.Panacee:
                    _health.Heal(_health.Health.Max * _panaceaRatio);
                    break;

                case PowerUpKind.Souffle:
                    Blast();
                    break;

                default:
                    _movement?.ApplyKnockback(_movement.IntendedDirection * _surgeSpeed);
                    break;
            }

            ActiveChanged?.Invoke(this);
        }

        /// <summary>
        /// Le souffle : tout ce qui est autour est frappé et écarté d'un coup. C'est la réponse à
        /// l'encerclement, la seule situation d'un couloir dont on ne se sort pas à l'arme seule.
        /// </summary>
        private void Blast()
        {
            _blastVfx?.Play();

            int count = Physics.OverlapSphereNonAlloc(transform.position, _blastRadius, _hits, ~0, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider hit = _hits[i];

                if (hit == null || hit.transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable target = hit.GetComponentInParent<IDamageable>();

                if (target == null || target is PlayerHealth || !target.IsAlive)
                {
                    continue;
                }

                target.TakeDamage(new DamageInfo(_blastDamage, gameObject, true, DamageType.Contondant));

                Vector3 push = hit.transform.position - transform.position;
                push.y = 0f;

                KnockbackReceiver.Push(
                    hit.transform,
                    (push.sqrMagnitude <= 0.0001f ? transform.forward : push.normalized) * _blastKnockback);
            }
        }
    }
}
