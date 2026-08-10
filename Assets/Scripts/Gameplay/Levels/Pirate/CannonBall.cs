using Donjon.Core.Combat;
using Donjon.Core.Net;
using Donjon.Gameplay.Player;
using Fusion;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Un boulet parti du canon de poupe : il file droit et frappe le premier ennemi rencontré.
    ///
    /// Il vole en ligne droite plutôt qu'en cloche. Une trajectoire courbe demanderait d'apprendre
    /// une portée avant de toucher quoi que ce soit, sur un pont qui roule et contre des cibles qui
    /// manœuvrent : ce serait trois inconnues au lieu d'une.
    ///
    /// Le boulet cherche ses cibles au lieu d'attendre une collision : il traverse plusieurs unités
    /// par image, et un déclencheur physique le laisserait passer au travers d'une chaloupe entre
    /// deux pas de simulation.
    ///
    /// Il naît de l'hôte, et de lui seul. Un boulet recopié sur chaque machine partait de deux
    /// bouches à deux instants, se dispersait de deux tirages et touchait deux choses différentes :
    /// c'est le cas où deux joueurs voyaient le plus clairement deux parties. Sa course voyage
    /// désormais par la réplication de sa pose, et son impact se prononce là où on le fait voler.
    /// </summary>
    public class CannonBall : MonoBehaviour, ISimulatedBrain
    {
        [SerializeField] private float _speed = 40f;
        [SerializeField] private float _damage = 30f;

        [Tooltip("Rayon dans lequel le boulet touche ce qu'il croise.")]
        [SerializeField] private float _hitRadius = 1.2f;

        [Tooltip("Durée de vol au-delà de laquelle le boulet est perdu en mer.")]
        [SerializeField] private float _lifeSeconds = 4f;

        [SerializeField] private LayerMask _targetLayers = ~0;

        private readonly Collider[] _hits = new Collider[8];
        private NetworkObject _object;
        private GameObject _shooter;
        private Transform _hull;
        private float _expiresAt;
        private bool _fromPlayer;

        /// <summary>
        /// Le temps écoulé depuis le tir, en pas de simulation. Sa durée de vie s'y fie plutôt qu'à
        /// <c>Time.time</c>, qui ne bouge pas entre deux pas rejoués dans la même image de
        /// rattrapage — un boulet qui s'y fierait vivrait plus longtemps en partie que hors ligne.
        /// </summary>
        private float _simulatedTime;

        private void Awake()
        {
            _object = GetComponent<NetworkObject>();
        }

        /// <summary>
        /// Arme le boulet. Le tireur est retenu pour que le canon ne se tire pas dessus lui-même,
        /// ni sur ce qui le porte.
        ///
        /// La provenance suit le coup jusqu'à sa cible : c'est elle qui décidera de le refuser. Un
        /// boulet de l'équipe ne touche ni ses coéquipiers ni sa propre coque, un boulet ennemi
        /// touche les deux.
        ///
        /// La coque à ignorer est celle du bateau qui tire, et elle est reçue à part du tireur. Le
        /// canon de poupe naît à un mètre du bordé de son propre navire : le boulet trouvait cette
        /// coque dans son rayon de contact dès la première image, l'entamait, et se détruisait sur
        /// place. La pièce ne tirait plus rien — elle sabordait le navire à chaque coup.
        /// </summary>
        public void Launch(Vector3 direction, GameObject shooter, float damage, bool fromPlayer, Transform hull = null)
        {
            _shooter = shooter;
            _hull = hull;
            _damage = damage;
            _fromPlayer = fromPlayer;
            _expiresAt = _simulatedTime + _lifeSeconds;

            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(direction.normalized);
            }
        }

        /// <summary>
        /// Le pas de la conduite, joué par <see cref="SimulationPump"/> — au tick réseau en partie,
        /// à l'image hors ligne.
        /// </summary>
        public void Simulate(float delta)
        {
            // Là où il n'est pas simulé, le boulet n'a rien à faire : sa course arrive par la
            // réplication de sa pose, et l'avancer aussi ici le ferait filer deux fois plus vite —
            // avec, une image sur deux, la position répliquée qui le ramène en arrière.
            if (!NetworkAuthority.Simulates(_object))
            {
                return;
            }

            transform.position += transform.forward * (_speed * delta);
            _simulatedTime += delta;

            if (TryHit() || _simulatedTime >= _expiresAt)
            {
                // Repris et non détruit : détruire un objet du réseau n'efface que sa copie d'ici,
                // et le boulet continuerait sa route chez tous les autres.
                NetSpawner.Despawn(gameObject);
            }
        }

        private bool TryHit()
        {
            int count = Physics.OverlapSphereNonAlloc(transform.position, _hitRadius, _hits, _targetLayers, QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider hit = _hits[i];

                if (hit == null
                    || _shooter != null && hit.transform.IsChildOf(_shooter.transform)
                    || _hull != null && hit.transform.IsChildOf(_hull))
                {
                    continue;
                }

                IDamageable target = hit.GetComponentInParent<IDamageable>();

                if (target == null || !target.IsAlive)
                {
                    continue;
                }

                // Le jeu reste strictement joueurs contre environnement : un boulet tiré par
                // l'équipe ne touche jamais un coéquipier, même mal visé. Un boulet ennemi, lui,
                // emporte qui se trouve sur sa trajectoire — se tenir sur le pont d'un navire
                // canonné n'est pas censé être sans risque.
                if (_fromPlayer && target is PlayerHealth)
                {
                    continue;
                }

                target.TakeDamage(new DamageInfo(_damage, _shooter, _fromPlayer, DamageType.Contondant));
                return true;
            }

            return false;
        }
    }
}
