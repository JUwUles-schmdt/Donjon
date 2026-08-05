using UnityEngine;

namespace Donjon.Gameplay.Combat
{
    /// <summary>
    /// Ce qui encaisse une projection, du côté des cibles.
    ///
    /// Les ennemis du jeu se déplacent en écrivant leur position à chaque image : leur appliquer
    /// une impulsion physique ne servirait à rien, elle serait effacée par leur propre pas suivant.
    /// La poussée est donc tenue à part et appliquée en fin d'image, après que la cible a joué son
    /// déplacement — le même principe que la projection du joueur dans
    /// <see cref="Donjon.Gameplay.Player.PlayerMovement"/>, vu depuis l'autre bord.
    ///
    /// Le composant se pose de lui-même sur la cible au premier coup qui la repousse : aucun ennemi
    /// n'a à le prévoir au montage, et une arme qui projette fonctionne dans les quatre niveaux.
    /// </summary>
    [DisallowMultipleComponent]
    public class KnockbackReceiver : MonoBehaviour
    {
        [Tooltip("Vitesse à laquelle une projection s'éteint. Plus haut, plus court.")]
        [SerializeField] private float _damping = 5f;

        /// <summary>En deçà, la poussée ne déplace plus rien de visible et s'arrête net.</summary>
        private const float RestingSpeed = 0.05f;

        private Vector3 _velocity;

        /// <summary>Vrai tant que la cible est encore emportée par une poussée.</summary>
        public bool IsPushed => _velocity.sqrMagnitude > RestingSpeed * RestingSpeed;

        /// <summary>
        /// Repousse une cible quelconque, en posant au besoin de quoi encaisser la poussée.
        ///
        /// Un corps physique libre est poussé comme tel : lui écrire sa position par-dessus la
        /// simulation le ferait traverser les murs. Tout le reste passe par le composant.
        /// </summary>
        public static void Push(Transform target, Vector3 velocity)
        {
            if (target == null || velocity == Vector3.zero)
            {
                return;
            }

            Rigidbody body = target.GetComponentInParent<Rigidbody>();

            if (body != null && !body.isKinematic)
            {
                body.AddForce(velocity, ForceMode.VelocityChange);
                return;
            }

            KnockbackReceiver receiver = target.GetComponentInParent<KnockbackReceiver>();

            if (receiver == null)
            {
                receiver = target.gameObject.AddComponent<KnockbackReceiver>();
            }

            receiver.Push(velocity);
        }

        /// <summary>
        /// Ajoute une poussée à celle en cours. Ajoutée et non substituée : deux coups portés coup
        /// sur coup doivent porter plus loin qu'un seul, sinon le second annulerait l'élan du premier.
        /// </summary>
        public void Push(Vector3 velocity)
        {
            _velocity += velocity;
        }

        /// <summary>
        /// Applique la poussée en fin d'image, une fois que la cible a joué son propre déplacement :
        /// appliquée avant, elle serait écrasée par lui et ne se verrait pas.
        /// </summary>
        private void LateUpdate()
        {
            if (!IsPushed)
            {
                _velocity = Vector3.zero;
                return;
            }

            transform.position += _velocity * Time.deltaTime;

            // Amortissement exponentiel : la poussée est vive au départ puis s'éteint sans jamais
            // s'arrêter net, ce qu'une soustraction linéaire donnerait.
            _velocity *= Mathf.Exp(-_damping * Time.deltaTime);
        }
    }
}
