using System.Collections.Generic;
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
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class GhostShipBoss : PirateBoss
    {
        [Tooltip("Le spectre à recopier, tenu éteint dans la scène.")]
        [SerializeField] private GameObject _boarderTemplate;

        [Header("Approche")]
        [Tooltip("Distance à laquelle il se range le long du navire.")]
        [SerializeField] private float _standoff = 9f;

        [SerializeField] private float _speed = 16f;

        [Header("Équipage")]
        [SerializeField] private float _secondsBetweenWaves = 4f;
        [SerializeField] private int _perWave = 3;

        [Tooltip("Nombre de spectres présents au-delà duquel il cesse d'en envoyer.")]
        [SerializeField] private int _maxAlive = 8;

        [Tooltip("Points de vie d'un spectre : un seul coup, quelle que soit l'arme portée.")]
        [SerializeField] private float _boarderHealth = 1f;

        [Tooltip("Hauteur à laquelle les spectres sont déposés, depuis la ligne de flottaison.")]
        [SerializeField] private float _deckHeight = 2.2f;

        private readonly List<GameObject> _spawned = new List<GameObject>();
        private EnemyHealth _health;
        private EnemyTelegraph _telegraph;
        private float _nextWaveTime;

        public override string DisplayName => "LE VAISSEAU FANTÔME";

        /// <summary>Ce qu'il fait, dit dans les termes communs à tous les ennemis.</summary>
        public EnemyStance Stance => Time.time >= _nextWaveTime - 0.6f ? EnemyStance.Annonce : EnemyStance.Traque;

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            _telegraph = GetComponent<EnemyTelegraph>();
        }

        protected override void OnFightBegan()
        {
            if (_health != null)
            {
                _health.Defeated += OnHealthDefeated;
            }

            _nextWaveTime = Time.time + _secondsBetweenWaves;
        }

        private void OnDestroy()
        {
            if (_health != null)
            {
                _health.Defeated -= OnHealthDefeated;
            }
        }

        private void Update()
        {
            if (!IsFighting)
            {
                return;
            }

            Serrer();

            if (Time.time >= _nextWaveTime)
            {
                _nextWaveTime = Time.time + _secondsBetweenWaves;
                Deverser();
            }

            _telegraph?.SetStance(Stance);
        }

        /// <summary>Se range le long du navire et y reste, quelle que soit son allure.</summary>
        private void Serrer()
        {
            Vector3 delta = ShipPositionFlat() - FlatPosition();

            if (delta.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(delta.normalized);
            }

            if (delta.magnitude <= _standoff)
            {
                // Bord à bord : il prend l'erre du navire pour ne pas le percuter ni le semer.
                transform.position += (Ship == null ? Vector3.zero : Ship.Velocity) * Time.deltaTime;
                return;
            }

            transform.position += delta.normalized * (_speed * Time.deltaTime);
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

                GameObject spectre = Instantiate(_boarderTemplate, spot, Quaternion.identity);
                spectre.name = "Spectre";
                spectre.SetActive(true);

                // Un seul coup les défait, quelle que soit l'arme : ce n'est pas leur résistance
                // qui coûte, c'est leur nombre.
                spectre.GetComponent<EnemyHealth>()?.SetMaxHealth(_boarderHealth);
                spectre.GetComponent<PirateBoarder>()?.Board(Ship);
                _spawned.Add(spectre);
            }
        }

        private void OnHealthDefeated(EnemyHealth health)
        {
            // Le vaisseau coulé, ce qu'il a envoyé s'en va avec lui : laisser une dizaine de
            // spectres sur le pont après la victoire ferait échouer un niveau déjà gagné.
            foreach (GameObject spectre in _spawned)
            {
                if (spectre != null)
                {
                    Destroy(spectre);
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
