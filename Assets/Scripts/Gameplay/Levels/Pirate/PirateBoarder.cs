using Donjon.Core.Combat;
using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Un pirate monté à bord : il traverse le pont et frappe qui s'y trouve.
    ///
    /// C'est le seul ennemi du niveau qu'on affronte à l'arme plutôt qu'au canon, et c'est là son
    /// intérêt : tant qu'il n'y avait que des chaloupes, la traversée se jouait entièrement à
    /// distance et l'équipe n'avait aucune raison de descendre du poste où elle était. Un abordage
    /// oblige à lâcher la barre ou le canon, et c'est ce qui coûte.
    ///
    /// Il n'est pas rattaché au navire mais emporté par lui, comme les joueurs : accroché à la
    /// coque, il aurait hérité de son échelle et se serait retrouvé étiré au format du bateau.
    ///
    /// Il naissait déjà de l'hôte, mais il faisait encore sa conduite sur chaque machine, et c'est
    /// la dette que ce niveau referme. La pose répliquée imposait bien celle de l'hôte, si bien que
    /// les deux joueurs le voyaient au même endroit ; mais la copie d'un client choisissait sa
    /// propre cible et portait ses propres coups, si bien qu'un même pirate frappait deux joueurs
    /// différents en même temps — l'un chez l'un, l'autre chez l'autre. Il ne mène donc plus rien
    /// là où on ne le simule pas : il ne lui reste qu'à porter sa posture à l'écran, celle-là même
    /// qui annonce le coup qui vient.
    ///
    /// Il n'est plus une ligne droite. Il aborde de biais, s'écarte de ses semblables et longe ce
    /// qu'il ne peut pas traverser (<c>EnemyNavigator</c>) ; entamé, il décroche et détale, puis
    /// revient (<c>EnemyMorale</c>, posé sur le pirate, le brigand et le spadassin, pas sur le
    /// spectre qui tombe au premier coup). Tout cela reste décidé chez le seul qui le simule, et ne
    /// voyage que sous les deux formes qui voyagent déjà : sa pose, et sa posture.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class PirateBoarder : MonoBehaviour, ISimulatedBrain
    {
        /// <summary>Ce que le pirate est en train de faire.</summary>
        public enum Action
        {
            Traque,
            AnnonceFrappe,

            /// <summary>
            /// Il décroche. Ajoutée à la fin : ces rangs voyagent tels quels sur le fil, et en
            /// glisser un ferait lire une annonce de coup là où l'autre machine a écrit une fuite.
            /// </summary>
            Fuite
        }

        [Header("Navire")]
        [Tooltip("Le bateau dont il suit le déplacement, pour ne pas être laissé en poupe.")]
        [SerializeField] private ShipController _ship;

        [Tooltip("Ce qu'il vient casser, s'il vient casser quelque chose plutôt que quelqu'un.")]
        [SerializeField] private GameObject _objective;

        [Header("Marche")]
        [SerializeField] private float _moveSpeed = 3f;

        [Tooltip("Largeur du corps, dont il s'écarte des murs. À grandir avec le modèle qui la porte.")]
        [SerializeField] private float _bodyRadius = 0.5f;

        [Tooltip("Distance maximale à laquelle il s'écarte du point où il a rompu le combat.")]
        [SerializeField] private float _fleeLeash = 8f;

        [Header("Coup")]
        [SerializeField] private float _damagePerHit = 9f;
        [SerializeField] private float _secondsBetweenHits = 1.8f;
        [SerializeField] private float _range = 2.2f;

        [Tooltip("Temps pendant lequel il arme son coup, immobile, avant qu'il ne parte.")]
        [SerializeField] private float _telegraphSeconds = 0.45f;

        private EnemyHealth _health;
        private EnemyTelegraph _telegraph;
        private NetworkedEnemy _enemy;
        private EnemyMorale _morale;
        private IDamageable _objectiveHealth;
        private Action _action = Action.Traque;
        private float _actionEndsAt;
        private float _nextHitTime;

        /// <summary>
        /// Le point où il a rompu le combat, dont sa fuite ne s'écarte pas au-delà de sa longe.
        ///
        /// Il n'y a rien pour l'arrêter au bord d'un pont : la coque du navire porte des points de
        /// vie, et la sonde de contournement ignore par principe ce qui en porte — sans quoi une
        /// bête acculée par l'équipe se croirait bloquée de tous les côtés. Un pirate qui fuirait
        /// sans longe sortirait donc du pont et continuerait en l'air au-dessus de la mer, à la
        /// hauteur où il était : sa marche n'a pas de pesanteur, elle conserve son altitude.
        ///
        /// Le point suit le navire, comme lui : ancré à la mer, il aurait laissé le pirate au bout
        /// de sa longe pendant que le pont continuait sans lui.
        /// </summary>
        private Vector3 _fleeOrigin;

        /// <summary>Ce qu'on a annoncé de son geste, pour ne reparler qu'à ses changements.</summary>
        private Action _announcedAction = Action.Traque;

        /// <summary>
        /// Le temps écoulé pour ce pirate depuis son éveil, en pas de simulation. Ses délais s'y
        /// fient plutôt qu'à <c>Time.time</c>, qui ne bouge pas entre deux pas rejoués dans la même
        /// image de rattrapage.
        /// </summary>
        private float _simulatedTime;

        /// <summary>Ce qu'il fait, dans le détail.</summary>
        public Action CurrentAction => _action;

        /// <summary>Ce qu'il fait, dit dans les termes communs à tous les ennemis.</summary>
        public EnemyStance Stance
        {
            get
            {
                switch (_action)
                {
                    case Action.AnnonceFrappe:
                        return EnemyStance.Annonce;
                    case Action.Fuite:
                        return EnemyStance.Fuite;
                    default:
                        return EnemyStance.Traque;
                }
            }
        }

        /// <summary>
        /// Rattache le pirate au navire qu'il vient d'aborder. Appelé par ce qui le débarque :
        /// une chaloupe d'abordage comme un vaisseau fantôme, qui n'ont rien d'autre en commun.
        /// </summary>
        public void Board(ShipController ship)
        {
            _ship = ship;
        }

        /// <summary>
        /// Lui donne un objectif à casser plutôt que des joueurs à poursuivre. Appelée par ce qui
        /// le débarque, quand ce qu'il vient attaquer n'est pas l'équipe.
        /// </summary>
        public void SetObjective(GameObject objective)
        {
            _objective = objective;
            _objectiveHealth = objective == null ? null : objective.GetComponentInParent<IDamageable>();
        }

        /// <summary>Vrai quand il a un objectif encore debout, qu'il préfère à n'importe quel joueur.</summary>
        private bool HasObjective => _objectiveHealth != null && _objectiveHealth.IsAlive;

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            _telegraph = GetComponent<EnemyTelegraph>();
            _enemy = GetComponent<NetworkedEnemy>();
            _morale = GetComponent<EnemyMorale>();
            SetObjective(_objective);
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
            if (_health == null || !_health.IsAlive)
            {
                return;
            }

            // Chez qui ne le simule pas, il n'y a rien à mener : sa marche arrive par la
            // réplication de sa pose, et ce qu'il arme par le canal. Il ne reste qu'à porter cette
            // posture à l'écran — c'est elle qui donne à voir le coup qui vient.
            if (!NetworkedEnemy.Simulates(_enemy))
            {
                _telegraph?.SetStance(Stance);
                return;
            }

            // Le pont file sous ses pieds : sans cet emport, un pirate posé à bord serait laissé
            // sur place par le navire et regarderait sa proie s'éloigner.
            if (_ship != null)
            {
                transform.position += _ship.Velocity * delta;
                _fleeOrigin += _ship.Velocity * delta;
            }

            // Le moral avant le geste : ce qu'il vient d'encaisser décide s'il y a encore un geste
            // à faire. L'ordre inverse l'aurait fait frapper une dernière fois avant de constater
            // qu'il était à bout, ce qui est précisément le coup que la fuite doit lui retirer.
            PeserSesForces(delta);

            switch (_action)
            {
                case Action.Fuite:
                    Fuir(delta);
                    break;

                case Action.AnnonceFrappe:
                    if (_simulatedTime >= _actionEndsAt)
                    {
                        Frapper();
                    }

                    break;

                default:
                    Traquer(delta);
                    break;
            }

            _telegraph?.SetStance(Stance);
            AnnounceActionIfChanged();
            _simulatedTime += delta;
        }

        /// <summary>
        /// Demande à son moral s'il tient encore, et le fait décrocher si ce n'est plus le cas.
        ///
        /// Un pirate sans moral — le spectre du vaisseau fantôme, qui tombe au premier coup — ne
        /// porte pas le composant et traverse cette méthode sans rien changer : il se bat comme
        /// avant, jusqu'au bout.
        ///
        /// Il ne rompt jamais au milieu d'une annonce. Un coup annoncé qui ne part pas est une
        /// annonce mensongère, et une équipe qui en voit deux cesse de regarder les annonces — ce
        /// qui coûterait bien plus cher que la seconde gagnée à le laisser détaler tout de suite.
        /// Il finit son geste, puis part.
        /// </summary>
        private void PeserSesForces(float delta)
        {
            if (_morale == null)
            {
                return;
            }

            if (_morale.Step(delta, _health.Health.Ratio))
            {
                if (_action != Action.AnnonceFrappe && _action != Action.Fuite)
                {
                    _action = Action.Fuite;
                    _fleeOrigin = transform.position;
                }

                return;
            }

            if (_action != Action.Fuite)
            {
                return;
            }

            // Revenu de lui-même. Son délai entre deux coups est remis à zéro : sans cela, il
            // rentrerait au contact en frappant à l'instant même, et la fuite aurait été une
            // manœuvre gratuite plutôt qu'un aveu.
            _action = Action.Traque;
            _nextHitTime = _simulatedTime + _secondsBetweenHits;
        }

        /// <summary>
        /// La fuite : il s'éloigne de ce qui l'a entamé, plus vite qu'il ne marchait, et il ne rend
        /// aucun coup tant qu'il court.
        ///
        /// Trois choses le font se retourner avant la fin de son délai — s'être mis assez loin,
        /// n'avoir plus nulle part où aller, et être au bout de sa longe. Les deux dernières sont
        /// les plus importantes : sur un pont de navire, où il n'y a que quelques pas derrière soi,
        /// un pirate qui s'entêterait à fuir finirait au-dessus de la mer. Acculé, il fait face —
        /// ce qui est aussi la seule façon qu'un joueur puisse le coincer volontairement.
        /// </summary>
        private void Fuir(float delta)
        {
            if (_morale == null)
            {
                _action = Action.Traque;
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
            Vector3 direction = EnemyNavigator.Choose(transform, away, step, _bodyRadius);

            if (direction == Vector3.zero)
            {
                Rallier();
                return;
            }

            Vector3 candidate = transform.position + direction * step;

            if (FlatDistance(candidate, _fleeOrigin) > _fleeLeash)
            {
                Rallier();
                return;
            }

            transform.position = new Vector3(candidate.x, transform.position.y, candidate.z);
            transform.rotation = Quaternion.LookRotation(direction);
        }

        /// <summary>Le fait revenir au combat, et referme son moral sur cette rupture-ci.</summary>
        private void Rallier()
        {
            _morale.Rally();
            _action = Action.Traque;
            _nextHitTime = _simulatedTime + _secondsBetweenHits;
        }

        /// <summary>
        /// Fait savoir ce qu'il arme et s'il décroche, et seulement quand cela change. Sa marche se
        /// lit déjà dans sa pose ; ce qui ne s'en lit pas, c'est le temps mort de l'annonce — et
        /// c'est justement lui qui rend le coup évitable. Un pont dont la moitié de l'équipe ne
        /// verrait pas les bras se lever ne se défendrait qu'à moitié.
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

        private void Traquer(float delta)
        {
            // L'objectif passe avant tout le monde : un brigand qui s'arrêterait au premier joueur
            // croisé ne menacerait plus ce qu'on lui a demandé de casser, et il suffirait de se
            // mettre en travers de son chemin pour le neutraliser.
            Transform cible = HasObjective ? _objective.transform : FindNearestPlayer()?.transform;

            if (cible == null)
            {
                return;
            }

            Vector3 toTarget = cible.position - transform.position;
            toTarget.y = 0f;

            if (toTarget.magnitude <= _range)
            {
                if (toTarget.sqrMagnitude > 0.0001f)
                {
                    transform.rotation = Quaternion.LookRotation(toTarget.normalized);
                }

                if (_simulatedTime >= _nextHitTime)
                {
                    _action = Action.AnnonceFrappe;
                    _actionEndsAt = _simulatedTime + _telegraphSeconds;
                }

                return;
            }

            if (toTarget.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            // Il n'y va plus droit. Cinq brigands qui visaient tous le même joueur arrivaient
            // jusqu'ici par la même ligne et finissaient empilés dans un seul corps : on n'en
            // voyait qu'un, une seule arme les balayait tous, et leur nombre — la seule chose
            // qu'une vague oppose — ne comptait plus. Chacun aborde désormais par son propre
            // côté et s'écarte de ses semblables, si bien qu'ils se présentent en arc.
            //
            // Le biais se referme à l'approche : arrivé au contact, un pirate qui contournerait
            // encore tournerait autour de sa cible sans jamais la frapper.
            Vector3 approach = EnemyNavigator.Approach(transform, cible.position, _range * 2f);

            // Le décor l'arrête, mais ne l'arrête plus net : l'éventail de contournement lui fait
            // longer le mur qu'il rencontre. Sur un pont il n'y en a guère, mais le même pirate
            // sert de brigand au convoi et de spadassin dans l'arène, où l'on voyait des hommes
            // trembler contre l'angle d'une caisse jusqu'à ce qu'on les abatte.
            EnemyNavigator.Advance(transform, approach, _moveSpeed, delta, _bodyRadius);
        }

        private void Frapper()
        {
            _action = Action.Traque;
            _nextHitTime = _simulatedTime + _secondsBetweenHits;

            // Un objectif ne s'écarte pas : s'il est encore à portée, le coup porte sur lui.
            if (HasObjective && FlatDistanceTo(_objective.transform.position) <= _range)
            {
                _objectiveHealth.TakeDamage(new DamageInfo(_damagePerHit, gameObject, false));
                return;
            }

            // Qui s'est écarté pendant l'annonce n'est plus là : la portée est réévaluée au moment
            // du coup, jamais à celui où il a été décidé.
            PlayerHealth touche = FindPlayerWithin(_range);
            touche?.TakeDamage(new DamageInfo(_damagePerHit, gameObject, false));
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

        private float FlatDistanceTo(Vector3 position)
        {
            return FlatDistance(transform.position, position);
        }

        /// <summary>Distance au sol : la hauteur ne compte pas, un pont n'étant pas toujours plat.</summary>
        private static float FlatDistance(Vector3 from, Vector3 to)
        {
            Vector3 delta = to - from;
            delta.y = 0f;
            return delta.magnitude;
        }
    }
}
