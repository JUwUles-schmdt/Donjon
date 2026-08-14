using Donjon.Core.Net;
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
    ///
    /// L'abordage se déclenche là où on la fait manœuvrer, et ses pirates naissent de l'hôte. Deux
    /// machines qui accrochaient chacune de leur côté déposaient chacune ses deux hommes, à deux
    /// endroits que deux tirages avaient choisis : il y en avait quatre en jeu, dont deux que
    /// personne ne pouvait abattre.
    /// </summary>
    [RequireComponent(typeof(EnemyHealth))]
    public class BoardingSkiff : MonoBehaviour, ISimulatedBrain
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

        [Tooltip("Le pirate à débarquer, né de l'hôte. C'est un prefab du réseau.")]
        [SerializeField] private GameObject _boarderTemplate;

        [Header("Poursuite")]
        [SerializeField] private float _detectionRange = 70f;

        [Tooltip("Doit dépasser l'allure du navire, sans quoi elle ne le rattrapera jamais.")]
        [SerializeField] private float _speed = 17f;

        /// <summary>
        /// Mesurée depuis le bordé, et non depuis le centre du navire. Sept unités du centre d'une
        /// coque qui en fait vingt de long, c'était s'arrêter dedans : on voyait la chaloupe
        /// traverser le bateau et ressortir de l'autre bord.
        /// </summary>
        [Tooltip("Distance au bordé à laquelle elle jette ses grappins. Elle ne s'approche jamais plus.")]
        [SerializeField] private float _boardingDistance = 3f;

        [Header("Abordage")]
        [SerializeField] private int _boarderCount = 2;

        [Tooltip("Hauteur à laquelle les pirates sont déposés, mesurée depuis la ligne de flottaison du navire.")]
        [SerializeField] private float _deckHeight = 2.2f;

        /// <summary>Temps pendant lequel la chaloupe reste rouge au moment où elle accroche.</summary>
        private const float BoardingSeconds = 0.4f;

        private EnemyHealth _health;

        /// <summary>Le prisonnier qu'elle transporte, s'il y en a un. Libéré quand elle coule.</summary>
        private CagedPrisoner _prisoner;
        private EnemyTelegraph _telegraph;
        private NetworkedEnemy _enemy;
        private Action _action = Action.Veille;
        private float _actionEndsAt;

        /// <summary>Ce qu'on a annoncé de son geste, pour ne reparler qu'à ses changements.</summary>
        private Action _announcedAction = Action.Veille;

        /// <summary>
        /// Le temps écoulé pour cette chaloupe depuis son éveil, en pas de simulation. Ses délais
        /// s'y fient plutôt qu'à <c>Time.time</c>, qui ne bouge pas entre deux pas rejoués dans la
        /// même image de rattrapage.
        /// </summary>
        private float _simulatedTime;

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
            _enemy = GetComponent<NetworkedEnemy>();
            _prisoner = GetComponentInChildren<CagedPrisoner>(true);
        }

        private void OnEnable()
        {
            NetMessageRelay.Listen(NetMessageKind.EtatEnnemi, OnStateReceived);

            if (_health != null)
            {
                _health.Defeated += OnSunk;
            }
        }

        private void OnDisable()
        {
            NetMessageRelay.Forget(NetMessageKind.EtatEnnemi, OnStateReceived);

            if (_health != null)
            {
                _health.Defeated -= OnSunk;
            }
        }

        /// <summary>
        /// Coulée, elle rend sa liberté à qui elle retenait.
        ///
        /// La chute passe par le même chemin partout — celui qui la décide comme ceux qui
        /// l'apprennent traversent <c>EnemyHealth.ApplyDefeat</c> — si bien que la cage s'ouvre sur
        /// les deux écrans sans qu'aucun message n'ait à porter cette ouverture.
        ///
        /// La chaloupe s'éteint en tombant : le prisonnier est donc détaché d'elle avant, sinon il
        /// disparaîtrait avec ce qui le retenait, ce qui serait une drôle de délivrance.
        /// </summary>
        private void OnSunk(EnemyHealth health)
        {
            if (_prisoner == null)
            {
                return;
            }

            _prisoner.transform.SetParent(null, true);
            _prisoner.Free();
        }

        /// <summary>
        /// Le pas de la conduite, joué par <see cref="Donjon.Core.Net.SimulationPump"/> — au tick
        /// réseau en partie, à l'image hors ligne.
        /// </summary>
        public void Simulate(float delta)
        {
            // Chez qui ne la simule pas, elle ne poursuit ni n'aborde : sa course arrive par la
            // réplication de sa pose, et ce qu'elle arme par le canal.
            if (!NetworkedEnemy.Simulates(_enemy))
            {
                _telegraph?.SetStance(Stance);
                return;
            }

            if (_level == null || !_level.IsRunning || _ship == null || _health == null || !_health.IsAlive)
            {
                _action = Action.Veille;
                _telegraph?.SetStance(Stance);
                AnnounceActionIfChanged();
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
                    Approcher(delta);
                    break;

                case Action.Abordage:
                    if (_simulatedTime >= _actionEndsAt)
                    {
                        _action = Action.Escorte;
                    }

                    break;

                case Action.Escorte:
                    // Vidée de ses pirates, elle reste dans les eaux du navire : elle n'est plus
                    // une menace mais une cible, et la laisser filer priverait le canon de la
                    // seule chose qu'il puisse faire entre deux bordées.
                    Suivre(_boardingDistance, delta);
                    break;
            }

            _telegraph?.SetStance(Stance);
            AnnounceActionIfChanged();
            _simulatedTime += delta;
        }

        /// <summary>
        /// Fait savoir ce qu'elle arme. Sa course se lit dans sa pose ; les derniers mètres avant
        /// l'accrochage, non — c'est une teinte, et une teinte ne voyage pas d'elle-même. Or c'est
        /// exactement le signal qui dit qu'il faut la couler maintenant ou dégager le pont.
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

        private void Approcher(float delta)
        {
            if (DistanceToShip() > _boardingDistance)
            {
                // Elle fait route sur le navire en gardant sa distance d'accrochage, et non plus
                // sans garde : c'est cette course-là qui la faisait entrer dans la coque, puisque
                // rien ne l'arrêtait avant qu'elle n'en soit à sept unités du centre.
                Suivre(_boardingDistance, delta);
                return;
            }

            Aborder();
        }

        /// <summary>
        /// Débarque ses pirates sur le pont. Ils naissent hors de toute hiérarchie : ce qui est
        /// rattaché au navire hérite de son échelle, et un pirate accroché à la coque se retrouverait
        /// étiré à ses proportions.
        ///
        /// Le navire ne leur est pas donné ici : un prefab né du réseau paraît aussi chez ceux qui
        /// ne l'ont pas créé, et là il n'y a personne pour lui tendre la référence. C'est le
        /// contrôleur du niveau qui la lui donne à son apparition, des deux côtés du fil.
        /// </summary>
        private void Aborder()
        {
            _action = Action.Abordage;
            _actionEndsAt = _simulatedTime + BoardingSeconds;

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

                GameObject boarder = NetSpawner.Spawn(_boarderTemplate, spot, Quaternion.identity);

                if (boarder != null)
                {
                    boarder.name = $"{name} — pirate {i + 1}";
                }
            }
        }

        /// <summary>
        /// Fait route sur le navire, en s'arrêtant à la distance demandée du bordé.
        ///
        /// Elle vise toujours le centre — c'est ce qui lui fait chercher le flanc le plus proche —
        /// mais ce qu'elle mesure est l'écart à la coque. La distinction est tout ce qui sépare une
        /// chaloupe rangée à couple d'une chaloupe plantée au milieu du pont.
        /// </summary>
        private void Suivre(float standoff, float delta)
        {
            Vector3 toShip = _ship.transform.position - transform.position;
            toShip.y = 0f;

            if (toShip.sqrMagnitude <= 0.0001f)
            {
                return;
            }

            Vector3 direction = toShip.normalized;
            transform.rotation = Quaternion.LookRotation(direction);

            float gap = _ship.FlatDistanceToHull(transform.position);

            if (gap > standoff)
            {
                transform.position += direction * (_speed * delta);
                return;
            }

            // À poste : elle suit l'erre du navire au lieu de lui rentrer dedans.
            transform.position += _ship.Velocity * delta;

            // Et elle s'en dégage si c'est le navire qui est venu la chercher. Une chaloupe rangée
            // à couple ne recule pas d'elle-même : un coup de barre suffisait à la faire entrer
            // dans la coque par le travers, et elle y restait jusqu'à ce qu'on la coule.
            if (gap < standoff)
            {
                Vector3 outward = _ship.OutwardFromHull(transform.position);
                transform.position += outward * Mathf.Min(standoff - gap, _speed * delta);
            }
        }

        /// <summary>
        /// Ce qui la sépare du navire : l'écart à son bordé, et non à son centre. Nul pour qui est
        /// dedans — mais plus rien ne l'y met.
        /// </summary>
        private float DistanceToShip()
        {
            return _ship.FlatDistanceToHull(transform.position);
        }
    }
}
