using System;
using Donjon.Core.Audio;
using Donjon.Core.Combat;
using Donjon.Core.Net;
using Donjon.Gameplay.Audio;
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

        /// <summary>
        /// Les points de vie tels que le montage les a écrits, avant tout effet d'effectif. Retenus
        /// à part parce que la mise à l'échelle se rejoue : la recalculer depuis un maximum déjà
        /// majoré la multiplierait une fois de plus à chaque appel.
        /// </summary>
        private float _baseMaxHealth;
        private bool _hasBase;

        /// <summary>Le facteur d'effectif déjà appliqué. Un vaut « aucun ».</summary>
        private float _appliedScaling = 1f;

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

        /// <summary>
        /// Fixe les points de vie par code, pour ce qui naît en cours de niveau.
        ///
        /// La valeur donnée devient la nouvelle référence, effectif non compris : c'est un réglage
        /// de créature, au même titre que ce que le montage écrit, et la mise à l'échelle se
        /// rejouera par-dessus.
        /// </summary>
        public void SetMaxHealth(float maxHealth)
        {
            _baseMaxHealth = maxHealth;
            _hasBase = true;
            _appliedScaling = 1f;
            _maxHealth = maxHealth;
            _health = new HealthPool(maxHealth);
        }

        /// <summary>
        /// Majore les points de vie selon l'effectif de l'équipe.
        ///
        /// Elle ne vaut plus pour les seuls boss. Une vague taillée pour un joueur tombe devant
        /// quatre avant d'avoir traversé la salle : le nombre des créatures était censé faire cette
        /// difficulté à lui seul, mais il ne la fait que si chacune tient assez longtemps pour qu'on
        /// ait à la traiter. Toute créature passe donc par ici, à son entrée en jeu.
        ///
        /// <b>Elle se rejoue sans se cumuler.</b> Le facteur appliqué est retenu, et un second appel
        /// ne fait que rattraper l'écart s'il en existe un. C'est ce qui permet de l'appeler à
        /// l'éveil — où l'effectif n'est pas encore sûr, une créature de scène étant réveillée bien
        /// avant que l'équipe soit au complet — puis de nouveau à l'ouverture du combat, où il l'est.
        /// La proportion de vie en cours est conservée : une créature déjà entamée ne se soigne pas
        /// parce qu'un joueur vient d'arriver.
        /// </summary>
        public void ApplyTeamScaling()
        {
            EnsureBase();
            float wanted = TeamScaling.HealthMultiplier;

            if (Mathf.Approximately(wanted, _appliedScaling))
            {
                return;
            }

            float ratio = _health == null ? 1f : Health.Ratio;
            _appliedScaling = wanted;
            _maxHealth = _baseMaxHealth * wanted;

            _health = new HealthPool(_maxHealth);
            _health.SetToRatio(ratio);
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
                // Encaissé sans tomber : le coup qui achève joue le rôle de la mort à la place,
                // plus bas — les deux à la fois ferait deux sons pour un seul coup.
                SoundDirector.Instance?.Play(SoundRoles.CoupEncaisseEnnemi, transform.position);
                return;
            }

            AnnounceDefeat();
            ApplyDefeat();
        }

        /// <summary>
        /// Retient les points de vie du montage la première fois qu'on en a besoin. Fait ici et non
        /// dans <c>Awake</c> : Unity ne l'appelle pas hors mode Lecture, et une créature examinée
        /// par un test ou par le vérificateur de montage doit répondre juste elle aussi.
        /// </summary>
        private void EnsureBase()
        {
            if (!_hasBase)
            {
                _hasBase = true;
                _baseMaxHealth = _maxHealth;
            }
        }

        private void Awake()
        {
            _enemy = GetComponent<NetworkedEnemy>();
            EnsureBase();
        }

        private void OnEnable()
        {
            NetMessageRelay.Listen(NetMessageKind.EtatEnnemi, OnStateReceived);
            NetMessageRelay.Listen(NetMessageKind.EnnemiVaincu, OnDefeatReceived);

            // L'effectif est pris en compte dès l'entrée en jeu, et plus seulement pour les boss.
            // Une créature de scène est réveillée avant que l'équipe soit au complet : le compte
            // qu'elle lit ici peut donc être faux, et c'est sans conséquence — la mise à l'échelle
            // se rejoue, et le contrôleur du niveau la rappelle une fois tout le monde arrivé.
            ApplyTeamScaling();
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

            // Relevé avant d'écraser la réserve : c'est en comparant à l'ancienne valeur qu'on sait
            // ici, chez le client, si ce message dit un coup encaissé plutôt qu'une simple remise à
            // niveau — la mort, elle, arrive par son propre message et se joue dans ApplyDefeat.
            float previous = _health?.Current ?? current;

            // La réserve est refaite plutôt que corrigée : c'est la valeur de l'hôte qui a raison,
            // et un client qui rattraperait l'écart par soustraction accumulerait ses erreurs.
            _health = new HealthPool(max);
            _health.TakeDamage(max - current);

            if (current < previous && current > 0f)
            {
                SoundDirector.Instance?.Play(SoundRoles.CoupEncaisseEnnemi, transform.position);
            }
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

            // Ici, et nulle part ailleurs : c'est le seul point que la chute emprunte chez l'hôte
            // comme chez le client (voir le commentaire de la méthode), et c'est donc le seul qui
            // la fasse entendre une fois chez chacun.
            SoundDirector.Instance?.Play(SoundRoles.EnnemiMort, transform.position);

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
