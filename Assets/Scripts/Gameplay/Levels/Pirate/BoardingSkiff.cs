using Donjon.Gameplay.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// La chaloupe d'abordage : elle ne tire pas, elle vient coller au navire et y débarque ses
    /// pirates.
    ///
    /// C'est le contraire de la chaloupe canonnière, et c'est voulu : l'une punit qui reste
    /// immobile, l'autre punit qui la laisse approcher. Face aux deux ensemble, la même réponse ne
    /// marche jamais deux fois — couler celle qui arrive coûte le temps qu'on ne passe pas à
    /// esquiver les bordées de l'autre.
    ///
    /// Elle est plus rapide que le navire : une poursuivante moins rapide n'aborderait jamais et ne
    /// serait qu'un décor qui suit. C'est ce qui oblige à la traiter au canon avant qu'elle n'arrive.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class BoardingSkiff : MonoBehaviour
    {
        /// <summary>Ce que la chaloupe est en train de faire.</summary>
        public enum Action
        {
            Veille,
            Approche,
            Abordage,
            Escorte
        }

        [SerializeField] private PirateLevelController _level;

        [Tooltip("Le navire des joueurs, qu'elle poursuit et aborde.")]
        [SerializeField] private ShipController _ship;

        [Tooltip("Le pirate à recopier, tenu éteint dans la scène.")]
        [SerializeField] private GameObject _boarderTemplate;

        [Header("Poursuite")]
        [SerializeField] private float _detectionRange = 70f;

        [Tooltip("Doit dépasser l'allure du navire, sans quoi elle ne le rattrapera jamais.")]
        [SerializeField] private float _speed = 17f;

        [Tooltip("Distance à laquelle elle jette ses grappins.")]
        [SerializeField] private float _boardingDistance = 7f;

        [Header("Abordage")]
        [SerializeField] private int _boarderCount = 2;

        [Tooltip("Hauteur à laquelle les pirates sont déposés, mesurée depuis la ligne de flottaison du navire.")]
        [SerializeField] private float _deckHeight = 2.2f;

        /// <summary>Temps pendant lequel la chaloupe reste rouge au moment où elle accroche.</summary>
        private const float BoardingSeconds = 0.4f;

        private EnemyHealth _health;
        private EnemyTelegraph _telegraph;
        private Action _action = Action.Veille;
        private float _actionEndsAt;

        /// <summary>Ce qu'elle fait, dans le détail.</summary>
        public Action CurrentAction => _action;

        /// <summary>Ce qu'elle fait, dit dans les termes communs à tous les ennemis.</summary>
        public EnemyStance Stance
        {
            get
            {
                switch (_action)
                {
                    case Action.Abordage:
                        return EnemyStance.Coup;

                    case Action.Approche:
                        // Les derniers mètres s'annoncent : c'est le signal qu'il faut soit la
                        // couler maintenant, soit se préparer à recevoir du monde sur le pont.
                        return DistanceToShip() <= _boardingDistance * 2f ? EnemyStance.Annonce : EnemyStance.Traque;

                    case Action.Escorte:
                        return EnemyStance.Traque;

                    default:
                        return EnemyStance.Veille;
                }
            }
        }

        private void Awake()
        {
            _health = GetComponent<EnemyHealth>();
            _telegraph = GetComponent<EnemyTelegraph>();
        }

        private void Update()
        {
            if (_level == null || !_level.IsRunning || _ship == null || _health == null || !_health.IsAlive)
            {
                _action = Action.Veille;
                _telegraph?.SetStance(Stance);
                return;
            }

            switch (_action)
            {
                case Action.Veille:
                    if (DistanceToShip() <= _detectionRange)
                    {
                        _action = Action.Approche;
                    }

                    break;

                case Action.Approche:
                    Approcher();
                    break;

                case Action.Abordage:
                    if (Time.time >= _actionEndsAt)
                    {
                        _action = Action.Escorte;
                    }

                    break;

                case Action.Escorte:
                    // Vidée de ses pirates, elle reste dans les eaux du navire : elle n'est plus
                    // une menace mais une cible, et la laisser filer priverait le canon de la
                    // seule chose qu'il puisse faire entre deux bordées.
                    Suivre(_boardingDistance);
                    break;
            }

            _telegraph?.SetStance(Stance);
        }

        private void Approcher()
        {
            if (DistanceToShip() > _boardingDistance)
            {
                Suivre(0f);
                return;
            }

            Aborder();
        }

        /// <summary>
        /// Débarque ses pirates sur le pont. Ils naissent hors de toute hiérarchie : ce qui est
        /// rattaché au navire hérite de son échelle, et un pirate accroché à la coque se retrouverait
        /// étiré à ses proportions.
        /// </summary>
        private void Aborder()
        {
            _action = Action.Abordage;
            _actionEndsAt = Time.time + BoardingSeconds;

            if (_boarderTemplate == null)
            {
                Debug.LogWarning($"{nameof(BoardingSkiff)} : aucun pirate à débarquer sur {name}.", this);
                return;
            }

            for (int i = 0; i < _boarderCount; i++)
            {
                Vector3 spot = _ship.transform.position
                               + Vector3.up * _deckHeight
                               + _ship.transform.right * Random.Range(-2f, 2f)
                               + _ship.transform.forward * Random.Range(-6f, 2f);

                GameObject boarder = Instantiate(_boarderTemplate, spot, Quaternion.identity);
                boarder.name = $"{name} — pirate {i + 1}";
                boarder.SetActive(true);
                boarder.GetComponent<PirateBoarder>()?.Board(_ship);
            }
        }

        /// <summary>Fait route sur le navire, en s'arrêtant à la distance demandée.</summary>
        private void Suivre(float standoff)
        {
            Vector3 delta = _ship.transform.position - transform.position;
            delta.y = 0f;

            if (delta.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            Vector3 direction = delta.normalized;
            transform.rotation = Quaternion.LookRotation(direction);

            if (delta.magnitude <= standoff)
            {
                // À poste : elle suit l'erre du navire au lieu de lui rentrer dedans.
                transform.position += _ship.Velocity * Time.deltaTime;
                return;
            }

            transform.position += direction * (_speed * Time.deltaTime);
        }

        private float DistanceToShip()
        {
            Vector3 delta = _ship.transform.position - transform.position;
            delta.y = 0f;
            return delta.magnitude;
        }
    }
}
