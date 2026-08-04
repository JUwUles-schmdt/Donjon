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

        private HealthPool _health;
        private float _nextHitTime;
        private float _nextAbilityTime;
        private float _chargeEndsAt;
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
        public bool IsCharging => Time.time < _chargeEndsAt;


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

            if (aPortee)
            {
                Regarder(cible.transform.position);

                if (Time.time >= _nextHitTime)
                {
                    _nextHitTime = Time.time + _secondsBetweenHits;
                    cible.TakeDamage(new DamageInfo(_damagePerHit, gameObject, false));
                }

                // Elle s'arrête une fois à portée : continuer d'avancer la ferait dépasser sa
                // cible, puis revenir, indéfiniment.
                return;
            }

            Avancer(cible.transform.position);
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

            Vector3 candidate = transform.position + direction * (_moveSpeed * Time.deltaTime);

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
