using System;
using Donjon.Core.Combat;
using Donjon.Core.Economy;
using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using Fusion;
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
    /// L'actif ne se consomme pas : il revient après quelques secondes, indéfiniment. Une trouvaille
    /// à usage unique se gardait pour un moment idéal qui n'arrivait jamais, et l'on finissait le
    /// niveau sans l'avoir dépensée. Rendue au bout de trois secondes, elle change de nature : ce
    /// n'est plus une réserve à protéger mais un outil qu'on emploie, et la question devient
    /// laquelle des six on veut avoir sous la main pour la suite.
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
        /// <summary>
        /// Trois secondes en faisaient une touche qu'on martelait plutôt qu'un recours. Un actif
        /// dont le délai est plus court que le combat où l'on s'en sert n'est pas une décision : on
        /// le dépense dès qu'il revient, et l'avoir gardé pour le bon moment ne rapporte rien.
        /// </summary>
        [Tooltip("Délai avant de pouvoir redépenser l'actif tenu.")]
        [SerializeField] private float _activeCooldownSeconds = 14f;

        /// <summary>
        /// La panacée rendait la moitié de la barre toutes les trois secondes, ce qui revenait à
        /// rendre un joueur intuable tant qu'il tenait la touche. Un quart, et à ce rythme-là, en
        /// fait ce qu'elle doit être : de quoi survivre à une erreur, pas de quoi en faire trois.
        /// </summary>
        [Tooltip("Part des points de vie maximum que la panacée rend.")]
        [SerializeField, Range(0.1f, 1f)] private float _panaceaRatio = 0.25f;

        [SerializeField] private float _blastRadius = 7f;
        [SerializeField] private float _blastDamage = 40f;
        [SerializeField] private float _blastKnockback = 16f;
        [SerializeField] private float _surgeSpeed = 26f;

        [Tooltip("L'onde du souffle. Facultative : sans elle, le coup porte sans se voir.")]
        [SerializeField] private RingVfx _blastVfx;

        private readonly Collider[] _hits = new Collider[24];

        /// <summary>
        /// Combien de fois chaque passif a été ramassé.
        ///
        /// Tenu alors que les effets, eux, sont appliqués une fois pour toutes sur les composants de
        /// l'avatar : un passif ne se lit nulle part une fois posé — la vitesse d'un joueur ne dit
        /// pas d'où elle vient — et sans ce compte il n'y aurait aucun moyen de montrer à l'équipe
        /// ce que ses coffres lui ont donné.
        /// </summary>
        private readonly int[] _passives = new int[3];

        private PlayerHealth _health;
        private PlayerMovement _movement;
        private PlayerWeapon _weapon;

        /// <summary>L'objet réseau de l'avatar, ou null pour un avatar posé par le montage.</summary>
        private NetworkObject _object;
        private bool _hasActive;
        private PowerUpKind _active;
        private float _activeReadyAt;

        /// <summary>Émis quand ce que porte le joueur change : une trouvaille ramassée, un actif dépensé.</summary>
        public event Action<PlayerPowerUps> Changed;

        /// <summary>Vrai quand le joueur tient un actif prêt à être dépensé.</summary>
        public bool HasActive => _hasActive;

        /// <summary>L'actif tenu. N'a de sens que si <see cref="HasActive"/> est vrai.</summary>
        public PowerUpKind Active => _active;

        /// <summary>Vrai quand l'actif tenu peut repartir maintenant.</summary>
        public bool IsActiveReady => _hasActive && Time.time >= _activeReadyAt;

        /// <summary>Secondes restantes avant de pouvoir le redépenser.</summary>
        public float ActiveCooldownRemaining => Mathf.Max(0f, _activeReadyAt - Time.time);

        /// <summary>L'avancement du délai, de 0 au moment où l'actif part à 1 quand il est rendu.</summary>
        public float ActiveCooldownProgress
        {
            get
            {
                if (_activeCooldownSeconds <= 0f)
                {
                    return 1f;
                }

                return Mathf.Clamp01(1f - ActiveCooldownRemaining / _activeCooldownSeconds);
            }
        }

        /// <summary>Vrai dès que le joueur a ramassé quoi que ce soit dans un coffre.</summary>
        public bool CarriesAnything
        {
            get
            {
                if (_hasActive)
                {
                    return true;
                }

                foreach (int count in _passives)
                {
                    if (count > 0)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>Vrai pour les trois trouvailles qui s'appliquent d'elles-mêmes et pour de bon.</summary>
        public static bool IsPassive(PowerUpKind kind)
        {
            return kind == PowerUpKind.Vigueur || kind == PowerUpKind.Celerite || kind == PowerUpKind.Tranchoir;
        }

        /// <summary>Combien de fois ce passif a été ramassé. Toujours zéro pour un actif, qui ne s'empile pas.</summary>
        public int CountOf(PowerUpKind kind)
        {
            return IsPassive(kind) ? _passives[(int)kind] : 0;
        }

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

                    // Une trouvaille sort du coffre prête à servir : hériter du délai de celle
                    // qu'elle remplace punirait d'avoir ouvert un coffre au mauvais moment.
                    _activeReadyAt = 0f;
                    break;
            }

            if (IsPassive(kind))
            {
                _passives[(int)kind]++;
            }

            Changed?.Invoke(this);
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

        /// <summary>
        /// Ce que fait une trouvaille, avec les chiffres qui seront réellement appliqués.
        ///
        /// La phrase est construite ici et non écrite dans l'interface : les valeurs sont réglables
        /// dans l'inspecteur, et une description figée ailleurs annoncerait tôt ou tard autre chose
        /// que ce que le coffre donne.
        /// </summary>
        public string Describe(PowerUpKind kind)
        {
            switch (kind)
            {
                case PowerUpKind.Vigueur:
                    return $"Passif — {_vigourBonus:0} points de vie maximum en plus, rendus sur-le-champ.";

                case PowerUpKind.Celerite:
                    return $"Passif — le pas s'allonge de {_celerityBonus:0.#} unité par seconde.";

                case PowerUpKind.Tranchoir:
                    return $"Passif — chaque coup porte {_cleaverBonus:0} dégâts de plus, quelle que soit l'arme.";

                case PowerUpKind.Panacee:
                    return $"Actif ({_activeCooldownSeconds:0} s) — rend {_panaceaRatio * 100f:0} % des points de vie maximum. Ne relève pas un joueur à terre.";

                case PowerUpKind.Souffle:
                    return $"Actif ({_activeCooldownSeconds:0} s) — {_blastDamage:0} dégâts à tout ce qui se trouve à moins de {_blastRadius:0} unités, et les repousse.";

                default:
                    return $"Actif ({_activeCooldownSeconds:0} s) — une ruée dans la direction où l'on marche, qui traverse un couloir entier.";
            }
        }

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _movement = GetComponent<PlayerMovement>();
            _weapon = GetComponent<PlayerWeapon>();
            _object = GetComponent<NetworkObject>();
        }

        private void OnEnable()
        {
            if (_powerAction != null)
            {
                _powerAction.action.Enable();
                _powerAction.action.performed += OnPowerPerformed;
            }

            AvatarGestureRelay.Received += OnGestureReceived;
        }

        private void OnDisable()
        {
            AvatarGestureRelay.Received -= OnGestureReceived;

            if (_powerAction != null)
            {
                _powerAction.action.performed -= OnPowerPerformed;
            }
        }

        private void OnPowerPerformed(InputAction.CallbackContext context)
        {
            // Rien ne se dépense à terre : un joueur au sol attend qu'on le relève, et laisser sa
            // panacée le remettre debout retirerait à la relève sa raison d'être.
            //
            // Et rien ne se dépense pour un coéquipier : sa copie vit sur cette machine et écoute la
            // même touche, si bien qu'une pression vidait l'actif des quatre joueurs d'un coup.
            if (!IsActiveReady
                || !NetworkAuthority.Owns(_object)
                || _health == null
                || _health.IsDowned
                || UI.InteractablePanel.IsAnyOpen)
            {
                return;
            }

            _activeReadyAt = Time.time + _activeCooldownSeconds;

            switch (_active)
            {
                case PowerUpKind.Panacee:
                    // Par la demande et non par le soin direct : la panacée part d'une touche, donc
                    // de la machine qui pilote cet avatar, et l'hôte — qui tient la barre — n'a
                    // aucun moyen de l'apprendre autrement. Le souffle de la même trouvaille, lui,
                    // se voit : il voyage par le canal des gestes.
                    _health.RequestHeal(_panaceaRatio);
                    break;

                case PowerUpKind.Souffle:
                    Blast();
                    break;

                default:
                    _movement?.ApplyKnockback(_movement.IntendedDirection * _surgeSpeed);
                    break;
            }

            Changed?.Invoke(this);
        }

        /// <summary>
        /// Le souffle d'un coéquipier vient d'être annoncé. Seule l'onde est rejouée ici : sur
        /// cette machine, ce souffle-là ne frappe rien — les ennemis qu'il a écartés sont ceux de
        /// la machine qui l'a lancé.
        /// </summary>
        private void OnGestureReceived(int playerId, AvatarGesture gesture)
        {
            if (gesture.Kind != AvatarGestureKind.Souffle || !NetworkAuthority.Mirrors(_object, playerId))
            {
                return;
            }

            _blastVfx?.Play();
        }

        /// <summary>
        /// Le souffle : tout ce qui est autour est frappé et écarté d'un coup. C'est la réponse à
        /// l'encerclement, la seule situation d'un couloir dont on ne se sort pas à l'arme seule.
        /// </summary>
        private void Blast()
        {
            _blastVfx?.Play();

            // L'onde s'annonce, les dégâts non : ceux-ci restent frappés là où ils l'étaient, sur
            // les ennemis que cette machine simule. Ce qui voyage est ce qui se voit.
            AvatarGestureRelay.Announce(
                _object,
                new AvatarGesture(AvatarGestureKind.Souffle, WeaponType.Epee, WeaponSpell.Aucun, 0f, 0f));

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
