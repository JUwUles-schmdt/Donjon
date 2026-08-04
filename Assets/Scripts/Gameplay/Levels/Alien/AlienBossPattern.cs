using Donjon.Core.Combat;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Alien
{
    /// <summary>
    /// La conduite du combat contre l'alien : il traque, il charge, il frappe le sol, et il mue.
    ///
    /// Trois principes tiennent tout le reste. Chaque coup spécial est annoncé avant d'être porté,
    /// pour qu'on puisse s'en écarter : un boss qui frappe sans prévenir ne se combat pas, il se
    /// subit. Chaque phase ajoute une menace sans retirer la précédente, pour que l'équipe n'ait
    /// jamais à désapprendre ce qu'elle vient de comprendre. Et le passage d'une phase à l'autre
    /// le force à muer, carapace ouverte et adaptation effacée : c'est là que l'équipe est
    /// récompensée d'avoir poussé, et c'est ce qui empêche le combat de s'enliser.
    /// </summary>
    [RequireComponent(typeof(AdaptiveAlien))]
    public class AlienBossPattern : MonoBehaviour
    {
        /// <summary>Ce que l'alien est en train de faire. L'ATH s'en sert pour l'annoncer.</summary>
        public enum Action
        {
            Traque,
            AnnonceCharge,
            Charge,
            AnnonceOnde,
            Onde,
            Mue
        }

        [Header("Déplacement")]
        [SerializeField] private float _moveSpeed = 3.5f;

        [Header("Corps à corps")]
        [SerializeField] private float _meleeDamage = 18f;
        [SerializeField] private float _meleeRange = 4f;
        [SerializeField] private float _secondsBetweenMelee = 2.5f;

        [Header("Charge")]
        [SerializeField] private float _chargeTelegraphSeconds = 1.2f;
        [SerializeField] private float _chargeSpeed = 16f;
        [SerializeField] private float _chargeSeconds = 1.4f;
        [SerializeField] private float _chargeDamage = 30f;
        [SerializeField] private float _chargeContactRadius = 2.5f;
        [SerializeField] private float _secondsBetweenCharges = 9f;

        [Header("Onde de choc")]
        [SerializeField] private float _slamTelegraphSeconds = 1.6f;
        [SerializeField] private float _slamRadius = 9f;
        [SerializeField] private float _slamDamage = 26f;
        [SerializeField] private float _secondsBetweenSlams = 8f;

        [Header("Mue")]
        [SerializeField] private float _moultSeconds = 3.5f;

        [Header("Couleurs d'annonce")]
        [SerializeField] private Color _telegraphColor = new Color(1f, 0.45f, 0.1f);
        [SerializeField] private Color _moultColor = new Color(0.95f, 0.95f, 0.6f);

        private static readonly int s_baseColor = Shader.PropertyToID("_BaseColor");

        private AdaptiveAlien _alien;
        private Renderer _renderer;
        private MaterialPropertyBlock _block;
        private Color _restingColor;

        private AlienPhase _phase = AlienPhase.Traque;
        private Action _action = Action.Traque;
        private float _actionEndsAt;
        private float _nextMeleeTime;
        private float _nextChargeTime;
        private float _nextSlamTime;
        private Vector3 _chargeDirection;
        private bool _chargeHasHit;

        public AlienPhase Phase => _phase;

        public Action CurrentAction => _action;

        private void Awake()
        {
            _alien = GetComponent<AdaptiveAlien>();
            _renderer = GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();

            if (_renderer != null && _renderer.sharedMaterial != null)
            {
                _restingColor = _renderer.sharedMaterial.GetColor(s_baseColor);
            }

            // Les deux coups spéciaux sont armés d'entrée mais la phase les tient à l'écart :
            // sans ce délai initial, la première charge partirait avant que l'équipe soit à portée.
            _nextChargeTime = Time.time + _secondsBetweenCharges;
            _nextSlamTime = Time.time + _secondsBetweenSlams;
        }

        private void Update()
        {
            if (_alien == null || !_alien.IsAlive)
            {
                return;
            }

            UpdatePhase();

            switch (_action)
            {
                case Action.Traque:
                    Traquer();
                    break;
                case Action.AnnonceCharge:
                    AttendreFinDeLAnnonce(Action.Charge);
                    break;
                case Action.Charge:
                    Charger();
                    break;
                case Action.AnnonceOnde:
                    AttendreFinDeLAnnonce(Action.Onde);
                    break;
                case Action.Onde:
                    FrapperLeSol();
                    break;
                case Action.Mue:
                    Muer();
                    break;
            }
        }

        /// <summary>
        /// Fait passer l'alien à la phase que sa vie commande. Le passage force une mue : c'est ce
        /// qui distingue un boss d'un sac de points de vie, et cela tombe au moment où l'équipe a
        /// le plus besoin d'une ouverture.
        /// </summary>
        private void UpdatePhase()
        {
            AlienPhase attendue = PhaseFor(_alien.Health.Ratio);

            if (attendue == _phase)
            {
                return;
            }

            _phase = attendue;
            EnterMoult();
        }

        private static AlienPhase PhaseFor(float healthRatio)
        {
            if (healthRatio > 0.66f)
            {
                return AlienPhase.Traque;
            }

            return healthRatio > 0.33f ? AlienPhase.Charge : AlienPhase.Frenesie;
        }

        private void Traquer()
        {
            PlayerHealth cible = FindNearestPlayer();

            if (cible == null)
            {
                Paint(_restingColor);
                return;
            }

            Paint(_restingColor);

            // Les coups spéciaux passent avant l'approche : les tenter d'abord évite que l'alien
            // reste collé à sa cible sans jamais rien déclencher.
            if (_phase >= AlienPhase.Frenesie && Time.time >= _nextSlamTime)
            {
                Begin(Action.AnnonceOnde, _slamTelegraphSeconds);
                return;
            }

            if (_phase >= AlienPhase.Charge && Time.time >= _nextChargeTime && !EstAPortee(cible, _meleeRange))
            {
                _chargeDirection = FlatDirectionTo(cible.transform.position);
                Begin(Action.AnnonceCharge, _chargeTelegraphSeconds);
                return;
            }

            if (EstAPortee(cible, _meleeRange))
            {
                Frapper(cible);
                return;
            }

            Avancer(cible.transform.position, _moveSpeed);
        }

        private void AttendreFinDeLAnnonce(Action suite)
        {
            Paint(_telegraphColor);

            // L'alien se fige pendant qu'il s'annonce : c'est ce temps mort qui donne à l'équipe
            // de quoi se disperser, et qui rend le coup évitable plutôt que subi.
            if (Time.time < _actionEndsAt)
            {
                return;
            }

            if (suite == Action.Charge)
            {
                _chargeHasHit = false;
                Begin(Action.Charge, _chargeSeconds);
                return;
            }

            Begin(Action.Onde, 0f);
        }

        private void Charger()
        {
            transform.position += _chargeDirection * (_chargeSpeed * Time.deltaTime);

            // Une charge ne touche qu'une fois : sans ce garde, elle infligerait ses dégâts à
            // chaque image passée au contact.
            if (!_chargeHasHit)
            {
                PlayerHealth heurte = FindPlayerWithin(_chargeContactRadius);

                if (heurte != null)
                {
                    _chargeHasHit = true;
                    heurte.TakeDamage(new DamageInfo(_chargeDamage, gameObject, false));
                }
            }

            if (Time.time < _actionEndsAt)
            {
                return;
            }

            _nextChargeTime = Time.time + _secondsBetweenCharges;
            Begin(Action.Traque, 0f);
        }

        private void FrapperLeSol()
        {
            // L'onde touche tout ce qui est resté dans le cercle, sans se soucier des murs :
            // c'est une secousse, pas un projectile.
            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player == null || player.IsDowned)
                {
                    continue;
                }

                if (FlatDistanceTo(player.transform.position) <= _slamRadius)
                {
                    player.TakeDamage(new DamageInfo(_slamDamage, gameObject, false));
                }
            }

            _nextSlamTime = Time.time + _secondsBetweenSlams;
            Begin(Action.Traque, 0f);
        }

        private void Muer()
        {
            Paint(_moultColor);

            if (Time.time < _actionEndsAt)
            {
                return;
            }

            _alien.SetVulnerable(false);

            // La mue laisse un répit avant le prochain coup spécial : enchaîner une charge sur la
            // fin d'une ouverture retirerait à l'équipe le bénéfice de l'avoir provoquée.
            _nextChargeTime = Time.time + _secondsBetweenCharges * 0.5f;
            _nextSlamTime = Time.time + _secondsBetweenSlams * 0.5f;

            Begin(Action.Traque, 0f);
        }

        private void EnterMoult()
        {
            _alien.ResetAdaptation();
            _alien.SetVulnerable(true);
            Begin(Action.Mue, _moultSeconds);
        }

        private void Begin(Action action, float duration)
        {
            _action = action;
            _actionEndsAt = Time.time + duration;
        }

        private void Frapper(PlayerHealth cible)
        {
            if (Time.time < _nextMeleeTime)
            {
                return;
            }

            _nextMeleeTime = Time.time + _secondsBetweenMelee;
            cible.TakeDamage(new DamageInfo(_meleeDamage, gameObject, false));
        }

        private void Avancer(Vector3 destination, float speed)
        {
            Vector3 direction = FlatDirectionTo(destination);
            transform.position += direction * (speed * Time.deltaTime);

            if (direction != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }
        }

        /// <summary>
        /// Teinte l'alien sans toucher à son matériau : celui-ci est partagé, et l'écrire ici
        /// repeindrait tout ce qui le porte — jusque dans les autres scènes, l'asset étant commun.
        /// </summary>
        private void Paint(Color color)
        {
            if (_renderer == null)
            {
                return;
            }

            _renderer.GetPropertyBlock(_block);
            _block.SetColor(s_baseColor, color);
            _renderer.SetPropertyBlock(_block);
        }

        private bool EstAPortee(PlayerHealth player, float range)
        {
            return FlatDistanceTo(player.transform.position) <= range;
        }

        private Vector3 FlatDirectionTo(Vector3 destination)
        {
            Vector3 delta = destination - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= 0.0001f ? Vector3.zero : delta.normalized;
        }

        private float FlatDistanceTo(Vector3 position)
        {
            Vector3 delta = position - transform.position;
            delta.y = 0f;
            return delta.magnitude;
        }

        private PlayerHealth FindNearestPlayer()
        {
            PlayerHealth nearest = null;
            float best = float.MaxValue;

            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player == null || player.IsDowned)
                {
                    continue;
                }

                float distance = FlatDistanceTo(player.transform.position);

                if (distance < best)
                {
                    best = distance;
                    nearest = player;
                }
            }

            return nearest;
        }

        private PlayerHealth FindPlayerWithin(float radius)
        {
            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player != null && !player.IsDowned && FlatDistanceTo(player.transform.position) <= radius)
                {
                    return player;
                }
            }

            return null;
        }
    }
}
