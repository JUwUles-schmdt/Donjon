using Donjon.Core.Combat;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Alien
{
    /// <summary>
    /// La conduite du combat contre l'alien : trois capacités, une mue, et rien d'autre.
    ///
    /// Aucun dégât ne vient du simple contact. Se tenir à côté de lui ne coûte rien : tout ce
    /// qu'il inflige part d'une capacité annoncée, et une capacité annoncée s'évite. C'est ce qui
    /// fait la différence entre un boss qu'on affronte et un obstacle qu'on contourne — sans cela,
    /// la meilleure façon de jouer serait de rester loin et d'attendre.
    ///
    /// Ses trois coups : une frappe au corps à corps, un bond sur un joueur choisi, et un recul
    /// suivi d'une ruée en ligne droite. Chacun est annoncé, et chacun laisse une ouverture après
    /// coup — c'est là qu'on frappe.
    /// </summary>
    [RequireComponent(typeof(AdaptiveAlien))]
    public class AlienBossPattern : MonoBehaviour
    {
        /// <summary>Ce que l'alien est en train de faire. L'ATH s'en sert pour l'annoncer.</summary>
        public enum Action
        {
            Traque,
            AnnonceFrappe,
            Frappe,
            AnnonceBond,
            Bond,
            AnnonceRuee,
            Recul,
            Suspens,
            Ruee,
            Repos,
            Mue
        }

        [Header("Déplacement")]
        [SerializeField] private float _moveSpeed = 3.5f;

        [Header("Frappe au corps à corps")]
        [SerializeField] private float _meleeTelegraphSeconds = 0.7f;
        [SerializeField] private float _meleeDamage = 18f;
        [SerializeField] private float _meleeRange = 4f;
        [SerializeField] private float _secondsBetweenMelee = 3f;

        [Header("Bond")]
        [SerializeField] private float _leapTelegraphSeconds = 1.1f;
        [SerializeField] private float _leapSeconds = 0.9f;
        [SerializeField] private float _leapHeight = 5f;
        [SerializeField] private float _leapDamage = 26f;
        [SerializeField] private float _leapImpactRadius = 4.5f;
        [SerializeField] private float _secondsBetweenLeaps = 9f;

        [Header("Recul puis ruée")]
        [SerializeField] private float _rushTelegraphSeconds = 0.6f;
        [SerializeField] private float _backdashSpeed = 14f;
        [SerializeField] private float _backdashSeconds = 0.45f;

        [Tooltip("Temps suspendu entre le recul et la ruée : c'est la fenêtre pour s'écarter.")]
        [SerializeField] private float _suspenseSeconds = 0.7f;

        [SerializeField] private float _rushSpeed = 26f;
        [SerializeField] private float _rushSeconds = 1.1f;
        [SerializeField] private float _rushDamage = 34f;
        [SerializeField] private float _rushContactRadius = 2.5f;
        [SerializeField] private float _secondsBetweenRushes = 11f;

        [Header("Ouverture")]
        [Tooltip("Temps d'immobilité après une capacité : l'occasion de le frapper.")]
        [SerializeField] private float _recoverySeconds = 1.2f;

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
        private float _actionDuration;

        private float _nextMeleeTime;
        private float _nextLeapTime;
        private float _nextRushTime;

        private Vector3 _rushDirection;
        private bool _abilityHasHit;

        private Vector3 _leapFrom;
        private Vector3 _leapTo;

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

            // Les capacités sont armées avec un délai : sans lui, la première ruée partirait
            // avant que l'équipe ait eu le temps d'entrer dans la salle.
            _nextLeapTime = Time.time + _secondsBetweenLeaps;
            _nextRushTime = Time.time + _secondsBetweenRushes;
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

                case Action.AnnonceFrappe:
                    if (Annonce())
                    {
                        Frapper();
                    }

                    break;

                case Action.AnnonceBond:
                    if (Annonce())
                    {
                        StartLeap();
                    }

                    break;

                case Action.Bond:
                    Bondir();
                    break;

                case Action.AnnonceRuee:
                    if (Annonce())
                    {
                        Begin(Action.Recul, _backdashSeconds);
                    }

                    break;

                case Action.Recul:
                    Reculer();
                    break;

                case Action.Suspens:
                    Viser();
                    break;

                case Action.Ruee:
                    Ruer();
                    break;

                case Action.Repos:
                    Recuperer();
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
            _alien.ResetAdaptation();
            _alien.SetVulnerable(true);
            Begin(Action.Mue, _moultSeconds);
        }

        private static AlienPhase PhaseFor(float healthRatio)
        {
            if (healthRatio > 0.66f)
            {
                return AlienPhase.Traque;
            }

            return healthRatio > 0.33f ? AlienPhase.Charge : AlienPhase.Frenesie;
        }

        /// <summary>
        /// Choisit la prochaine capacité, ou se rapproche à défaut. Les capacités sont essayées de
        /// la plus lointaine à la plus proche : la frappe passant en dernier, l'alien ne reste pas
        /// collé à sa cible à marteler pendant que ses deux autres coups sont prêts.
        /// </summary>
        private void Traquer()
        {
            Paint(_restingColor);
            PlayerHealth cible = FindNearestPlayer();

            if (cible == null)
            {
                return;
            }

            float distance = FlatDistanceTo(cible.transform.position);

            if (_phase >= AlienPhase.Charge && Time.time >= _nextRushTime)
            {
                _rushDirection = FlatDirectionTo(cible.transform.position);
                Begin(Action.AnnonceRuee, _rushTelegraphSeconds);
                return;
            }

            if (_phase >= AlienPhase.Frenesie && Time.time >= _nextLeapTime)
            {
                _leapFrom = transform.position;
                _leapTo = cible.transform.position;
                Begin(Action.AnnonceBond, _leapTelegraphSeconds);
                return;
            }

            if (distance <= _meleeRange && Time.time >= _nextMeleeTime)
            {
                Begin(Action.AnnonceFrappe, _meleeTelegraphSeconds);
                return;
            }

            Avancer(cible.transform.position, _moveSpeed);
        }

        /// <summary>
        /// Tient l'annonce en cours et dit si elle est terminée. L'alien s'y fige : c'est ce temps
        /// mort qui donne à l'équipe de quoi s'écarter, et qui rend le coup évitable plutôt que subi.
        /// </summary>
        private bool Annonce()
        {
            Paint(_telegraphColor);
            return Time.time >= _actionEndsAt;
        }

        private void Frapper()
        {
            _nextMeleeTime = Time.time + _secondsBetweenMelee;

            // Ceux qui se sont écartés pendant l'annonce ne sont plus là : la portée est
            // réévaluée au moment du coup, jamais à celui où il a été décidé.
            PlayerHealth touche = FindPlayerWithin(_meleeRange);
            touche?.TakeDamage(new DamageInfo(_meleeDamage, gameObject, false));

            Begin(Action.Repos, _recoverySeconds);
        }

        private void StartLeap()
        {
            _abilityHasHit = false;
            _leapFrom = transform.position;
            Begin(Action.Bond, _leapSeconds);
        }

        /// <summary>
        /// Le bond suit une parabole jusqu'au point visé, fixé à l'annonce et non poursuivi :
        /// un bond qui suivrait sa cible serait inévitable, donc sans intérêt.
        /// </summary>
        private void Bondir()
        {
            float progress = _actionDuration <= 0f ? 1f : 1f - Mathf.Clamp01((_actionEndsAt - Time.time) / _actionDuration);

            Vector3 flat = Vector3.Lerp(_leapFrom, _leapTo, progress);
            float arc = _leapHeight * 4f * progress * (1f - progress);
            transform.position = new Vector3(flat.x, flat.y + arc, flat.z);

            if (progress < 1f)
            {
                return;
            }

            Ecraser();
            _nextLeapTime = Time.time + _secondsBetweenLeaps;
            Begin(Action.Repos, _recoverySeconds);
        }

        /// <summary>L'impact du bond : il frappe tout ce qui est resté sous lui.</summary>
        private void Ecraser()
        {
            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player == null || player.IsDowned)
                {
                    continue;
                }

                if (FlatDistanceTo(player.transform.position) <= _leapImpactRadius)
                {
                    player.TakeDamage(new DamageInfo(_leapDamage, gameObject, false));
                }
            }
        }

        private void Reculer()
        {
            Paint(_telegraphColor);

            // Il recule sans se retourner, face à sa cible : c'est ce qui annonce la ruée, et non
            // une fuite. Le sens de la ruée est déjà fixé.
            transform.position -= _rushDirection * (_backdashSpeed * Time.deltaTime);

            if (Time.time >= _actionEndsAt)
            {
                Begin(Action.Suspens, _suspenseSeconds);
            }
        }

        private void Viser()
        {
            Paint(_telegraphColor);

            if (Time.time < _actionEndsAt)
            {
                return;
            }

            _abilityHasHit = false;
            Begin(Action.Ruee, _rushSeconds);
        }

        private void Ruer()
        {
            transform.position += _rushDirection * (_rushSpeed * Time.deltaTime);

            // Une ruée ne touche qu'une fois : sans ce garde, elle infligerait ses dégâts à
            // chaque image passée au contact.
            if (!_abilityHasHit)
            {
                PlayerHealth heurte = FindPlayerWithin(_rushContactRadius);

                if (heurte != null)
                {
                    _abilityHasHit = true;
                    heurte.TakeDamage(new DamageInfo(_rushDamage, gameObject, false));
                }
            }

            if (Time.time < _actionEndsAt)
            {
                return;
            }

            _nextRushTime = Time.time + _secondsBetweenRushes;
            Begin(Action.Repos, _recoverySeconds);
        }

        /// <summary>
        /// L'immobilité qui suit chaque capacité. Elle n'est pas un temps perdu : c'est l'ouverture
        /// que l'équipe attendait, et ce qui fait qu'esquiver un coup rapporte quelque chose.
        /// </summary>
        private void Recuperer()
        {
            Paint(_restingColor);

            if (Time.time >= _actionEndsAt)
            {
                Begin(Action.Traque, 0f);
            }
        }

        private void Muer()
        {
            Paint(_moultColor);

            if (Time.time < _actionEndsAt)
            {
                return;
            }

            _alien.SetVulnerable(false);

            // La mue laisse un répit avant la prochaine capacité : enchaîner une ruée sur la fin
            // d'une ouverture retirerait à l'équipe le bénéfice de l'avoir provoquée.
            _nextLeapTime = Time.time + _secondsBetweenLeaps * 0.5f;
            _nextRushTime = Time.time + _secondsBetweenRushes * 0.5f;

            Begin(Action.Traque, 0f);
        }

        private void Begin(Action action, float duration)
        {
            _action = action;
            _actionDuration = duration;
            _actionEndsAt = Time.time + duration;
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
