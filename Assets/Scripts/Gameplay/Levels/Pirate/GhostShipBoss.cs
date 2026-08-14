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
        /// <summary>
        /// Mesurée depuis le bordé du navire, et non depuis son centre. Neuf unités du centre d'une
        /// coque qui en fait vingt de long, c'était se ranger dedans : le vaisseau fantôme
        /// traversait le bateau des joueurs et s'y arrêtait, moitié dehors, moitié dessus.
        /// </summary>
        [Tooltip("Distance au bordé à laquelle il se range. Il ne s'approche jamais plus.")]
        [SerializeField] private float _standoff = 4f;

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

        /// <summary>
        /// Se range le long du navire et y reste, quelle que soit son allure.
        ///
        /// Il vise le centre — c'est ce qui lui fait chercher le flanc le plus proche — mais ce
        /// qu'il mesure est l'écart à la coque. Bord à bord veut dire le long du bordé, et non à
        /// neuf unités d'un centre qui se trouve à l'intérieur du bateau.
        /// </summary>
        private void Serrer(float delta)
        {
            if (Ship == null)
            {
                return;
            }

            Vector3 toShip = ShipPositionFlat() - FlatPosition();

            if (toShip.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(toShip.normalized);
            }

            float gap = Ship.FlatDistanceToHull(transform.position);

            if (gap > _standoff)
            {
                transform.position += toShip.normalized * (_speed * delta);
                return;
            }

            // Bord à bord : il prend l'erre du navire pour ne pas le percuter ni le semer.
            transform.position += Ship.Velocity * delta;

            // Et il se dégage si c'est le navire qui est venu le chercher en virant : rangé, il ne
            // recule plus de lui-même, et un coup de barre le ferait entrer dans la coque.
            if (gap < _standoff)
            {
                transform.position += Ship.OutwardFromHull(transform.position) * Mathf.Min(_standoff - gap, _speed * delta);
            }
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
                // Ils paraissent sur le pont du vaisseau fantôme et traversent, au lieu de tomber
                // tout faits sur celui des joueurs. C'est ce qui donne à voir d'où ils viennent :
                // un spectre qui se matérialise dans le dos de l'équipe est une sanction, un
                // spectre qui saute d'un bord à l'autre est une menace qu'on voit arriver.
                Vector3 spot = transform.position
                               + transform.right * Random.Range(-1.5f, 1.5f)
                               + transform.forward * Random.Range(-6f, 6f);

                // Leur altitude est celle du pont qu'ils vont tenir, et non celle du bordé qu'ils
                // quittent : un spectre marche sans pesanteur et garde pour toujours la hauteur où
                // il est né. Les deux ponts sont mis de niveau au montage, si bien que la même
                // valeur les pose sur l'un et les fait arriver de plain-pied sur l'autre.
                spot.y = Ship.transform.position.y + _deckHeight;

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
