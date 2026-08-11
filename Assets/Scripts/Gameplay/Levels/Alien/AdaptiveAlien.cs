using System;
using System.Collections.Generic;
using Donjon.Core.Combat;
using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Alien
{
    /// <summary>
    /// Ce que l'alien encaisse : ses points de vie, et la façon dont il s'endurcit contre la
    /// manière dont on le frappe. Marteler d'une seule manière devient de moins en moins efficace,
    /// ce qui donne son intérêt à une équipe qui alterne le tranchant, le perçant et le contondant.
    ///
    /// L'adaptation porte sur le type de dégâts et non sur l'arme : deux armes qui tranchent lui
    /// sont une seule et même menace, et il n'a rien à savoir de l'armurerie.
    ///
    /// Sa conduite au combat est ailleurs, dans <see cref="AlienBossPattern"/> : ce qu'il subit et
    /// ce qu'il entreprend sont deux sujets, et les mêler donnerait un fichier qu'on ne relit plus.
    ///
    /// À plusieurs, l'adaptation est ce qui ne peut surtout pas être compté deux fois. Deux joueurs
    /// qui frappent ensemble sans se le dire feraient monter chacun sa propre résistance, chacun à
    /// la moitié de la vitesse réelle : le tranchant serait à trente pour cent chez l'un et à
    /// trente chez l'autre là où l'alien en a encaissé de quoi monter à soixante. La créature
    /// deviendrait alors plus faible à deux qu'à un, et l'équipe verrait deux jauges différentes
    /// pour un seul adversaire. L'hôte retranche donc seul, et annonce ce qu'il en reste.
    /// </summary>
    public class AdaptiveAlien : MonoBehaviour, IDamageable
    {
        /// <summary>Ce par quoi points de vie et résistances sont multipliés pour tenir dans deux octets.</summary>
        private const float HealthScale = 10f;

        /// <summary>
        /// Ce par quoi une résistance est multipliée. Mille pour un nombre entre zéro et un : c'est
        /// le millième de résistance, très en dessous de ce qu'un pour cent affiché laisse voir.
        /// </summary>
        private const float ResistanceScale = 1000f;

        [Header("Résistance")]
        [SerializeField] private float _maxHealth = 400f;

        [Tooltip("Décocher pour une créature qui encaisse tout de la même façon, sans s'endurcir.")]
        [SerializeField] private bool _adapts = true;

        [Tooltip("Résistance gagnée à chaque coup encaissé de la même nature.")]
        [SerializeField, Range(0.001f, 0.5f)] private float _adaptationPerHit = 0.03f;

        [Tooltip("Résistance maximale à une nature de coup donnée.")]
        [SerializeField, Range(0.05f, 0.95f)] private float _maxResistance = 0.6f;

        /// <summary>
        /// Les trois natures de coup, dans l'ordre où elles voyagent. Un tableau et non les valeurs
        /// de l'énumération relues à chaque envoi : ce qui part sur le fil doit être fixé une fois
        /// pour toutes ici, sans quoi ajouter une nature ferait lire à un joueur le contondant là
        /// où l'autre a écrit le perçant.
        /// </summary>
        private static readonly DamageType[] s_wireOrder =
        {
            DamageType.Tranchant,
            DamageType.Percant,
            DamageType.Contondant
        };

        private readonly Dictionary<DamageType, float> _resistances = new Dictionary<DamageType, float>();
        private HealthPool _health;
        private NetworkedEnemy _enemy;
        private bool _isInvulnerable;
        private bool _isScaled;
        private bool _isDefeated;

        /// <summary>Émis quand l'alien tombe.</summary>
        public event Action<AdaptiveAlien> Defeated;

        /// <summary>
        /// La nature du dernier coup encaissé. C'est celle dont l'ATH montre l'adaptation :
        /// afficher les trois en même temps noierait la seule qui renseigne sur ce qu'on est en
        /// train de faire.
        /// </summary>
        public DamageType LastDamageType { get; private set; } = DamageType.Tranchant;

        /// <summary>Plafond de résistance, dont l'ATH tire l'échelle de sa jauge d'adaptation.</summary>
        public float MaxResistance => _maxResistance;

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
        /// Vrai quand cette créature s'endurcit contre ce qui la frappe.
        ///
        /// Le minotaure du dédale ne le fait pas, et c'est ce qui le distingue de l'alien dont il
        /// emprunte le composant. L'adaptation demande d'alterner les natures de coup, ce qui n'a de
        /// sens que face à un adversaire qu'on affronte longtemps en équipe complète et dont on lit
        /// la jauge à l'écran. Au fond d'un dédale, elle ne se lisait nulle part : elle punissait
        /// simplement quiconque était venu avec une seule arme, sans jamais lui dire pourquoi ses
        /// coups portaient de moins en moins.
        /// </summary>
        public bool Adapts => _adapts;

        /// <summary>Résistance acquise contre une nature de coup, entre 0 et le plafond configuré.</summary>
        public float GetResistance(DamageType damageType)
        {
            return _resistances.TryGetValue(damageType, out float resistance) ? resistance : 0f;
        }

        /// <summary>
        /// Majore ses points de vie selon l'effectif de l'équipe, une seule fois.
        ///
        /// Appelée au démarrage du niveau et non au réveil du composant : l'équipe n'est au complet
        /// qu'une fois tout le monde chargé, et compter avant reviendrait à tailler le boss pour le
        /// premier arrivé.
        /// </summary>
        public void ApplyTeamScaling()
        {
            if (_isScaled)
            {
                return;
            }

            _isScaled = true;
            _maxHealth *= TeamScaling.HealthMultiplier;
            _health = new HealthPool(_maxHealth);
        }

        /// <summary>
        /// Rend l'alien intouchable, ou le rend de nouveau vulnérable.
        ///
        /// C'est ce qui fait de la chasse une chasse : dans le dédale, il poursuit et ne se combat
        /// pas. Sans cela, l'équipe se retournerait dans le premier couloir venu pour l'abattre là,
        /// et la phase entière se réduirait au combat qu'elle vient d'interrompre.
        /// </summary>
        public void SetInvulnerable(bool invulnerable)
        {
            _isInvulnerable = invulnerable;
        }

        public void TakeDamage(DamageInfo damage)
        {
            // Un client ne retranche rien et n'apprend rien : son coup part chez l'hôte par le même
            // geste que le sien, et l'état qui en résulte lui revient annoncé. C'est ce qui fait
            // que les deux joueurs frappent une seule et même créature.
            if (!NetworkedEnemy.Simulates(_enemy) || !IsAlive || _isInvulnerable || damage.Amount <= 0f)
            {
                return;
            }

            LastDamageType = damage.Type;

            // Sans adaptation, tout passe en entier et rien ne monte : c'est le minotaure du
            // dédale, qui n'est qu'une masse de points de vie et l'assume.
            float resistance = _adapts ? GetResistance(damage.Type) : 0f;

            // La résistance s'applique au coup qui la fait monter, pas au suivant : le premier
            // coup d'une nature encore inconnue passe donc en entier.
            Health.TakeDamage(damage.Amount * (1f - resistance));

            if (_adapts)
            {
                _resistances[damage.Type] = Mathf.Min(_maxResistance, resistance + _adaptationPerHit);
            }

            AnnounceVitals();

            if (IsAlive)
            {
                return;
            }

            ApplyDefeat();
        }

        private void Awake()
        {
            _enemy = GetComponent<NetworkedEnemy>();
        }

        private void OnEnable()
        {
            NetMessageRelay.Listen(NetMessageKind.EtatNiveau, OnLevelStateReceived);
        }

        private void OnDisable()
        {
            NetMessageRelay.Forget(NetMessageKind.EtatNiveau, OnLevelStateReceived);
        }

        /// <summary>
        /// Ce qu'il a encaissé et ce qu'il en a appris, en un seul message : un coup change les
        /// deux à la fois, et les séparer laisserait une image où la vie a baissé sans que
        /// l'adaptation ait bougé — exactement ce que ce boss demande de lire ensemble.
        ///
        /// Annoncé à chaque coup et non à chaque image : entre deux coups, il n'y a rien à dire.
        /// </summary>
        private void AnnounceVitals()
        {
            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)LevelStateAspect.ResistanceAlien);
            writer.WriteQuantized(Health.Current, HealthScale);
            writer.WriteQuantized(Health.Max, HealthScale);
            writer.WriteByte((byte)LastDamageType);

            foreach (DamageType type in s_wireOrder)
            {
                writer.WriteQuantized(GetResistance(type), ResistanceScale);
            }

            NetMessageRelay.Announce(NetMessageKind.EtatNiveau, 0u, writer);
        }

        private void OnLevelStateReceived(NetMessage message)
        {
            // L'hôte vient d'appliquer ce qu'il annonce : le rejouer ne ferait que réécrire les
            // mêmes chiffres, arrondis une fois de plus au passage sur le fil.
            if (NetworkAuthority.IsHost)
            {
                return;
            }

            NetReader reader = message.OpenPayload();

            if ((LevelStateAspect)reader.ReadByte() != LevelStateAspect.ResistanceAlien)
            {
                return;
            }

            float current = reader.ReadQuantized(HealthScale);
            float max = reader.ReadQuantized(HealthScale);
            byte lastType = reader.ReadByte();
            float[] resistances = new float[s_wireOrder.Length];

            for (int i = 0; i < s_wireOrder.Length; i++)
            {
                resistances[i] = reader.ReadQuantized(ResistanceScale);
            }

            if (!reader.IsIntact)
            {
                return;
            }

            // La réserve est refaite plutôt que corrigée : c'est la valeur de l'hôte qui a raison,
            // et rattraper l'écart par soustraction accumulerait les erreurs d'arrondi.
            _health = new HealthPool(max);
            _health.TakeDamage(max - current);
            LastDamageType = (DamageType)lastType;

            for (int i = 0; i < s_wireOrder.Length; i++)
            {
                _resistances[s_wireOrder[i]] = resistances[i];
            }

            if (Health.Current <= 0f)
            {
                ApplyDefeat();
            }
        }

        /// <summary>
        /// La chute, jouée de la même façon partout : celui qui la décide et ceux qui l'apprennent
        /// passent par ici. Il s'éteint plutôt que d'être repris — c'est une créature posée au
        /// montage, dont la scène doit pouvoir se rejouer telle qu'elle a été montée.
        /// </summary>
        private void ApplyDefeat()
        {
            if (_isDefeated)
            {
                return;
            }

            _isDefeated = true;
            Defeated?.Invoke(this);
            gameObject.SetActive(false);
        }
    }
}
