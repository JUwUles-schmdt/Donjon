using System.Collections.Generic;
using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Le vaisseau fantôme : il se range bord à bord et déverse son équipage sur le pont.
    ///
    /// C'est le gardien qui se combat des deux mains à la fois. Ses spectres tombent au premier
    /// coup — aucun n'est un adversaire — mais ils arrivent plus vite qu'on ne les abat, et la seule
    /// façon d'en finir est de couler le vaisseau qui les envoie. Le canon est occupé à cela pendant
    /// que le reste de l'équipe tient le pont : c'est le gardien qui punit une équipe où tout le
    /// monde fait la même chose.
    ///
    /// Il ne déverse jamais au-delà d'un certain nombre de spectres à bord. Sans ce plafond, une
    /// équipe qui tarde à le couler finirait par ne plus pouvoir bouger, ce qui n'est plus une
    /// difficulté mais une sanction.
    ///
    /// Ce plafond est aussi ce qui exige qu'une seule machine déverse. Deux vaisseaux qui
    /// comptaient chacun les leurs en auraient posé deux fois plus qu'il n'en faut, et le pont
    /// serait devenu infranchissable pour une raison qui n'a jamais été une règle du jeu.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class GhostShipBoss : PirateBoss, ISimulatedBrain
    {
        [Tooltip("Le spectre à déverser, né de l'hôte. C'est un prefab du réseau.")]
        [SerializeField] private GameObject _boarderTemplate;

        [Header("Approche")]
        [Tooltip("Distance à laquelle il se range le long du navire.")]
        [SerializeField] private float _standoff = 9f;

        [SerializeField] private float _speed = 16f;

        [Header("Équipage")]
        /// <summary>
        /// Ils arrivaient par trois toutes les quatre secondes. Trois spectres qui paraissent
        /// ensemble ne se combattent pas, ils se subissent : on en tue un, les deux autres sont déjà
        /// au contact, et il n'y a rien à décider — seulement à balayer. Un seul, très souvent, pose
        /// la question inverse : celui-là, on le prend maintenant ou on recule d'un pas ? Le débit
        /// est le même, la lecture est entièrement différente.
        /// </summary>
        [Tooltip("Temps entre deux spectres. Court : c'est un filet continu, pas des bordées.")]
        [SerializeField] private float _secondsBetweenWaves = 1.1f;

        [Tooltip("Nombre de spectres déversés à la fois. Un : ils arrivent à la file.")]
        [SerializeField] private int _perWave = 1;

        [Tooltip("Nombre de spectres présents au-delà duquel il cesse d'en envoyer.")]
        [SerializeField] private int _maxAlive = 8;

        [Tooltip("Hauteur à laquelle les spectres sont déposés, depuis la ligne de flottaison.")]
        [SerializeField] private float _deckHeight = 2.2f;

        private readonly List<GameObject> _spawned = new List<GameObject>();
        private EnemyHealth _health;
        private EnemyTelegraph _telegraph;
        private NetworkedEnemy _enemy;
        private float _nextWaveTime;

        /// <summary>La posture annoncée, pour ne reparler qu'à ses changements.</summary>
        private EnemyStance _announcedStance = EnemyStance.Traque;

        /// <summary>
        /// Le temps écoulé pour ce vaisseau depuis le début du combat, en pas de simulation. Ses
        /// délais s'y fient plutôt qu'à <c>Time.time</c>, qui ne bouge pas entre deux pas rejoués
        /// dans la même image de rattrapage.
        /// </summary>
        private float _simulatedTime;

        public override string DisplayName => "LE VAISSEAU FANTÔME";

        /// <summary>
        /// Combien de spectres tiennent le pont en ce moment.
        ///
        /// Recompté à la demande plutôt que tenu à jour : un spectre abattu est repris par le
        /// simulateur, et une entrée morte est plus sûre qu'un compteur qu'il faudrait décrémenter
        /// au bon moment sur chacune des machines.
        ///
        /// <b>Ce compte n'est juste que là où le vaisseau est simulé.</b> Ailleurs, la liste est
        /// vide — c'est l'hôte qui déverse, et lui seul retient ce qu'il a fait naître. L'ATH ne
        /// s'en sert donc pas : elle compte les créatures présentes dans la scène, que les deux
        /// machines voient à l'identique. Voir <c>PirateBossHud</c>.
        /// </summary>
        public int SpectresAlive
        {
            get
            {
                int alive = 0;

                foreach (GameObject spectre in _spawned)
                {
                    if (spectre != null && spectre.activeInHierarchy)
                    {
                        alive++;
                    }
                }

                return alive;
            }
        }

        /// <summary>
        /// Ce qu'il fait, dit dans les termes communs à tous les ennemis. Là où il n'est pas simulé,
        /// c'est ce qu'on lui a annoncé : son compte à rebours n'y tourne pas, et le lire donnerait
        /// un vaisseau perpétuellement sur le point de déverser.
        /// </summary>
        public EnemyStance Stance
        {
            get
            {
                if (!NetworkedEnemy.Simulates(_enemy))
                {
                    return _announcedStance;
                }

                return _simulatedTime >= _nextWaveTime - 0.6f ? EnemyStance.Annonce : EnemyStance.Traque;
            }
        }

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            _telegraph = GetComponent<EnemyTelegraph>();
            _enemy = GetComponent<NetworkedEnemy>();
        }

        private void OnEnable()
        {
            NetMessageRelay.Listen(NetMessageKind.EtatEnnemi, OnStateReceived);
        }

        private void OnDisable()
        {
            NetMessageRelay.Forget(NetMessageKind.EtatEnnemi, OnStateReceived);
        }

        protected override void OnFightBegan()
        {
            if (_health != null)
            {
                _health.Defeated += OnHealthDefeated;
            }

            _nextWaveTime = _simulatedTime + _secondsBetweenWaves;
        }

        private void OnDestroy()
        {
            if (_health != null)
            {
                _health.Defeated -= OnHealthDefeated;
            }
        }

        /// <summary>
        /// Le pas de la conduite, joué par <see cref="Donjon.Core.Net.SimulationPump"/> — au tick
        /// réseau en partie, à l'image hors ligne.
        /// </summary>
        public void Simulate(float delta)
        {
            if (!IsFighting)
            {
                return;
            }

            // Chez qui ne le simule pas, il ne se range ni ne déverse : sa manœuvre arrive par la
            // réplication de sa pose, ses spectres par le simulateur, et sa posture par le canal.
            if (!NetworkedEnemy.Simulates(_enemy))
            {
                _telegraph?.SetStance(Stance);
                return;
            }

            Serrer(delta);

            if (_simulatedTime >= _nextWaveTime)
            {
                _nextWaveTime = _simulatedTime + _secondsBetweenWaves;
                Deverser();
            }

            _telegraph?.SetStance(Stance);
            AnnounceStanceIfChanged();
            _simulatedTime += delta;
        }

        /// <summary>
        /// Fait savoir qu'une bordée de spectres se prépare. Son approche se lit dans sa pose ; la
        /// seconde qui précède le déversement, non — et c'est elle qui dit au pont de se retourner.
        /// </summary>
        private void AnnounceStanceIfChanged()
        {
            EnemyStance stance = Stance;

            if (stance == _announcedStance || _enemy == null)
            {
                return;
            }

            if (!_enemy.TryCompose(NetworkedEnemy.AspectConduite, out NetWriter writer))
            {
                return;
            }

            _announcedStance = stance;
            writer.WriteByte((byte)stance);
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

            byte stance = reader.ReadByte();

            if (reader.IsIntact)
            {
                _announcedStance = (EnemyStance)stance;
            }
        }

        /// <summary>Se range le long du navire et y reste, quelle que soit son allure.</summary>
        private void Serrer(float delta)
        {
            Vector3 toShip = ShipPositionFlat() - FlatPosition();

            if (toShip.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(toShip.normalized);
            }

            if (toShip.magnitude <= _standoff)
            {
                // Bord à bord : il prend l'erre du navire pour ne pas le percuter ni le semer.
                transform.position += (Ship == null ? Vector3.zero : Ship.Velocity) * delta;
                return;
            }

            transform.position += toShip.normalized * (_speed * delta);
        }

        private void Deverser()
        {
            if (_boarderTemplate == null || Ship == null)
            {
                return;
            }

            // Les disparus sont purgés avant de compter : sans cela, le plafond serait atteint une
            // fois pour toutes et le vaisseau n'enverrait plus personne après la première vague.
            _spawned.RemoveAll(spectre => spectre == null || !spectre.activeInHierarchy);

            for (int i = 0; i < _perWave && _spawned.Count < _maxAlive; i++)
            {
                Vector3 spot = Ship.transform.position
                               + Vector3.up * _deckHeight
                               + Ship.transform.right * Random.Range(-2f, 2f)
                               + Ship.transform.forward * Random.Range(-7f, 4f);

                // Un seul coup les défait, quelle que soit l'arme portée : ce n'est pas leur
                // résistance qui coûte, c'est leur nombre. Ce chiffre est écrit dans leur prefab
                // plutôt que posé ici — imposé après coup, il ne serait vrai que chez l'hôte
                // jusqu'au premier coup encaissé, et un spectre paraîtrait deux fois plus dur
                // ailleurs. Le navire qui les porte leur est donné par le contrôleur du niveau, qui
                // les voit paraître des deux côtés du fil.
                GameObject spectre = NetSpawner.Spawn(_boarderTemplate, spot, Quaternion.identity);

                if (spectre == null)
                {
                    continue;
                }

                spectre.name = "Spectre";
                _spawned.Add(spectre);
            }
        }

        private void OnHealthDefeated(EnemyHealth health)
        {
            // Le vaisseau coulé, ce qu'il a envoyé s'en va avec lui : laisser une dizaine de
            // spectres sur le pont après la victoire ferait échouer un niveau déjà gagné. Repris et
            // non détruits : détruire un objet du réseau n'efface que sa copie d'ici, et les
            // spectres tiendraient encore le pont chez tous les autres.
            foreach (GameObject spectre in _spawned)
            {
                if (spectre != null)
                {
                    NetSpawner.Despawn(spectre);
                }
            }

            _spawned.Clear();
            ReportDefeated();
        }

        private Vector3 FlatPosition()
        {
            Vector3 position = transform.position;
            position.y = 0f;
            return position;
        }
    }
}
