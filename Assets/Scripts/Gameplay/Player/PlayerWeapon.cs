using System.Collections.Generic;
using Donjon.Core.Combat;
using Donjon.Core.Economy;
using Donjon.Core.Session;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// La frappe du joueur. Dégâts, cadence et portée viennent du type d'arme qu'il a équipé,
    /// majorés du palier atteint sur la piste de ce type : améliorer l'épée ne change rien
    /// pour qui porte la massue.
    /// </summary>
    [RequireComponent(typeof(PlayerHealth))]
    public class PlayerWeapon : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference _attackAction;

        [Header("Armes disponibles")]
        [Tooltip("Une définition par type d'arme jouable.")]
        [SerializeField] private List<WeaponDefinition> _weaponDefinitions = new List<WeaponDefinition>();

        [Header("Portée")]
        [Tooltip("Origine de la frappe, typiquement à hauteur de torse devant le joueur.")]
        [SerializeField] private Transform _attackOrigin;
        [SerializeField] private LayerMask _targetLayers = ~0;

        private PlayerHealth _health;
        private ProgressionState _progression;
        private SessionPlayer _sessionPlayer;
        private float _nextAttackTime;
        private float _attackInterval;

        private readonly Collider[] _hits = new Collider[16];

        /// <summary>Le type d'arme actuellement porté, celui du joueur de session rattaché.</summary>
        public WeaponType EquippedWeapon
        {
            get
            {
                AutoBind();
                return _sessionPlayer?.EquippedWeapon ?? WeaponType.Epee;
            }
        }

        public WeaponDefinition EquippedDefinition => FindDefinition(EquippedWeapon);

        /// <summary>
        /// L'avancement du rechargement, de 0 au moment du coup à 1 quand l'arme est de nouveau
        /// prête. Exposé en proportion et non en secondes restantes : le viseur en fait un arc,
        /// et il n'a pas à savoir combien de temps dure la cadence de l'arme portée.
        /// </summary>
        public float CooldownProgress
        {
            get
            {
                if (_attackInterval <= 0f)
                {
                    return 1f;
                }

                float remaining = _nextAttackTime - Time.time;
                return Mathf.Clamp01(1f - remaining / _attackInterval);
            }
        }

        /// <summary>Vrai quand un coup peut partir maintenant.</summary>
        public bool IsAttackReady => Time.time >= _nextAttackTime;

        /// <summary>Dégâts d'un coup au palier courant, base du type comprise.</summary>
        public float CurrentDamage
        {
            get
            {
                WeaponDefinition definition = EquippedDefinition;

                if (definition == null)
                {
                    return 0f;
                }

                AutoBind();
                return _progression == null ? definition.BaseDamage : _progression.GetWeaponDamage(definition);
            }
        }

        /// <summary>
        /// Rattache l'arme au joueur local et à la progression de l'équipe quand la boucle tourne,
        /// pour qu'aucune scène n'ait à recâbler ses avatars à la main.
        /// </summary>
        private void AutoBind()
        {
            if (_sessionPlayer == null && GameSession.Instance != null)
            {
                _sessionPlayer = GameSession.Instance.LocalPlayer;
            }

            if (_progression == null && Core.Flow.GameFlowController.Instance != null)
            {
                _progression = Core.Flow.GameFlowController.Instance.Progression;
            }
        }

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
        }

        private void OnEnable()
        {
            if (_attackAction != null)
            {
                _attackAction.action.Enable();
                _attackAction.action.performed += OnAttackPerformed;
            }
        }

        private void OnDisable()
        {
            if (_attackAction != null)
            {
                _attackAction.action.performed -= OnAttackPerformed;
                _attackAction.action.Disable();
            }
        }

        /// <summary>Rattache l'arme à la progression de l'équipe, d'où viennent les paliers.</summary>
        public void BindProgression(ProgressionState progression)
        {
            _progression = progression;
        }

        /// <summary>Rattache l'arme au joueur de session, d'où vient le type équipé.</summary>
        public void BindSessionPlayer(SessionPlayer sessionPlayer)
        {
            _sessionPlayer = sessionPlayer;
        }

        private void OnAttackPerformed(InputAction.CallbackContext context)
        {
            TryAttack();
        }

        /// <summary>
        /// Porte un coup si la cadence de l'arme le permet. Rend vrai quand le coup est parti,
        /// que quelque chose ait été touché ou non.
        /// </summary>
        public bool TryAttack()
        {
            if (_health != null && _health.IsDowned)
            {
                return false;
            }

            WeaponDefinition definition = EquippedDefinition;

            if (definition == null)
            {
                return false;
            }

            if (Time.time < _nextAttackTime)
            {
                return false;
            }

            _attackInterval = definition.SecondsBetweenAttacks;
            _nextAttackTime = Time.time + _attackInterval;
            ApplyDamageInRange(definition);
            return true;
        }

        private void ApplyDamageInRange(WeaponDefinition definition)
        {
            Transform origin = _attackOrigin != null ? _attackOrigin : transform;
            int count = Physics.OverlapSphereNonAlloc(origin.position, definition.Range, _hits, _targetLayers, QueryTriggerInteraction.Ignore);
            float damage = CurrentDamage;

            for (int i = 0; i < count; i++)
            {
                Collider hit = _hits[i];

                if (hit == null || hit.transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable target = hit.GetComponentInParent<IDamageable>();

                // Second garde-fou contre le joueur contre joueur : la cible refuse déjà les coups
                // de joueur, on évite en plus de les lui adresser.
                if (target == null || target is PlayerHealth || !target.IsAlive)
                {
                    continue;
                }

                target.TakeDamage(new DamageInfo(damage, gameObject, true, definition.DamageType));
            }
        }

        private WeaponDefinition FindDefinition(WeaponType weaponType)
        {
            foreach (WeaponDefinition definition in _weaponDefinitions)
            {
                if (definition != null && definition.WeaponType == weaponType)
                {
                    return definition;
                }
            }

            return null;
        }
    }
}
