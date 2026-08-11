using Donjon.Core.Combat;
using Donjon.Core.Net;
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
    ///
    /// C'est lui, et non le kraken, qui porte l'identité réseau du gardien : c'est lui qu'on abat,
    /// et ses points de vie sont ce qui reste à faire tomber. Sa montée et sa chute sont menées là
    /// où on le simule, et arrivent ailleurs par la réplication de sa pose — sa hauteur est
    /// précisément ce qui annonce le coup, et il n'y a pas d'autre façon de la faire voir juste.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class KrakenTentacle : MonoBehaviour, ISimulatedBrain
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

        [Header("Ondulation")]
        [Tooltip("Amplitude du balancement au repos, en degrés d'inclinaison.")]
        [SerializeField] private float _swayDegrees = 9f;

        [Tooltip("Balancements par seconde. Lent : c'est une masse dans l'eau, pas un fouet.")]
        [SerializeField] private float _swaysPerSecond = 0.35f;

        [Tooltip("De combien il s'enroule vers l'arrière en armant son coup, en degrés.")]
        [SerializeField] private float _coilDegrees = 28f;

        private EnemyHealth _health;
        private EnemyTelegraph _telegraph;
        private NetworkedEnemy _enemy;
        private Action _action = Action.Dresse;
        private float _actionStart;
        private float _actionEndsAt;
        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private bool _hasStruck;

        /// <summary>
        /// Le décalage de phase de ce bras dans l'ondulation commune. Sans lui, les six tentacules
        /// d'un même kraken se balanceraient à l'unisson : on ne verrait plus une bête mais un
        /// mécanisme, ce qui est exactement le contraire de ce qu'on veut d'une masse vivante.
        ///
        /// Tiré du nom de l'objet et non au sort : le montage nomme les bras par leur rang, et une
        /// phase tirée à chaque éveil aurait donné une ondulation différente sur chaque machine — la
        /// pose du bras étant répliquée, les deux se seraient contredites une image sur deux.
        /// </summary>
        private float _swayPhase;

        /// <summary>Ce qu'on a annoncé de son geste, pour ne reparler qu'à ses changements.</summary>
        private Action _announcedAction = Action.Dresse;

        /// <summary>
        /// Le temps écoulé pour ce bras depuis son éveil, en pas de simulation. Ses délais s'y
        /// fient plutôt qu'à <c>Time.time</c>, qui ne bouge pas entre deux pas rejoués dans la même
        /// image de rattrapage.
        /// </summary>
        private float _simulatedTime;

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
            _enemy = GetComponent<NetworkedEnemy>();
            _restPosition = transform.localPosition;
            _restRotation = transform.localRotation;

            // Une phase par bras, déduite de son nom : « KrakenTentacle3 » ondule un tiers de cycle
            // après « KrakenTentacle1 ». Le calcul vaut la même chose sur les deux machines, ce qui
            // n'aurait pas été le cas d'un tirage.
            _swayPhase = Mathf.Abs(name.GetHashCode() % 360) * Mathf.Deg2Rad;
        }

        private void OnEnable()
        {
            NetMessageRelay.Listen(NetMessageKind.EtatEnnemi, OnStateReceived);
        }

        private void OnDisable()
        {
            NetMessageRelay.Forget(NetMessageKind.EtatEnnemi, OnStateReceived);
        }

        /// <summary>
        /// Le pas de la conduite, joué par <see cref="Donjon.Core.Net.SimulationPump"/> — au tick
        /// réseau en partie, à l'image hors ligne.
        /// </summary>
        public void Simulate(float delta)
        {
            if (!IsAlive)
            {
                return;
            }

            // Chez qui ne le simule pas, le bras ne se cabre ni ne s'abat de lui-même : sa hauteur
            // arrive par la réplication de sa pose, et l'écrire ici la contredirait une image sur
            // deux. Il ne reste qu'à porter sa posture à l'écran.
            if (!NetworkedEnemy.Simulates(_enemy))
            {
                _telegraph?.SetStance(Stance);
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
                    transform.localPosition = Vector3.Lerp(transform.localPosition, _restPosition, 6f * delta);
                    break;
            }

            Onduler(progress);

            _telegraph?.SetStance(Stance);
            AnnounceActionIfChanged();
            _simulatedTime += delta;
        }

        /// <summary>
        /// L'ondulation du bras : un balancement continu, et un enroulement pendant qu'il arme.
        ///
        /// Six cylindres parfaitement droits et parfaitement immobiles autour d'un navire ne se
        /// lisaient pas comme un kraken mais comme des piliers — on ne savait même pas qu'ils
        /// étaient vivants avant qu'ils ne s'abattent. Le balancement, lent et décalé d'un bras à
        /// l'autre, est ce qui les fait tenir ensemble comme une bête.
        ///
        /// L'enroulement, lui, n'est pas décoratif : le bras part en arrière avant de tomber, comme
        /// un bras qui prend son élan. C'est la même information que sa montée, dite une seconde
        /// fois par la forme — et un joueur qui ne regarde pas la hauteur voit quand même le coup
        /// venir. Il se relâche d'un coup au moment de la frappe, ce qui donne le fouetté.
        ///
        /// Le tout est écrit dans la rotation, jamais dans la position : celle-ci porte la hauteur,
        /// qui est ce que le coup annonce, et y ajouter un balancement en brouillerait la lecture.
        /// Comme la position, la rotation voyage par la réplication de la pose ; ce calcul n'a donc
        /// lieu que là où l'on simule le bras, et se voit partout.
        /// </summary>
        private void Onduler(float progress)
        {
            // Le temps de simulation plutôt que Time.time, comme tous les délais de cette conduite :
            // c'est le seul qui avance à la même cadence que le pas qui écrit la pose.
            float sway = Mathf.Sin(_simulatedTime * _swaysPerSecond * Mathf.PI * 2f + _swayPhase) * _swayDegrees;

            float coil = 0f;

            switch (_action)
            {
                case Action.Annonce:
                    // Il s'enroule à mesure qu'il monte : les deux disent la même chose, et arrivent
                    // à leur maximum au même instant — celui d'avant la chute.
                    coil = -_coilDegrees * Mathf.SmoothStep(0f, 1f, progress);
                    break;

                case Action.Frappe:
                    // Et il se déroule d'un coup, plus vite qu'il ne s'est enroulé : c'est ce
                    // décalage entre les deux vitesses qui fait le fouetté plutôt que le va-et-vient.
                    coil = Mathf.Lerp(-_coilDegrees, _coilDegrees * 0.5f, progress * progress);
                    break;
            }

            transform.localRotation = _restRotation * Quaternion.Euler(coil, 0f, sway);
        }

        /// <summary>
        /// Fait savoir ce qu'il arme. Sa hauteur se voit déjà — sa pose voyage — mais la teinte qui
        /// distingue un bras qui se cabre d'un bras au repos, non. C'est peu, et c'est pourtant ce
        /// qui dit à l'équipe que le coup part de ce bras-là et pas d'un autre.
        /// </summary>
        private void AnnounceActionIfChanged()
        {
            if (_action == _announcedAction || _enemy == null)
            {
                return;
            }

            if (!_enemy.TryCompose(NetworkedEnemy.AspectConduite, out NetWriter writer))
            {
                return;
            }

            _announcedAction = _action;
            writer.WriteByte((byte)_action);
            NetMessageRelay.Announce(NetMessageKind.EtatEnnemi, _enemy.NetId, writer);
        }

        private void OnStateReceived(NetMessage message)
        {
            if (_enemy == null || !_enemy.IsAbout(message) || _enemy.IsSimulated)
            {
                return;
            }

            NetReader reader = message.OpenPayload();

            if (reader.ReadByte() != NetworkedEnemy.AspectConduite)
            {
                return;
            }

            byte action = reader.ReadByte();

            if (reader.IsIntact)
            {
                _action = (Action)action;
            }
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
            return duration <= 0f ? 1f : Mathf.Clamp01((_simulatedTime - _actionStart) / duration);
        }

        private void Begin(Action action, float duration)
        {
            _action = action;
            _actionStart = _simulatedTime;
            _actionEndsAt = _simulatedTime + duration;
        }
    }
}
