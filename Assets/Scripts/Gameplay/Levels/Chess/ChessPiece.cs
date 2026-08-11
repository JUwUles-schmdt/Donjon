using System;
using System.Collections.Generic;
using Donjon.Core.Combat;
using Donjon.Core.Net;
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
    ///
    /// En partie, une seule machine joue tout cela. Le tirage qui décide entre frapper et jouer son
    /// tour est ce qui rendrait la divergence irrattrapable : deux machines qui le feraient chacune
    /// verraient l'une un pion se dédoubler et l'autre le même pion charger, et rien, ensuite, ne
    /// pourrait les remettre d'accord. L'hôte décide donc seul, sa pose voyage par la réplication
    /// de sa transformation, et ce qui change par sauts — ses points de vie, ce qu'elle arme, sa
    /// chute — part par le canal. Ailleurs, elle ne fait que rejouer ce qu'on lui annonce.
    /// </summary>
    public class ChessPiece : MonoBehaviour, IDamageable, ISimulatedBrain
    {
        /// <summary>Ce par quoi les points de vie sont multipliés pour tenir dans deux octets.</summary>
        private const float HealthScale = 10f;

        /// <summary>Ce que la pièce est en train de faire. L'ATH s'en sert pour l'annoncer.</summary>
        public enum Action
        {
            Traque,
            AnnonceFrappe,
            AnnonceClonage,
            AnnonceTeleportation,
            AnnonceCharge,
            Charge,

            /// <summary>
            /// Elle rompt et se dérobe. Ajoutée à la fin : ces rangs voyagent tels quels sur le
            /// fil, et en glisser un ferait lire une charge là où l'autre machine a écrit une fuite.
            /// </summary>
            Fuite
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

        [Tooltip("Le prefab dont naît le double. Sans lui, la pièce se recopie elle-même, comme hors ligne.")]
        [SerializeField] private GameObject _clonePrefab;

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

        /// <summary>
        /// Largeur de la pièce, dont elle s'écarte des murs. Une constante et non un réglage : les
        /// six pièces sont la même capsule à leur couleur près, et un chiffre par pièce n'aurait
        /// donné que six occasions de les régler différemment sans raison.
        /// </summary>
        private const float BodyRadius = 0.5f;

        private HealthPool _health;
        private EnemyTelegraph _telegraph;
        private NetworkedEnemy _enemy;
        private EnemyMorale _morale;
        private bool _isScaled;
        private bool _isDefeated;

        /// <summary>
        /// Vrai pour un double né en jeu, et seulement chez celui qui l'a fait naître. Ailleurs, le
        /// double est reçu comme n'importe quel objet du simulateur, et ce n'est pas à lui de
        /// décider quand il cesse d'exister.
        /// </summary>
        private bool _isSpawned;
        private float _nextHitTime;
        private float _nextAbilityTime;
        private Action _action = Action.Traque;
        private float _actionEndsAt;
        private Vector3 _chargeDirection;
        private bool _chargeHasHit;

        /// <summary>Ce qu'on a annoncé de sa posture, pour ne reparler qu'à ses changements.</summary>
        private Action _announcedAction = Action.Traque;

        private Vector3 _anchor;

        /// <summary>
        /// Le temps écoulé pour cette pièce depuis son éveil, en pas de simulation. Ses délais s'y
        /// fient plutôt qu'à <c>Time.time</c>, qui ne bouge pas entre deux pas rejoués dans la même
        /// image de rattrapage — un délai qui s'y fierait tournerait à la mauvaise cadence.
        /// </summary>
        private float _simulatedTime;

        /// <summary>Émis quand la pièce tombe.</summary>
        public event Action<ChessPiece> Defeated;

        /// <summary>
        /// Émis quand la pièce s'est dédoublée, avec le double. La salle s'en sert pour suivre
        /// tout ce qu'il lui reste à abattre : un pion tué pendant que son clone vit encore
        /// n'ouvre aucune porte.
        /// </summary>
        public event Action<ChessPiece> Cloned;

        public string DisplayName => _displayName;

        public bool IsAlive => !_isDefeated && Health.Current > 0f;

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

                    case Action.Fuite:
                        return EnemyStance.Fuite;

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
            // Un client ne retranche rien, pas même sur la pièce qu'il vient de frapper : son coup
            // est porté chez l'hôte par le même geste que le sien, et ce qu'il en reste lui
            // reviendra annoncé. Retrancher ici ferait descendre la barre deux fois.
            if (!NetworkedEnemy.Simulates(_enemy) || !IsAlive)
            {
                return;
            }

            Health.TakeDamage(damage.Amount);
            AnnounceHealth();

            if (IsAlive)
            {
                return;
            }

            AnnounceDefeat();
            ApplyDefeat();
        }

        private void Awake()
        {
            // Le point d'ancrage est celui où la pièce entre en jeu : c'est autour de lui qu'elle
            // manœuvre, ce qui la garde dans sa salle sans avoir à connaître les murs.
            _anchor = transform.position;
            _telegraph = GetComponent<EnemyTelegraph>();
            _enemy = GetComponent<NetworkedEnemy>();
            _morale = GetComponent<EnemyMorale>();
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
        /// Le pas de la conduite, joué par <see cref="Donjon.Core.Net.SimulationPump"/> — au tick
        /// réseau en partie, à l'image hors ligne.
        /// </summary>
        public void Simulate(float delta)
        {
            if (!IsAlive)
            {
                return;
            }

            // Chez qui ne la simule pas, il n'y a rien à jouer : sa marche arrive par la
            // réplication de sa transformation, sa posture par le canal, et la seule chose qui
            // reste à faire est de porter cette posture à l'écran.
            if (!NetworkedEnemy.Simulates(_enemy))
            {
                _telegraph?.SetStance(Stance);
                return;
            }

            // Le moral avant le geste : ce qu'elle vient d'encaisser décide s'il y a encore un geste
            // à faire. L'ordre inverse l'aurait laissée porter un dernier coup avant de constater
            // qu'elle était à bout, ce qui est précisément le coup que la rupture doit lui retirer.
            PeserSesForces(delta);

            switch (_action)
            {
                case Action.Traque:
                    Traquer(delta);
                    break;

                case Action.Fuite:
                    Fuir(delta);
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
                    Charger(delta);
                    break;
            }

            _telegraph?.SetStance(Stance);
            AnnounceActionIfChanged();
            _simulatedTime += delta;
        }

        /// <summary>
        /// Les points de vie tels que l'hôte les tient, annoncés à chaque coup encaissé et non à
        /// chaque image : une barre de vie ne bouge que quand on la frappe.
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

        /// <summary>
        /// Ce que la pièce arme, annoncé à ses changements. C'est le seul de ses états que sa pose
        /// ne trahisse pas, et c'est celui qui compte le plus : une pièce qui se fige une demi-
        /// seconde avant de frapper ne veut rien dire si l'un des deux joueurs ne voit pas la
        /// couleur que ce temps mort lui donne.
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

            switch (reader.ReadByte())
            {
                case NetworkedEnemy.AspectPointsDeVie:
                    float current = reader.ReadQuantized(HealthScale);
                    float max = reader.ReadQuantized(HealthScale);

                    if (reader.IsIntact)
                    {
                        // La réserve est refaite plutôt que corrigée : c'est la valeur de l'hôte qui
                        // a raison, et un client qui rattraperait l'écart par soustraction
                        // accumulerait ses erreurs.
                        _health = new HealthPool(max);
                        _health.TakeDamage(max - current);
                    }

                    break;

                case NetworkedEnemy.AspectConduite:
                    byte action = reader.ReadByte();

                    if (reader.IsIntact)
                    {
                        _action = (Action)action;
                    }

                    break;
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
        /// La chute, jouée de la même façon partout : celle qui l'a décidée et celles qui
        /// l'apprennent passent par ici, si bien qu'il n'y a qu'une version de ce qui arrive à une
        /// pièce abattue.
        ///
        /// Un double né en jeu est en outre repris chez celui qui l'a fait naître : l'extinction
        /// suffit à le faire disparaître de tous les écrans, mais elle le laisserait à la charge du
        /// simulateur jusqu'à la fin du niveau. Une garde posée au montage, elle, s'éteint et rien
        /// de plus — sa salle doit pouvoir se rejouer.
        /// </summary>
        private void ApplyDefeat()
        {
            _isDefeated = true;
            Defeated?.Invoke(this);
            gameObject.SetActive(false);

            if (_isSpawned)
            {
                NetSpawner.Despawn(gameObject);
            }
        }

        /// <summary>
        /// Se rapproche, ou arme ce qu'elle s'apprête à faire. Rien ne part d'ici : cette méthode ne
        /// fait qu'annoncer, et le coup tombe une fois l'annonce écoulée.
        /// </summary>
        private void Traquer(float delta)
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

                if (_simulatedTime >= _nextHitTime)
                {
                    Begin(Action.AnnonceFrappe, _telegraphSeconds);
                }

                // Elle s'arrête une fois à portée : continuer d'avancer la ferait dépasser sa
                // cible, puis revenir, indéfiniment.
                return;
            }

            Avancer(cible.transform.position, delta);
        }

        /// <summary>
        /// Demande à son moral si elle tient encore, et la fait rompre si ce n'est plus le cas.
        ///
        /// Une pièce sans moral — cinq des six — traverse cette méthode sans rien changer. Seul le
        /// pion rompt : c'est la pièce qu'on sacrifie, et la seule qu'on puisse imaginer céder. Le
        /// roi qui détalerait devant l'équipe ne serait plus le roi, et une tour ne recule pas.
        ///
        /// Elle ne rompt jamais au milieu d'une annonce ni d'une charge. Un tour annoncé qui ne
        /// vient pas est un mensonge, et la salle entière repose sur le fait qu'une annonce dit
        /// vrai — c'est la seule chose qu'elle laisse apprendre.
        /// </summary>
        private void PeserSesForces(float delta)
        {
            if (_morale == null)
            {
                return;
            }

            if (_morale.Step(delta, Health.Ratio))
            {
                if (_action == Action.Traque)
                {
                    Begin(Action.Fuite, 0f);
                }

                return;
            }

            if (_action == Action.Fuite)
            {
                Rallier();
            }
        }

        /// <summary>
        /// La fuite : elle se dérobe, plus vite qu'elle n'avançait, et ne rend aucun coup tant
        /// qu'elle court.
        ///
        /// Elle ne quitte pas son secteur pour autant. Une pièce qui fuirait à travers la cloison
        /// irait mourir dans la salle suivante, que l'équipe n'a pas encore ouverte, et la porte de
        /// celle-ci ne s'ouvrirait jamais — la salle compte ce qu'il lui reste à abattre. Acculée au
        /// bord de son secteur comme contre un mur, elle fait donc face : c'est aussi ce qui permet
        /// à l'équipe de la coincer volontairement plutôt que de lui courir après.
        /// </summary>
        private void Fuir(float delta)
        {
            if (_morale == null)
            {
                Begin(Action.Traque, 0f);
                return;
            }

            PlayerHealth menace = FindNearestPlayer();

            if (menace == null || FlatDistanceTo(menace.transform.position) >= _morale.SafeDistance)
            {
                Rallier();
                return;
            }

            float step = _moveSpeed * _morale.FleeSpeedFactor * delta;
            Vector3 away = transform.position - menace.transform.position;
            Vector3 direction = EnemyNavigator.Choose(transform, away, step, BodyRadius);

            if (direction == Vector3.zero)
            {
                Rallier();
                return;
            }

            Vector3 candidate = transform.position + direction * step;

            if (FlatDistance(candidate, _anchor) > _roamRadius)
            {
                Rallier();
                return;
            }

            transform.position = candidate;
            transform.rotation = Quaternion.LookRotation(direction);
        }

        /// <summary>La ramène au combat, et referme son moral sur cette rupture-ci.</summary>
        private void Rallier()
        {
            _morale.Rally();
            Begin(Action.Traque, 0f);

            // Revenue, elle ne frappe pas à l'instant même : sans ce délai, se dérober aurait été
            // une manœuvre gratuite plutôt qu'un aveu.
            _nextHitTime = _simulatedTime + _secondsBetweenHits;
        }

        /// <summary>
        /// Tient l'annonce en cours et dit si elle est terminée. La pièce s'y fige : c'est ce temps
        /// mort qui donne de quoi s'écarter, et qui fait la différence entre un coup et une taxe.
        /// </summary>
        private bool Annonce()
        {
            return _simulatedTime >= _actionEndsAt;
        }

        private void Frapper()
        {
            _nextHitTime = _simulatedTime + _secondsBetweenHits;

            // Qui s'est écarté pendant l'annonce n'est plus là : la portée est réévaluée au moment
            // du coup, jamais à celui où il a été décidé.
            PlayerHealth touche = FindPlayerWithin(_range);
            touche?.TakeDamage(new DamageInfo(_damagePerHit, gameObject, false));

            Begin(Action.Traque, 0f);
        }

        private void Begin(Action action, float duration)
        {
            _action = action;
            _actionEndsAt = _simulatedTime + duration;
        }

        /// <summary>
        /// Marche vers sa cible, sans dépasser son secteur.
        ///
        /// L'ancrage n'est pas un détail de confort : le déplacement se fait au transform, qui ne
        /// teste aucune collision. Sans lui, une pièce lancée à la poursuite d'un joueur
        /// traverserait le mur du fond et irait le chercher dans la salle suivante.
        /// </summary>
        private void Avancer(Vector3 destination, float delta)
        {
            if (FlatDirectionTo(destination) == Vector3.zero)
            {
                return;
            }

            float step = _moveSpeed * delta;

            // Elle n'y va plus droit. Une salle de six pièces qui convergeaient toutes vers le même
            // joueur par la même ligne les amenait empilées dans un seul corps, qu'une seule arme
            // balayait : leur nombre, qui est tout ce qu'une salle oppose, ne comptait plus. Chacune
            // aborde désormais de son côté et s'écarte de ses semblables, et le mur qu'elle
            // rencontre se longe au lieu de l'arrêter net.
            Vector3 approach = EnemyNavigator.Approach(transform, destination, _range * 2f);
            Vector3 direction = EnemyNavigator.Choose(transform, approach, step, BodyRadius);

            if (direction == Vector3.zero)
            {
                // Rien d'ouvert, pas même de biais : le secteur la retenait dans sa salle, mais
                // rien ne la retenait devant une cloison qu'elle traversait pour aller chercher
                // l'équipe dans la suivante.
                Regarder(destination);
                return;
            }

            Vector3 candidate = transform.position + direction * step;

            if (FlatDistance(candidate, _anchor) > _roamRadius)
            {
                Regarder(destination);
                return;
            }

            transform.position = candidate;
            transform.rotation = Quaternion.LookRotation(direction);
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
            if (_abilities.Count == 0 || _simulatedTime < _nextAbilityTime)
            {
                return false;
            }

            _nextAbilityTime = _simulatedTime + _secondsBetweenAbilities;

            // Le tirage se fait même quand la pièce n'a qu'une capacité : c'est ce qui rend le
            // pion imprévisible, et non simplement lent.
            //
            // Il puise dans la suite de la partie, et pas ailleurs : c'est là que vit tout le
            // hasard du jeu depuis ce chantier. Que cette suite n'avance ici que chez l'hôte est
            // sans conséquence — plus rien de commun n'en est tiré une fois le niveau lancé, et ce
            // qui sort de ce tirage-ci repart annoncé.
            if (!SessionRandom.Level.Chance(_abilityChance))
            {
                return false;
            }

            ChessAbility ability = SessionRandom.Level.Pick(_abilities);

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
        ///
        /// Le double naît d'un prefab et non d'une copie de la pièce elle-même, et c'est ce qui
        /// permet à l'hôte de le faire naître pour toute la table : le simulateur ne sait recopier
        /// que ce qu'on lui a déclaré, jamais un objet posé dans une scène. Sans prefab — scène
        /// ouverte seule dans l'éditeur, montage qu'on n'a pas relancé — la pièce se recopie comme
        /// avant, et le niveau reste jouable.
        /// </summary>
        private bool TryClone()
        {
            if (_cloneBudget <= 0)
            {
                return false;
            }

            _cloneBudget--;

            Vector3 offset = new Vector3(
                SessionRandom.Level.Range(-2f, 2f),
                0f,
                SessionRandom.Level.Range(-2f, 2f));

            GameObject copy = _clonePrefab != null
                ? NetSpawner.Spawn(_clonePrefab, transform.position + offset, transform.rotation)
                : Instantiate(gameObject, transform.position + offset, transform.rotation, transform.parent);

            if (copy == null)
            {
                return false;
            }

            copy.name = $"{gameObject.name} (double)";

            ChessPiece clone = copy.GetComponent<ChessPiece>();

            if (clone == null)
            {
                return false;
            }

            clone._isSpawned = _clonePrefab != null;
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

        private void Charger(float delta)
        {
            float step = _chargeSpeed * delta;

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

            if (_simulatedTime >= _actionEndsAt)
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
