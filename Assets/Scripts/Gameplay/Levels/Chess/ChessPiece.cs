using System;
using System.Collections.Generic;
using Donjon.Core.Combat;
using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Chess
{
    /// <summary>
    /// Une pièce d'échecs. Toutes partagent ce composant : ce qui les distingue tient dans leurs
    /// chiffres et dans la liste de capacités qu'on leur donne au montage.
    ///
    /// Un seul composant pour six pièces plutôt qu'un par pièce, parce que la dame se définit
    /// précisément comme un emprunt : lui donner le tour d'une pièce déjà rencontrée ne doit
    /// demander aucune ligne de code, seulement une entrée de plus dans sa liste.
    ///
    /// Rien de ce qu'elle fait ne part sans s'annoncer : elle arme son coup, se fige le temps de
    /// l'annonce, puis frappe. Un coup qu'on voit venir se combat, un coup qui tombe sans prévenir
    /// se subit, et une salle de six pièces qui frappaient toutes à l'instant où elles arrivaient à
    /// portée ne laissait rien à jouer d'autre que de reculer.
    ///
    /// Elle ne reste pas ouverte après son coup : elle reprend aussitôt. L'ouverture est le
    /// privilège d'un boss, qu'on affronte longtemps et dont on apprend le rythme ; une garde de
    /// salle qu'on ne croise qu'une fois n'a pas de rythme à apprendre.
    /// </summary>
    public class ChessPiece : MonoBehaviour, IDamageable
    {
        /// <summary>Ce que la pièce est en train de faire. L'ATH s'en sert pour l'annoncer.</summary>
        public enum Action
        {
            Traque,
            AnnonceFrappe,
            AnnonceClonage,
            AnnonceTeleportation,
            AnnonceCharge,
            Charge
        }

        [Header("Identité")]
        [SerializeField] private string _displayName = "Pièce";

        [Header("Résistance")]
        [SerializeField] private float _maxHealth = 60f;

        [Header("Riposte")]
        [SerializeField] private float _damagePerHit = 12f;
        [SerializeField] private float _secondsBetweenHits = 2f;
        [SerializeField] private float _range = 3f;

        [Header("Déplacement")]
        [SerializeField] private float _moveSpeed = 3f;

        [Tooltip("Distance maximale à laquelle la pièce s'écarte de son point de départ.")]
        [SerializeField] private float _roamRadius = 6f;

        [Header("Capacités")]
        [SerializeField] private List<ChessAbility> _abilities = new List<ChessAbility>();

        [Tooltip("Chance d'employer une capacité plutôt que de frapper, quand l'occasion se présente.")]
        [SerializeField, Range(0f, 1f)] private float _abilityChance = 0.5f;

        [SerializeField] private float _secondsBetweenAbilities = 6f;

        [Header("Clonage")]
        [Tooltip("Nombre de dédoublements encore possibles. Un clone en hérite d'un de moins.")]
        [SerializeField] private int _cloneBudget = 2;

        [Header("Téléportation")]
        [Tooltip("Distance à laquelle la pièce réapparaît dans le dos de sa cible.")]
        [SerializeField] private float _teleportDistance = 2.5f;

        [Header("Charge")]
        [SerializeField] private float _chargeRange = 14f;
        [SerializeField] private float _chargeSpeed = 20f;
        [SerializeField] private float _chargeSeconds = 0.8f;
        [SerializeField] private float _chargeDamage = 16f;
        [SerializeField] private float _chargeKnockback = 12f;

        [Header("Annonce")]
        [Tooltip("Temps pendant lequel la pièce arme son coup, immobile, avant qu'il ne parte.")]
        [SerializeField] private float _telegraphSeconds = 0.5f;

        [Tooltip("Temps d'annonce d'un tour. Plus long qu'un coup ordinaire : il fait plus de dégât.")]
        [SerializeField] private float _abilityTelegraphSeconds = 0.7f;

        private HealthPool _health;
        private EnemyTelegraph _telegraph;
        private bool _isScaled;
        private float _nextHitTime;
        private float _nextAbilityTime;
        private Action _action = Action.Traque;
        private float _actionEndsAt;
        private Vector3 _chargeDirection;
        private bool _chargeHasHit;

        private Vector3 _anchor;

        /// <summary>Émis quand la pièce tombe.</summary>
        public event Action<ChessPiece> Defeated;

        /// <summary>
        /// Émis quand la pièce s'est dédoublée, avec le double. La salle s'en sert pour suivre
        /// tout ce qu'il lui reste à abattre : un pion tué pendant que son clone vit encore
        /// n'ouvre aucune porte.
        /// </summary>
        public event Action<ChessPiece> Cloned;

        public string DisplayName => _displayName;

        public bool IsAlive => Health.Current > 0f;

        /// <summary>Vrai pendant une charge : la pièce est lancée et ne frappe plus autrement.</summary>
        public bool IsCharging => _action == Action.Charge;

        /// <summary>Ce que la pièce fait, dans le détail. C'est ce que l'ATH met en mots.</summary>
        public Action CurrentAction => _action;

        /// <summary>
        /// Ce qu'elle fait, dit dans les termes communs à tous les ennemis : c'est ce qui donne sa
        /// couleur au corps de la pièce, la même que prendrait l'alien dans la même situation.
        /// </summary>
        public EnemyStance Stance
        {
            get
            {
                switch (_action)
                {
                    case Action.AnnonceFrappe:
                    case Action.AnnonceClonage:
                    case Action.AnnonceTeleportation:
                    case Action.AnnonceCharge:
                        return EnemyStance.Annonce;

                    case Action.Charge:
                        return EnemyStance.Coup;

                    default:
                        return EnemyStance.Traque;
                }
            }
        }


        public IReadOnlyList<ChessAbility> Abilities => _abilities;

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
        /// Majore ses points de vie selon l'effectif de l'équipe, une seule fois.
        ///
        /// Réservée au roi. Les cinq gardes qui le précèdent gardent leurs chiffres : elles se
        /// dédoublent, se téléportent et chargent, et leur nombre est déjà ce qu'elles opposent à
        /// une équipe fournie. Le roi, lui, est seul.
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
        /// Donne une capacité à la pièce. Utilisé par la dame, qui tire au sort le tour qu'elle
        /// emprunte au moment où la salle s'ouvre, et non au montage : deux visites de la même
        /// salle ne doivent pas se ressembler.
        /// </summary>
        public void GrantAbility(ChessAbility ability)
        {
            if (!_abilities.Contains(ability))
            {
                _abilities.Add(ability);
            }
        }

        public void TakeDamage(DamageInfo damage)
        {
            if (!IsAlive)
            {
                return;
            }

            Health.TakeDamage(damage.Amount);

            if (IsAlive)
            {
                return;
            }

            Defeated?.Invoke(this);
            gameObject.SetActive(false);
        }

        private void Awake()
        {
            // Le point d'ancrage est celui où la pièce entre en jeu : c'est autour de lui qu'elle
            // manœuvre, ce qui la garde dans sa salle sans avoir à connaître les murs.
            _anchor = transform.position;
            _telegraph = GetComponent<EnemyTelegraph>();
        }

        private void Update()
        {
            if (!IsAlive)
            {
                return;
            }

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

                case Action.AnnonceClonage:
                    if (Annonce())
                    {
                        TryClone();
                        Begin(Action.Traque, 0f);
                    }

                    break;

                case Action.AnnonceTeleportation:
                    if (Annonce())
                    {
                        TeleportBehindNearest();
                        Begin(Action.Traque, 0f);
                    }

                    break;

                case Action.AnnonceCharge:
                    if (Annonce())
                    {
                        _chargeHasHit = false;
                        Begin(Action.Charge, _chargeSeconds);
                    }

                    break;

                case Action.Charge:
                    Charger();
                    break;
            }

            _telegraph?.SetStance(Stance);
        }

        /// <summary>
        /// Se rapproche, ou arme ce qu'elle s'apprête à faire. Rien ne part d'ici : cette méthode ne
        /// fait qu'annoncer, et le coup tombe une fois l'annonce écoulée.
        /// </summary>
        private void Traquer()
        {
            PlayerHealth cible = FindNearestPlayer();

            if (cible == null)
            {
                return;
            }

            // La capacité passe avant la frappe et à sa propre cadence : sans quoi une pièce
            // collée à sa cible se contenterait de marteler et n'emploierait jamais son tour.
            if (TryAnnounceAbility(cible))
            {
                return;
            }

            if (FlatDistanceTo(cible.transform.position) <= _range)
            {
                Regarder(cible.transform.position);

                if (Time.time >= _nextHitTime)
                {
                    Begin(Action.AnnonceFrappe, _telegraphSeconds);
                }

                // Elle s'arrête une fois à portée : continuer d'avancer la ferait dépasser sa
                // cible, puis revenir, indéfiniment.
                return;
            }

            Avancer(cible.transform.position);
        }

        /// <summary>
        /// Tient l'annonce en cours et dit si elle est terminée. La pièce s'y fige : c'est ce temps
        /// mort qui donne de quoi s'écarter, et qui fait la différence entre un coup et une taxe.
        /// </summary>
        private bool Annonce()
        {
            return Time.time >= _actionEndsAt;
        }

        private void Frapper()
        {
            _nextHitTime = Time.time + _secondsBetweenHits;

            // Qui s'est écarté pendant l'annonce n'est plus là : la portée est réévaluée au moment
            // du coup, jamais à celui où il a été décidé.
            PlayerHealth touche = FindPlayerWithin(_range);
            touche?.TakeDamage(new DamageInfo(_damagePerHit, gameObject, false));

            Begin(Action.Traque, 0f);
        }

        private void Begin(Action action, float duration)
        {
            _action = action;
            _actionEndsAt = Time.time + duration;
        }

        /// <summary>
        /// Marche vers sa cible, sans dépasser son secteur.
        ///
        /// L'ancrage n'est pas un détail de confort : le déplacement se fait au transform, qui ne
        /// teste aucune collision. Sans lui, une pièce lancée à la poursuite d'un joueur
        /// traverserait le mur du fond et irait le chercher dans la salle suivante.
        /// </summary>
        private void Avancer(Vector3 destination)
        {
            Vector3 direction = FlatDirectionTo(destination);

            if (direction == Vector3.zero)
            {
                return;
            }

            float step = _moveSpeed * Time.deltaTime;

            // Un mur devant, et elle n'avance pas : le secteur la retenait dans sa salle, mais
            // rien ne la retenait devant une cloison qu'elle traversait pour aller chercher
            // l'équipe dans la suivante.
            if (ObstacleProbe.IsBlocked(transform, direction, step))
            {
                Regarder(destination);
                return;
            }

            Vector3 candidate = transform.position + direction * step;

            if (FlatDistance(candidate, _anchor) <= _roamRadius)
            {
                transform.position = candidate;
            }

            Regarder(destination);
        }

        private void Regarder(Vector3 destination)
        {
            Vector3 facing = FlatDirectionTo(destination);

            if (facing != Vector3.zero)
            {
                transform.rotation = Quaternion.LookRotation(facing);
            }
        }

        /// <summary>
        /// Choisit le tour que la pièce va jouer et l'annonce. Le tour lui-même ne part pas d'ici :
        /// seule l'annonce commence, et ce qui n'est pas jouable est écarté avant elle — annoncer un
        /// dédoublement qu'on n'a plus le budget de faire serait une annonce mensongère, et une
        /// annonce mensongère apprend à ne plus regarder les annonces.
        /// </summary>
        private bool TryAnnounceAbility(PlayerHealth cible)
        {
            if (_abilities.Count == 0 || Time.time < _nextAbilityTime)
            {
                return false;
            }

            _nextAbilityTime = Time.time + _secondsBetweenAbilities;

            // Le tirage se fait même quand la pièce n'a qu'une capacité : c'est ce qui rend le
            // pion imprévisible, et non simplement lent.
            if (UnityEngine.Random.value > _abilityChance)
            {
                return false;
            }

            ChessAbility ability = _abilities[UnityEngine.Random.Range(0, _abilities.Count)];

            switch (ability)
            {
                case ChessAbility.Clonage:
                    if (_cloneBudget <= 0)
                    {
                        return false;
                    }

                    Begin(Action.AnnonceClonage, _abilityTelegraphSeconds);
                    return true;

                case ChessAbility.Teleportation:
                    Begin(Action.AnnonceTeleportation, _abilityTelegraphSeconds);
                    return true;

                case ChessAbility.Charge:
                    return TryAnnounceCharge(cible);

                default:
                    return false;
            }
        }

        /// <summary>
        /// Se dédouble. Le budget décroît des deux côtés : sans cela, deux pions en feraient
        /// quatre, puis huit, et la salle deviendrait impossible à vider.
        /// </summary>
        private bool TryClone()
        {
            if (_cloneBudget <= 0)
            {
                return false;
            }

            _cloneBudget--;

            Vector3 offset = new Vector3(UnityEngine.Random.Range(-2f, 2f), 0f, UnityEngine.Random.Range(-2f, 2f));
            GameObject copy = Instantiate(gameObject, transform.position + offset, transform.rotation, transform.parent);
            copy.name = $"{gameObject.name} (double)";

            ChessPiece clone = copy.GetComponent<ChessPiece>();

            if (clone == null)
            {
                return false;
            }

            clone._cloneBudget = _cloneBudget;
            Cloned?.Invoke(clone);
            return true;
        }

        /// <summary>
        /// Réapparaît dans le dos du joueur le plus proche. Dans son dos et non à côté : c'est ce
        /// qui oblige l'équipe à se retourner, et donc à perdre de vue le reste de la salle.
        ///
        /// La cible est cherchée maintenant et non à l'annonce : la disparition doit tomber sur qui
        /// est le plus proche quand elle a lieu, sinon s'écarter pendant l'annonce ne servirait
        /// qu'à se faire suivre.
        /// </summary>
        private void TeleportBehindNearest()
        {
            PlayerHealth cible = FindNearestPlayer();

            if (cible == null)
            {
                return;
            }

            Transform target = cible.transform;
            Vector3 behind = target.position - target.forward * _teleportDistance;

            transform.position = new Vector3(behind.x, transform.position.y, behind.z);
            transform.rotation = Quaternion.LookRotation(target.position - transform.position);
        }

        /// <summary>
        /// Annonce une charge et fixe son sens dès maintenant. Fixé à l'annonce et non poursuivi :
        /// une charge qui suivrait sa cible serait inévitable, donc sans intérêt — c'est se déplacer
        /// pendant l'annonce qui la fait manquer.
        /// </summary>
        private bool TryAnnounceCharge(PlayerHealth cible)
        {
            float distance = FlatDistanceTo(cible.transform.position);

            // Inutile de foncer sur quelqu'un qu'on touche déjà, ou qu'on n'atteindra pas.
            if (distance <= _range || distance > _chargeRange)
            {
                return false;
            }

            _chargeDirection = FlatDirectionTo(cible.transform.position);
            Regarder(cible.transform.position);
            Begin(Action.AnnonceCharge, _abilityTelegraphSeconds);
            return true;
        }

        private void Charger()
        {
            float step = _chargeSpeed * Time.deltaTime;

            // Une charge qui rencontre un mur s'y casse : elle s'arrête là, et la pièce reprend
            // sa traque. C'est aussi ce qui récompense l'équipe qui s'écarte au bon moment —
            // sans cela, la charge manquée continuait à travers la salle voisine.
            if (ObstacleProbe.IsBlocked(transform, _chargeDirection, step))
            {
                Begin(Action.Traque, 0f);
                return;
            }

            transform.position += _chargeDirection * step;

            // Une charge ne touche qu'une fois : sans ce garde, elle infligerait ses dégâts à
            // chaque image passée au contact.
            if (!_chargeHasHit)
            {
                PlayerHealth heurte = FindPlayerWithin(_range);

                if (heurte != null)
                {
                    _chargeHasHit = true;
                    heurte.TakeDamage(new DamageInfo(_chargeDamage, gameObject, false));

                    // La projection compte autant que les dégâts : c'est elle qui casse la position
                    // de l'équipe et l'oblige à se replacer.
                    PlayerMovement movement = heurte.GetComponent<PlayerMovement>();
                    movement?.ApplyKnockback(_chargeDirection * _chargeKnockback);
                }
            }

            if (Time.time >= _actionEndsAt)
            {
                Begin(Action.Traque, 0f);
            }
        }

        private Vector3 FlatDirectionTo(Vector3 destination)
        {
            Vector3 delta = destination - transform.position;
            delta.y = 0f;
            return delta.sqrMagnitude <= 0.0001f ? Vector3.zero : delta.normalized;
        }

        private float FlatDistanceTo(Vector3 position)
        {
            return FlatDistance(transform.position, position);
        }

        /// <summary>Distance au sol : la hauteur ne compte pas, le cavalier étant parfois en l'air.</summary>
        private static float FlatDistance(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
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

        /// <summary>Le premier joueur debout à portée, ou aucun s'ils se sont tous écartés.</summary>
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
