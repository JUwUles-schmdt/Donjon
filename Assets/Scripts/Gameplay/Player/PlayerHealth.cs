using System;
using System.Collections.Generic;
using Donjon.Core.Audio;
using Donjon.Core.Combat;
using Donjon.Core.Economy;
using Donjon.Gameplay.Audio;
using UnityEngine;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// Les points de vie d'un joueur, son passage à terre et sa relève. Le maximum vient du palier
    /// d'armure de l'équipe, ce qui rend l'achat visible en jeu et pas seulement dans le shop.
    /// </summary>
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        private static readonly List<PlayerHealth> s_activePlayers = new List<PlayerHealth>();
        private static bool s_allDownedAnnounced;

        [Header("Points de vie")]
        [SerializeField] private float _baseMaxHealth = 100f;

        [Header("Relève")]
        [Tooltip("Part des points de vie maximum rendue au joueur relevé.")]
        [SerializeField, Range(0.05f, 1f)] private float _reviveHealthRatio = 0.5f;

        private HealthPool _health;
        private ProgressionState _progression;
        private bool _isDowned;
        private bool _isReady;
        private float _damageReduction;

        /// <summary>
        /// Émis quand tous les joueurs présents sont à terre au même moment. Émis une seule fois
        /// tant qu'aucun joueur n'est relevé, même si plusieurs tombent dans la même image.
        /// </summary>
        public static event Action AllPlayersDowned;

        public static IReadOnlyList<PlayerHealth> ActivePlayers => s_activePlayers;

        public event Action<PlayerHealth> Downed;

        public event Action<PlayerHealth> Revived;

        public HealthPool Health
        {
            get
            {
                EnsureReady();
                return _health;
            }
        }

        /// <summary>Un joueur à terre est immobilisé, ne frappe plus et n'encaisse plus de dégâts.</summary>
        public bool IsDowned => _isDowned;

        /// <summary>Vivant au sens du contrat de dégâts : un joueur à terre n'est plus une cible.</summary>
        public bool IsAlive => !_isDowned;

        /// <summary>
        /// La part des dégâts que le joueur ne subit pas, de 0 à 1. Nulle en temps normal, elle ne
        /// monte que le temps d'une parade.
        /// </summary>
        public float DamageReduction => _damageReduction;

        /// <summary>
        /// Couvre le joueur, ou le découvre en revenant à zéro.
        ///
        /// La réduction est tenue ici plutôt que dans le tour qui la pose : c'est le porteur qui
        /// encaisse, et rien de ce qui le frappe n'a à savoir qu'une parade existe. C'est aussi ce
        /// qui fait qu'une parade couvre contre un boulet de canon comme contre une pièce d'échecs.
        /// </summary>
        public void SetDamageReduction(float ratio)
        {
            _damageReduction = Mathf.Clamp01(ratio);
        }

        private void Awake()
        {
            EnsureReady();
        }

        private void OnEnable()
        {
            EnsureReady();
        }

        private void OnDisable()
        {
            Unregister();
        }

        private void OnDestroy()
        {
            Unregister();

            if (_health != null)
            {
                _health.Depleted -= OnHealthDepleted;
            }
        }

        /// <summary>
        /// Prépare les points de vie et inscrit le joueur au registre d'équipe. Appelée depuis
        /// <see cref="Awake"/> mais aussi depuis chaque point d'entrée public : Unity n'appelle pas
        /// <see cref="Awake"/> hors mode Play, et l'ordre d'exécution entre composants n'est pas garanti.
        /// </summary>
        private void EnsureReady()
        {
            if (_isReady)
            {
                Register();
                return;
            }

            _isReady = true;
            _health = new HealthPool(_baseMaxHealth);
            _health.Depleted += OnHealthDepleted;
            Register();

            // L'avatar se rattache seul à la progression de l'équipe quand la boucle tourne :
            // sans cela, chaque scène devrait recâbler ses joueurs à la main.
            if (_progression == null && Core.Flow.GameFlowController.Instance != null)
            {
                BindProgression(Core.Flow.GameFlowController.Instance.Progression);
            }
        }

        private void Register()
        {
            if (s_activePlayers.Contains(this))
            {
                return;
            }

            s_activePlayers.Add(this);

            // Un joueur qui rejoint remet le compteur : l'équipe n'est plus entièrement à terre.
            s_allDownedAnnounced = false;
        }

        private void Unregister()
        {
            s_activePlayers.Remove(this);
        }

        /// <summary>
        /// Rattache ce joueur à la progression de l'équipe, d'où vient son plafond de points de vie.
        /// Sans progression, le joueur garde son maximum de base : la scène reste jouable au montage.
        /// </summary>
        public void BindProgression(ProgressionState progression)
        {
            EnsureReady();

            if (_progression != null)
            {
                _progression.UpgradePurchased -= OnUpgradePurchased;
            }

            _progression = progression;

            if (_progression != null)
            {
                _progression.UpgradePurchased += OnUpgradePurchased;
            }

            RefreshMaxHealth();
        }

        public void TakeDamage(DamageInfo damage)
        {
            // Le jeu est strictement joueurs contre environnement : un coup venant d'un joueur
            // n'atteint jamais un autre joueur, quelle que soit la portée de l'arme.
            if (damage.FromPlayer)
            {
                return;
            }

            if (_isDowned)
            {
                return;
            }

            EnsureReady();
            _health.TakeDamage(damage.Amount * (1f - _damageReduction));
            SoundDirector.Instance?.Play(SoundRoles.CoupEncaisseJoueur, transform.position);
        }

        /// <summary>
        /// Rend des points de vie, sans jamais dépasser le maximum. Un joueur à terre n'en reçoit
        /// pas : il attend qu'un coéquipier vienne le relever, et rien d'autre ne doit le remettre
        /// debout — surtout pas une arme qui continuerait de frapper.
        /// </summary>
        public void Heal(float amount)
        {
            if (_isDowned || amount <= 0f)
            {
                return;
            }

            EnsureReady();
            _health.Heal(amount);
        }

        /// <summary>
        /// Ajoute des points de vie maximum, et les rend dans la foulée.
        ///
        /// Rendus, parce qu'un bonus de vie qui ne remplirait pas ce qu'il ajoute ne se sentirait
        /// qu'au prochain soin : on l'aurait ramassé sans rien voir changer.
        /// </summary>
        public void AddMaxHealthBonus(float amount)
        {
            if (amount <= 0f)
            {
                return;
            }

            EnsureReady();
            _baseMaxHealth += amount;
            RefreshMaxHealth();
            _health.Heal(amount);
        }

        /// <summary>Remet le joueur debout avec une fraction de ses points de vie maximum.</summary>
        public void Revive()
        {
            EnsureReady();

            if (!_isDowned)
            {
                return;
            }

            _isDowned = false;
            _health.SetToRatio(_reviveHealthRatio);
            s_allDownedAnnounced = false;
            Revived?.Invoke(this);
        }

        /// <summary>Remet le joueur debout et en pleine vie, ce que fait le retour au hub.</summary>
        public void ResetForHub()
        {
            EnsureReady();
            _isDowned = false;
            RefreshMaxHealth();
            _health.Refill();
            s_allDownedAnnounced = false;
            Revived?.Invoke(this);
        }

        private void OnUpgradePurchased(UpgradeKey key)
        {
            if (key == UpgradeKey.Armor)
            {
                RefreshMaxHealth();
            }
        }

        private void RefreshMaxHealth()
        {
            float max = _progression == null ? _baseMaxHealth : _progression.GetMaxHealth(_baseMaxHealth);
            _health.SetMax(max);
        }

        private void OnHealthDepleted()
        {
            if (_isDowned)
            {
                return;
            }

            _isDowned = true;
            Downed?.Invoke(this);
            AnnounceIfEveryoneIsDown();
        }

        private static void AnnounceIfEveryoneIsDown()
        {
            // Une entrée détruite reste dans la liste si OnDisable n'a pas été joué ; la purger ici
            // évite qu'un avatar disparu compte comme un coéquipier encore debout.
            s_activePlayers.RemoveAll(player => player == null);

            if (s_allDownedAnnounced || s_activePlayers.Count == 0)
            {
                return;
            }

            foreach (PlayerHealth player in s_activePlayers)
            {
                if (!player._isDowned)
                {
                    return;
                }
            }

            s_allDownedAnnounced = true;
            AllPlayersDowned?.Invoke();
        }
    }
}
