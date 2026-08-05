using Donjon.Core.Combat;
using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Un bras du kraken, dressé le long de la coque. Il s'annonce en se cabrant, puis s'abat sur
    /// le pont.
    ///
    /// Il reste sorti de l'eau entre deux coups, et c'est ce qui fait de lui une cible : un
    /// tentacule qui plongerait après chaque frappe n'offrirait à l'équipe que la seconde où il
    /// s'abat, c'est-à-dire celle où il ne faut surtout pas être à côté.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class KrakenTentacle : MonoBehaviour
    {
        /// <summary>Ce que le tentacule est en train de faire.</summary>
        public enum Action
        {
            Dresse,
            Annonce,
            Frappe
        }

        [Header("Coup")]
        [SerializeField] private float _telegraphSeconds = 0.9f;
        [SerializeField] private float _slamSeconds = 0.35f;
        [SerializeField] private float _damage = 22f;
        [SerializeField] private float _hullDamage = 12f;

        [Tooltip("Rayon dans lequel le coup emporte ce qui se trouve sous lui.")]
        [SerializeField] private float _impactRadius = 3.5f;

        [SerializeField] private float _knockback = 10f;

        [Header("Geste")]
        [Tooltip("Hauteur dont le bras se cabre pendant qu'il s'annonce.")]
        [SerializeField] private float _rearHeight = 2.5f;

        [Tooltip("Profondeur à laquelle il s'abat, sous sa hauteur de repos.")]
        [SerializeField] private float _slamDepth = 1.8f;

        private EnemyHealth _health;
        private EnemyTelegraph _telegraph;
        private Action _action = Action.Dresse;
        private float _actionStart;
        private float _actionEndsAt;
        private Vector3 _restPosition;
        private bool _hasStruck;

        public bool IsAlive => _health != null && _health.IsAlive;

        /// <summary>Vrai tant que le bras est occupé : le kraken n'en lance qu'un à la fois.</summary>
        public bool IsBusy => _action != Action.Dresse;

        /// <summary>Ce qu'il fait, dit dans les termes communs à tous les ennemis.</summary>
        public EnemyStance Stance
        {
            get
            {
                switch (_action)
                {
                    case Action.Annonce:
                        return EnemyStance.Annonce;

                    case Action.Frappe:
                        return EnemyStance.Coup;

                    default:
                        return EnemyStance.Traque;
                }
            }
        }

        /// <summary>Lance le coup, si le bras est vivant et libre. Rend vrai s'il part.</summary>
        public bool TryStrike()
        {
            if (!IsAlive || IsBusy)
            {
                return false;
            }

            _hasStruck = false;
            Begin(Action.Annonce, _telegraphSeconds);
            return true;
        }

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            _telegraph = GetComponent<EnemyTelegraph>();
            _restPosition = transform.localPosition;
        }

        private void Update()
        {
            if (!IsAlive)
            {
                return;
            }

            float progress = Progress();

            switch (_action)
            {
                case Action.Annonce:
                    // Il se cabre lentement : c'est cette montée qui dit où le coup va tomber, et
                    // elle dure assez pour qu'on ait le temps de quitter l'endroit.
                    transform.localPosition = _restPosition + Vector3.up * (_rearHeight * Mathf.SmoothStep(0f, 1f, progress));

                    if (progress >= 1f)
                    {
                        Begin(Action.Frappe, _slamSeconds);
                    }

                    break;

                case Action.Frappe:
                    transform.localPosition = _restPosition + Vector3.up * Mathf.Lerp(_rearHeight, -_slamDepth, progress * progress);

                    // Le coup porte au plus bas de sa course, pas au début : sinon le pont
                    // encaisserait pendant que le bras est encore en l'air.
                    if (!_hasStruck && progress >= 1f)
                    {
                        _hasStruck = true;
                        Ecraser();
                    }

                    if (progress >= 1f)
                    {
                        Begin(Action.Dresse, 0f);
                    }

                    break;

                default:
                    transform.localPosition = Vector3.Lerp(transform.localPosition, _restPosition, 6f * Time.deltaTime);
                    break;
            }

            _telegraph?.SetStance(Stance);
        }

        private void Ecraser()
        {
            Level()?.DamageHull(_hullDamage);

            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player == null || player.IsDowned)
                {
                    continue;
                }

                Vector3 delta = player.transform.position - transform.position;
                delta.y = 0f;

                if (delta.magnitude > _impactRadius)
                {
                    continue;
                }

                player.TakeDamage(new DamageInfo(_damage, gameObject, false));

                // Balayés hors du point d'impact : le coup casse la position de l'équipe autant
                // qu'il retire des points de vie.
                Vector3 push = delta.sqrMagnitude <= 0.0001f ? transform.forward : delta.normalized;
                player.GetComponent<PlayerMovement>()?.ApplyKnockback(push * _knockback);
            }
        }

        /// <summary>Le niveau, retrouvé par le kraken auquel le bras est rattaché.</summary>
        private PirateLevelController Level()
        {
            return GetComponentInParent<KrakenBoss>()?.LevelController;
        }

        private float Progress()
        {
            float duration = _actionEndsAt - _actionStart;
            return duration <= 0f ? 1f : Mathf.Clamp01((Time.time - _actionStart) / duration);
        }

        private void Begin(Action action, float duration)
        {
            _action = action;
            _actionStart = Time.time;
            _actionEndsAt = Time.time + duration;
        }
    }
}
