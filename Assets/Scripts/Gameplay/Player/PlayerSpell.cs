using System;
using Donjon.Core.Economy;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// Le tour de l'arme, au clic droit. Un par type d'arme, et jamais le même : l'épée se couvre,
    /// la rapière s'élance, la massue assène et repousse.
    ///
    /// Le tour est ici et non dans <see cref="PlayerWeapon"/> parce que ce sont deux gestes
    /// différents : la frappe touche à la cadence et aux dégâts, le tour touche à la façon dont on
    /// tient sa place — se couvrir, s'écarter, écarter. Les mêler donnerait un fichier où l'on ne
    /// saurait plus quel délai gouverne quoi.
    ///
    /// Ce que chaque tour vaut vient de la définition de l'arme, jamais d'un réglage écrit ici :
    /// équilibrer une parade se fait dans le catalogue, à un seul endroit.
    /// </summary>
    [RequireComponent(typeof(PlayerWeapon))]
    [RequireComponent(typeof(PlayerHealth))]
    public class PlayerSpell : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference _spellAction;

        /// <summary>Durée d'un tour dont l'arme n'annonce rien, le temps que son geste se joue.</summary>
        private const float DefaultSpellSeconds = 0.3f;

        /// <summary>
        /// Le coup lourd porte un peu plus loin que la frappe ordinaire : c'est un coup ample, et
        /// le voir passer à travers une cible restée à portée normale se lirait comme un raté.
        /// </summary>
        private const float HeavyRangeMultiplier = 1.4f;

        private PlayerWeapon _weapon;
        private PlayerHealth _health;
        private PlayerMovement _movement;

        private WeaponDefinition _castDefinition;
        private float _spellEndsAt;
        private float _readyAtTime;
        private bool _isCasting;

        /// <summary>
        /// Émis au déclenchement d'un tour, avec sa durée annoncée. L'animation s'y accroche pour
        /// caler son geste sur le tour plutôt que sur une durée qu'elle aurait devinée.
        /// </summary>
        public event Action<WeaponSpell, float> SpellStarted;

        /// <summary>Émis quand le tour s'achève, relâché ou arrivé à son terme.</summary>
        public event Action<WeaponSpell> SpellEnded;

        /// <summary>Le tour que porte l'arme équipée, celui que le clic droit déclenchera.</summary>
        public WeaponSpell EquippedSpell => _weapon != null && _weapon.EquippedDefinition != null
            ? _weapon.EquippedDefinition.Spell
            : WeaponSpell.Parade;

        /// <summary>Vrai pendant qu'un tour se joue.</summary>
        public bool IsCasting => _isCasting;

        /// <summary>Vrai tant que la parade tient : c'est elle qui couvre le porteur.</summary>
        public bool IsGuarding => _isCasting && _castDefinition != null && _castDefinition.Spell == WeaponSpell.Parade;

        /// <summary>Vrai quand le tour peut partir maintenant.</summary>
        public bool IsSpellReady => !_isCasting && Time.time >= _readyAtTime;

        /// <summary>
        /// L'avancement du délai de réemploi, de 0 à la fin du tour à 1 quand il est de nouveau
        /// disponible. Exposé en proportion comme la cadence de l'arme, pour qu'un affichage puisse
        /// en faire un arc sans rien savoir des secondes de chaque tour.
        /// </summary>
        public float CooldownProgress
        {
            get
            {
                float cooldown = _castDefinition != null ? _castDefinition.SpellCooldownSeconds : 0f;

                if (cooldown <= 0f)
                {
                    return 1f;
                }

                return Mathf.Clamp01(1f - (_readyAtTime - Time.time) / cooldown);
            }
        }

        /// <summary>
        /// Secondes qu'il reste à attendre. La proportion suffit à remplir un arc, pas à écrire un
        /// chiffre : « 3 » se lit d'un coup d'œil là où un arc à moitié plein demande d'estimer.
        /// </summary>
        public float CooldownRemaining => Mathf.Max(0f, _readyAtTime - Time.time);

        private void Awake()
        {
            _weapon = GetComponent<PlayerWeapon>();
            _health = GetComponent<PlayerHealth>();
            _movement = GetComponent<PlayerMovement>();
        }

        private void OnEnable()
        {
            if (_spellAction != null)
            {
                _spellAction.action.Enable();
            }
        }

        private void OnDisable()
        {
            // Un avatar désactivé au milieu d'une parade laisserait sa réduction de dégâts en place
            // et reviendrait invulnérable : le tour se termine avec le composant.
            End();

            // L'action reste allumée : elle est partagée par tous les avatars de cette machine, et
            // l'éteindre avec l'un d'eux retirait son tour à celui qu'on pilote.
        }

        private void Update()
        {
            if (_isCasting)
            {
                Continue();
                return;
            }

            if (!CanCast())
            {
                return;
            }

            if (_spellAction != null && _spellAction.action.WasPressedThisFrame())
            {
                Begin(_weapon.EquippedDefinition);
            }
        }

        private bool CanCast()
        {
            // Un panneau ouvert prend la main : cliquer droit dans le shop ne doit pas faire
            // s'élancer le joueur derrière l'interface.
            //
            // Et seul l'avatar piloté ici répond à la touche : les copies des coéquipiers vivent sur
            // cette machine et lisaient la même, si bien qu'un clic droit déclenchait quatre tours à
            // la fois — quatre parades, quatre ruées, chacune chez son propriétaire.
            // Et qui tient la barre ou le canon ne lance rien : ses deux mains sont prises, et une
            // parade tenue au gouvernail couvrait un joueur que rien ne pouvait plus atteindre.
            return Time.time >= _readyAtTime
                   && (_movement == null || _movement.IsLocalPlayer && !_movement.IsControlLocked)
                   && _health != null
                   && !_health.IsDowned
                   && !UI.InteractablePanel.IsAnyOpen;
        }

        private void Begin(WeaponDefinition definition)
        {
            // Une arme sans tour ne consomme rien : ni délai de réemploi, ni verrou sur la frappe.
            // Presser le clic droit avec un balai ne doit pas empêcher de balayer.
            if (definition == null || definition.Spell == WeaponSpell.Aucun)
            {
                return;
            }

            _castDefinition = definition;
            _isCasting = true;

            float seconds = definition.SpellSeconds > 0f ? definition.SpellSeconds : DefaultSpellSeconds;
            _spellEndsAt = Time.time + seconds;

            // La frappe est suspendue pendant le tour, quel qu'il soit : les deux mains tiennent la
            // même arme, elle ne peut pas se garder et trancher dans la même image.
            _weapon.SetAttackLocked(true);

            switch (definition.Spell)
            {
                case WeaponSpell.Parade:
                    _health.SetDamageReduction(definition.SpellPower);
                    break;

                case WeaponSpell.Dash:
                    Dash(definition);
                    break;

                case WeaponSpell.CoupLourd:
                    // Rien encore : le coup part au bout de sa préparation, dans Continue. C'est ce
                    // temps annoncé qui laisse à la cible une chance de s'écarter.
                    break;
            }

            SpellStarted?.Invoke(definition.Spell, seconds);
        }

        private void Continue()
        {
            // Tomber pendant son tour l'interrompt : un joueur à terre ne tient plus rien.
            if (_health != null && _health.IsDowned)
            {
                End();
                return;
            }

            switch (_castDefinition.Spell)
            {
                case WeaponSpell.Parade:
                    // La parade se tient tant que le bouton l'est, et pas au-delà de sa durée :
                    // sans ce plafond, on traverserait un niveau entier à couvert.
                    bool held = _spellAction != null && _spellAction.action.IsPressed();

                    if (!held || Time.time >= _spellEndsAt)
                    {
                        End();
                    }

                    break;

                case WeaponSpell.CoupLourd:
                    if (Time.time >= _spellEndsAt)
                    {
                        _weapon.StrikeWithForce(_castDefinition.SpellPower, HeavyRangeMultiplier, _castDefinition.SpellKnockback);
                        End();
                    }

                    break;

                default:
                    if (Time.time >= _spellEndsAt)
                    {
                        End();
                    }

                    break;
            }
        }

        private void Dash(WeaponDefinition definition)
        {
            if (_movement == null)
            {
                return;
            }

            // La ruée réemploie la projection du déplacement : c'est exactement le même besoin, une
            // vitesse ajoutée qui s'éteint d'elle-même sans que le pas suivant l'efface.
            _movement.ApplyKnockback(_movement.IntendedDirection * definition.SpellPower);
        }

        private void End()
        {
            if (!_isCasting)
            {
                return;
            }

            WeaponSpell spell = _castDefinition.Spell;

            if (spell == WeaponSpell.Parade)
            {
                _health.SetDamageReduction(0f);
            }

            _isCasting = false;
            _weapon.SetAttackLocked(false);

            // Le délai de réemploi part de la fin du tour et non de son début : une parade tenue
            // deux secondes ne doit pas revenir à l'instant où elle est relâchée.
            _readyAtTime = Time.time + _castDefinition.SpellCooldownSeconds;
            SpellEnded?.Invoke(spell);
        }
    }
}
