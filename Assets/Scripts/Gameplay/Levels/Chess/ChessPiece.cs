using System;
using System.Collections.Generic;
using Donjon.Core.Combat;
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
    /// </summary>
    public class ChessPiece : MonoBehaviour, IDamageable
    {
        [Header("Identité")]
        [SerializeField] private string _displayName = "Pièce";

        [Header("Résistance")]
        [SerializeField] private float _maxHealth = 60f;

        [Header("Riposte")]
        [SerializeField] private float _damagePerHit = 12f;
        [SerializeField] private float _secondsBetweenHits = 2f;
        [SerializeField] private float _range = 3f;

        [Header("Déplacement")]
        [SerializeField] private ChessMoveStyle _moveStyle = ChessMoveStyle.Pion;

        [Tooltip("Côté d'une case, en unités.")]
        [SerializeField] private float _cellSize = 2f;

        [Tooltip("Nombre de cases parcourues d'un trait par les pièces qui glissent.")]
        [SerializeField] private int _slideCells = 4;

        [Tooltip("Temps d'immobilité entre deux coups joués. C'est le rythme du niveau.")]
        [SerializeField] private float _secondsBetweenSteps = 1.1f;

        [Tooltip("Durée du glissement vers la case visée.")]
        [SerializeField] private float _stepSeconds = 0.35f;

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

        private static readonly Vector2Int[] s_orthogonal =
        {
            new Vector2Int(1, 0), new Vector2Int(-1, 0), new Vector2Int(0, 1), new Vector2Int(0, -1)
        };

        private static readonly Vector2Int[] s_diagonal =
        {
            new Vector2Int(1, 1), new Vector2Int(1, -1), new Vector2Int(-1, 1), new Vector2Int(-1, -1)
        };

        private static readonly Vector2Int[] s_knight =
        {
            new Vector2Int(1, 2), new Vector2Int(2, 1), new Vector2Int(-1, 2), new Vector2Int(-2, 1),
            new Vector2Int(1, -2), new Vector2Int(2, -1), new Vector2Int(-1, -2), new Vector2Int(-2, -1)
        };

        private HealthPool _health;
        private float _nextHitTime;
        private float _nextAbilityTime;
        private float _chargeEndsAt;
        private Vector3 _chargeDirection;
        private bool _chargeHasHit;

        private Vector3 _anchor;
        private float _nextStepTime;
        private Vector3 _stepFrom;
        private Vector3 _stepTo;
        private float _stepEndsAt;
        private float _stepArc;
        private bool _isStepping;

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
        public bool IsCharging => Time.time < _chargeEndsAt;

        /// <summary>Vrai pendant qu'elle rejoint la case qu'elle vient de jouer.</summary>
        public bool IsStepping => _isStepping;

        public ChessMoveStyle MoveStyle => _moveStyle;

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
        }

        private void Update()
        {
            if (!IsAlive)
            {
                return;
            }

            if (IsCharging)
            {
                Charger();
                return;
            }

            if (IsStepping)
            {
                Glisser();
                return;
            }

            PlayerHealth cible = FindNearestPlayer();

            if (cible == null)
            {
                return;
            }

            // La capacité passe avant la frappe et à sa propre cadence : sans quoi une pièce
            // collée à sa cible se contenterait de marteler et n'emploierait jamais son tour.
            if (TryUseAbility(cible))
            {
                return;
            }

            bool aPortee = FlatDistanceTo(cible.transform.position) <= _range;

            if (aPortee && Time.time >= _nextHitTime)
            {
                _nextHitTime = Time.time + _secondsBetweenHits;
                cible.TakeDamage(new DamageInfo(_damagePerHit, gameObject, false));
                return;
            }

            // On ne joue un coup que si l'on n'atteint pas déjà sa cible : une pièce à portée qui
            // continuerait d'avancer la dépasserait, puis reviendrait, indéfiniment.
            if (!aPortee && Time.time >= _nextStepTime)
            {
                Jouer(cible.transform.position);
            }
        }

        /// <summary>
        /// Joue un coup : parmi les cases que sa nature autorise, la pièce prend celle qui la
        /// rapproche le plus de sa cible.
        ///
        /// Se déplacer par cases et non en marchant droit est ce qui fait le niveau : une tour
        /// n'approche que par les lignes, un fou que par les diagonales, et l'équipe peut se
        /// placer là où la pièce ne peut pas aller.
        /// </summary>
        private void Jouer(Vector3 destination)
        {
            Vector3 best = transform.position;
            float bestDistance = FlatDistance(best, destination);
            bool found = false;

            foreach (Vector2Int move in LegalMoves())
            {
                Vector3 candidate = transform.position + new Vector3(move.x, 0f, move.y) * _cellSize;

                // Hors de son secteur, une pièce finirait dans un mur ou dans la salle voisine :
                // les murs ne l'arrêtent pas, c'est son ancrage qui la retient.
                if (FlatDistance(candidate, _anchor) > _roamRadius)
                {
                    continue;
                }

                float distance = FlatDistance(candidate, destination);

                if (distance < bestDistance)
                {
                    bestDistance = distance;
                    best = candidate;
                    found = true;
                }
            }

            _nextStepTime = Time.time + _secondsBetweenSteps + _stepSeconds;

            if (!found)
            {
                return;
            }

            _stepFrom = transform.position;
            _stepTo = best;
            _stepEndsAt = Time.time + _stepSeconds;
            _isStepping = true;

            // Seul le cavalier saute : c'est la pièce qui passe par-dessus, et l'arc le dit sans
            // qu'aucun texte ait à l'expliquer.
            _stepArc = _moveStyle == ChessMoveStyle.Cavalier ? _cellSize : 0f;

            Vector3 facing = best - _stepFrom;
            facing.y = 0f;

            if (facing.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(facing);
            }
        }

        /// <summary>Les déplacements que la nature de la pièce autorise, en cases.</summary>
        private IEnumerable<Vector2Int> LegalMoves()
        {
            switch (_moveStyle)
            {
                case ChessMoveStyle.Pion:
                    return s_orthogonal;

                case ChessMoveStyle.Roi:
                    return Concat(s_orthogonal, s_diagonal);

                case ChessMoveStyle.Cavalier:
                    return s_knight;

                case ChessMoveStyle.Tour:
                    return Slide(s_orthogonal);

                case ChessMoveStyle.Fou:
                    return Slide(s_diagonal);

                default:
                    return Slide(Concat(s_orthogonal, s_diagonal));
            }
        }

        /// <summary>Étire des directions sur plusieurs cases, ce qui distingue une tour d'un roi.</summary>
        private IEnumerable<Vector2Int> Slide(IEnumerable<Vector2Int> directions)
        {
            foreach (Vector2Int direction in directions)
            {
                for (int distance = 1; distance <= _slideCells; distance++)
                {
                    yield return direction * distance;
                }
            }
        }

        private static IEnumerable<Vector2Int> Concat(Vector2Int[] first, Vector2Int[] second)
        {
            foreach (Vector2Int value in first)
            {
                yield return value;
            }

            foreach (Vector2Int value in second)
            {
                yield return value;
            }
        }

        private void Glisser()
        {
            // Posée exactement sur sa case à l'arrivée : interrompre le glissement là où la
            // dernière image l'a laissée ferait dériver la pièce hors de la grille, un peu plus
            // à chaque coup joué.
            if (Time.time >= _stepEndsAt)
            {
                transform.position = _stepTo;
                _isStepping = false;
                return;
            }

            float progress = 1f - Mathf.Clamp01((_stepEndsAt - Time.time) / Mathf.Max(0.0001f, _stepSeconds));

            Vector3 flat = Vector3.Lerp(_stepFrom, _stepTo, progress);
            float arc = _stepArc * 4f * progress * (1f - progress);
            transform.position = new Vector3(flat.x, flat.y + arc, flat.z);
        }

        private bool TryUseAbility(PlayerHealth cible)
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
                    return TryClone();
                case ChessAbility.Teleportation:
                    return TryTeleportBehind(cible);
                case ChessAbility.Charge:
                    return TryStartCharge(cible);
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
        /// Réapparaît dans le dos de la cible. Dans son dos et non à côté : c'est ce qui oblige
        /// l'équipe à se retourner, et donc à perdre de vue le reste de la salle.
        /// </summary>
        private bool TryTeleportBehind(PlayerHealth cible)
        {
            Transform target = cible.transform;
            Vector3 behind = target.position - target.forward * _teleportDistance;

            transform.position = new Vector3(behind.x, transform.position.y, behind.z);
            transform.rotation = Quaternion.LookRotation(target.position - transform.position);
            return true;
        }

        private bool TryStartCharge(PlayerHealth cible)
        {
            float distance = FlatDistanceTo(cible.transform.position);

            // Inutile de foncer sur quelqu'un qu'on touche déjà, ou qu'on n'atteindra pas.
            if (distance <= _range || distance > _chargeRange)
            {
                return false;
            }

            _chargeDirection = FlatDirectionTo(cible.transform.position);
            _chargeHasHit = false;
            _chargeEndsAt = Time.time + _chargeSeconds;
            return true;
        }

        private void Charger()
        {
            transform.position += _chargeDirection * (_chargeSpeed * Time.deltaTime);

            if (_chargeHasHit)
            {
                return;
            }

            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player == null || player.IsDowned || FlatDistanceTo(player.transform.position) > _range)
                {
                    continue;
                }

                _chargeHasHit = true;
                player.TakeDamage(new DamageInfo(_chargeDamage, gameObject, false));

                // La projection compte autant que les dégâts : c'est elle qui casse la position
                // de l'équipe et l'oblige à se replacer.
                PlayerMovement movement = player.GetComponent<PlayerMovement>();
                movement?.ApplyKnockback(_chargeDirection * _chargeKnockback);
                return;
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
    }
}
