using Donjon.Core.Combat;
using Donjon.Gameplay.Player;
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
    /// </summary>
    public class CannonBall : MonoBehaviour
    {
        [SerializeField] private float _speed = 40f;
        [SerializeField] private float _damage = 30f;

        [Tooltip("Rayon dans lequel le boulet touche ce qu'il croise.")]
        [SerializeField] private float _hitRadius = 1.2f;

        [Tooltip("Durée de vol au-delà de laquelle le boulet est perdu en mer.")]
        [SerializeField] private float _lifeSeconds = 4f;

        [SerializeField] private LayerMask _targetLayers = ~0;

        private readonly Collider[] _hits = new Collider[8];
        private GameObject _shooter;
        private Transform _hull;
        private float _expiresAt;
        private bool _fromPlayer;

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
            _expiresAt = Time.time + _lifeSeconds;

            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(direction.normalized);
            }
        }

        private void Update()
        {
            transform.position += transform.forward * (_speed * Time.deltaTime);

            if (TryHit() || Time.time >= _expiresAt)
            {
                Destroy(gameObject);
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
