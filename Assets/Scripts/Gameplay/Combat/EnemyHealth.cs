using System;
using Donjon.Core.Combat;
using Donjon.Core.Net;
using UnityEngine;

namespace Donjon.Gameplay.Combat
{
    /// <summary>
    /// Ce qu'un ennemi encaisse, quand il n'a rien de particulier à en faire.
    ///
    /// La pièce d'échecs et l'alien tiennent leurs points de vie eux-mêmes, parce qu'ils en font
    /// quelque chose : l'une se dédouble, l'autre s'endurcit contre ce qui le frappe. Tout le reste
    /// — chaloupes, pirates, tentacules — n'a besoin que de tomber quand la barre est vide, et ce
    /// composant leur évite d'écrire six fois le même compte à rebours.
    ///
    /// En partie, un seul de ces comptes fait foi. Les coups partent de la machine de celui qui
    /// frappe, mais c'est l'hôte qui retranche et qui prononce la chute ; les autres écrans
    /// n'appliquent que ce qu'on leur annonce, et n'ont jamais leur mot à dire. Sans cette règle,
    /// deux joueurs qui frappent la même créature la tuent chacun de leur côté, à deux instants
    /// différents, et la moitié des coups portés ne comptent pour rien.
    ///
    /// Ce qui meurt disparaît de la scène : un ennemi vaincu qui resterait planté là continuerait de
    /// bloquer les coups portés à ceux qui sont encore debout.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyHealth : MonoBehaviour, IDamageable
    {
        /// <summary>Ce par quoi les points de vie sont multipliés pour tenir dans deux octets.</summary>
        private const float HealthScale = 10f;

        [SerializeField] private float _maxHealth = 40f;

        [Tooltip("Éteint l'objet à sa chute. À décocher pour ce qui doit rester en scène après coup.")]
        [SerializeField] private bool _disableOnDefeat = true;

        private HealthPool _health;
        private NetworkedEnemy _enemy;
        private bool _isDefeated;
        private bool _isScaled;

        /// <summary>Émis quand l'ennemi tombe, une seule fois.</summary>
        public event Action<EnemyHealth> Defeated;

        public bool IsAlive => !_isDefeated && Health.Current > 0f;

        public HealthPool Health
        {
            get
            {
                if (_health == null)
                {
                    _health = new HealthPool(_maxHealth);
                }

                return _health;
            }
        }

        /// <summary>Fixe les points de vie par code, pour ce qui naît en cours de niveau.</summary>
        public void SetMaxHealth(float maxHealth)
        {
            _maxHealth = maxHealth;
            _health = new HealthPool(maxHealth);
        }

        /// <summary>
        /// Majore les points de vie selon l'effectif de l'équipe. Réservée aux boss, et appelée au
        /// moment où le combat s'ouvre : l'effectif n'est sûr qu'une fois tout le monde arrivé.
        ///
        /// Sans effet au deuxième appel : un boss dont le combat reprendrait après une interruption
        /// verrait sinon ses points de vie majorés une fois de plus à chaque reprise.
        /// </summary>
        public void ApplyTeamScaling()
        {
            if (_isScaled)
            {
                return;
            }

            _isScaled = true;
            SetMaxHealth(_maxHealth * TeamScaling.HealthMultiplier);
        }

        public void TakeDamage(DamageInfo damage)
        {
            // Un client ne retranche rien, pas même sur la créature qu'il vient de frapper. Son coup
            // n'est pas perdu pour autant : il est porté chez l'hôte par le même geste que le sien,
            // et ce qu'il en reste lui reviendra annoncé. Le laisser retrancher ici donnerait une
            // barre de vie qui descend deux fois — une chez lui, une à l'annonce.
            if (!NetworkedEnemy.Simulates(_enemy))
            {
                return;
            }

            if (!IsAlive || damage.Amount <= 0f)
            {
                return;
            }

            Health.TakeDamage(damage.Amount);
            AnnounceHealth();

            if (Health.Current > 0f)
            {
                return;
            }

            AnnounceDefeat();
            ApplyDefeat();
        }

        private void Awake()
        {
            _enemy = GetComponent<NetworkedEnemy>();
        }

        private void OnEnable()
        {
            NetMessageRelay.Listen(NetMessageKind.EtatEnnemi, OnStateReceived);
            NetMessageRelay.Listen(NetMessageKind.EnnemiVaincu, OnDefeatReceived);
        }

        private void OnDisable()
        {
            NetMessageRelay.Forget(NetMessageKind.EtatEnnemi, OnStateReceived);
            NetMessageRelay.Forget(NetMessageKind.EnnemiVaincu, OnDefeatReceived);
        }

        /// <summary>
        /// Les points de vie tels que l'hôte les tient. Annoncés à chaque coup encaissé et non à
        /// chaque image : une barre de vie ne bouge que quand on la frappe, et un flux permanent
        /// pour une valeur immobile est précisément ce que ce canal ne peut pas porter.
        /// </summary>
        private void AnnounceHealth()
        {
            if (_enemy == null || !_enemy.TryCompose(NetworkedEnemy.AspectPointsDeVie, out NetWriter writer))
            {
                return;
            }

            writer.WriteQuantized(Health.Current, HealthScale);
            writer.WriteQuantized(Health.Max, HealthScale);
            NetMessageRelay.Announce(NetMessageKind.EtatEnnemi, _enemy.NetId, writer);
        }

        private void AnnounceDefeat()
        {
            if (_enemy == null || !_enemy.TryCompose(out NetWriter writer))
            {
                return;
            }

            NetMessageRelay.Announce(NetMessageKind.EnnemiVaincu, _enemy.NetId, writer);
        }

        private void OnStateReceived(NetMessage message)
        {
            if (_enemy == null || !_enemy.IsAbout(message) || _enemy.IsSimulated)
            {
                return;
            }

            NetReader reader = message.OpenPayload();

            if (reader.ReadByte() != NetworkedEnemy.AspectPointsDeVie)
            {
                return;
            }

            float current = reader.ReadQuantized(HealthScale);
            float max = reader.ReadQuantized(HealthScale);

            if (!reader.IsIntact)
            {
                return;
            }

            // La réserve est refaite plutôt que corrigée : c'est la valeur de l'hôte qui a raison,
            // et un client qui rattraperait l'écart par soustraction accumulerait ses erreurs.
            _health = new HealthPool(max);
            _health.TakeDamage(max - current);
        }

        private void OnDefeatReceived(NetMessage message)
        {
            if (_enemy == null || !_enemy.IsAbout(message) || _enemy.IsSimulated || _isDefeated)
            {
                return;
            }

            ApplyDefeat();
        }

        /// <summary>
        /// La chute, jouée de la même façon partout : celui qui l'a décidée et ceux qui l'apprennent
        /// passent par ici, si bien qu'il n'y a qu'une version de ce qui arrive à un ennemi vaincu.
        /// </summary>
        private void ApplyDefeat()
        {
            _isDefeated = true;
            Defeated?.Invoke(this);

            if (!_disableOnDefeat)
            {
                return;
            }

            // Une créature du réseau est reprise et non éteinte : éteindre un objet ne se réplique
            // pas, et le rat serait tombé chez l'hôte tout en continuant de trottiner chez les
            // autres. Ce qui n'est pas du réseau s'éteint comme avant, et peut donc resservir.
            if (_enemy != null && _enemy.NetId != 0u)
            {
                NetSpawner.Despawn(gameObject);
                return;
            }

            gameObject.SetActive(false);
        }
    }
}
