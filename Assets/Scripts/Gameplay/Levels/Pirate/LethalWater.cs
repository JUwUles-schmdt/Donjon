using Donjon.Core.Combat;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// La mer, sous le niveau Pirate : y tomber coûte cher, mais on en ressort.
    ///
    /// Elle mettait à terre sur-le-champ. C'était la sanction la plus dure du jeu, et la seule qui
    /// ne pouvait ni se voir venir ni se rattraper : un pas de trop pendant un abordage, et le
    /// joueur attendait qu'un coéquipier traverse un pont couvert de pirates pour venir le relever
    /// — sur un navire qui, lui, continuait sa route. À deux, cela revenait souvent à perdre la
    /// traversée pour une glissade.
    ///
    /// Le repêchage garde ce qu'il fallait garder. Tomber coûte une part franche de points de vie —
    /// assez pour qu'on tienne au pont, pas assez pour que la mer soit un piège mortel — et rend le
    /// joueur sur le pont, trempé et diminué. Ce qui donnait son poids au bastingage était la
    /// perte, pas la mise à terre.
    ///
    /// Le repêchage ne soigne pas et ne protège de rien : un joueur déjà bas tombe à terre en
    /// touchant l'eau, comme avant. C'est ce qui empêche la mer de devenir un raccourci — sauter
    /// par-dessus bord pour se replacer à la barre reste une très mauvaise idée.
    ///
    /// Pas de garde d'hôte ici, à la différence de <see cref="ShipHull"/>, et c'est la même raison
    /// qu'avant : les points de vie du joueur ne sont pas répliqués, ce qui est un non-goal
    /// explicite du socle réseau. La chute se prononce donc là où l'on simule les avatars. Le
    /// repêchage lui-même, en revanche, replace un avatar — et cela, seule la machine qui pilote cet
    /// avatar a le droit de le faire : voir <see cref="Repecher"/>.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class LethalWater : MonoBehaviour
    {
        [Header("Repêchage")]
        [Tooltip("Part des points de vie maximum perdue en tombant à l'eau.")]
        [SerializeField, Range(0.05f, 1f)] private float _damageRatio = 0.35f;

        [Tooltip("Le pont sur lequel on est remis. Sans lui, la mer redevient mortelle.")]
        [SerializeField] private ShipController _ship;

        [Tooltip("Hauteur au-dessus du pont à laquelle le joueur est reposé.")]
        [SerializeField] private float _deckHeight = 2.6f;

        /// <summary>Désigne le navire sur lequel repêcher. Appelé par le montage de la scène.</summary>
        public void SetShip(ShipController ship)
        {
            _ship = ship;
        }

        private void OnCollisionEnter(Collision collision)
        {
            Tomber(collision.collider);
        }

        private void OnTriggerEnter(Collider other)
        {
            Tomber(other);
        }

        private void Tomber(Collider collider)
        {
            if (collider == null)
            {
                return;
            }

            PlayerHealth player = collider.GetComponentInParent<PlayerHealth>();

            if (player == null || player.IsDowned)
            {
                return;
            }

            // Un coup ordinaire, et non une mise à terre directe : la mise à terre, la fin de niveau
            // quand toute l'équipe est tombée et la relève par un coéquipier passent toutes par le
            // même chemin, qu'il ne faut pas court-circuiter. Un joueur déjà bas tombe donc à terre
            // en touchant l'eau, ce qui est exactement ce qu'on veut — la mer ne pardonne pas deux
            // fois.
            player.TakeDamage(new DamageInfo(player.Health.Max * _damageRatio, gameObject, false));

            Repecher(player);
        }

        /// <summary>
        /// Remet le joueur sur le pont.
        ///
        /// La mer voit tous les avatars tomber, sur chaque machine — les siens comme ceux qu'on ne
        /// pilote pas. Le tri se fait plus loin : <see cref="PlayerMovement.Teleport"/> ne replace
        /// que ce qu'on a le droit de replacer, c'est-à-dire rien du tout chez un client, et tout
        /// chez l'hôte. C'est lui qui simule les avatars ; il repêche donc l'équipe entière, et la
        /// pose repart répliquée. Un client qui tenterait de se repêcher lui-même se verrait effacé
        /// au tick suivant.
        ///
        /// Sans navire monté, on ne repêche pas : le joueur reste à l'eau et y reprend un coup au
        /// contact suivant. C'est un défaut de montage, pas une règle du jeu, et il vaut mieux le
        /// voir que le masquer par une téléportation à l'origine.
        /// </summary>
        private void Repecher(PlayerHealth player)
        {
            if (_ship == null || player.IsDowned)
            {
                return;
            }

            PlayerMovement movement = player.GetComponent<PlayerMovement>();

            // Reposé au-dessus du pont là où le navire se trouve *maintenant*, et non là où le
            // joueur est tombé : le navire a continué sa route pendant la chute, et le remettre à
            // son point de départ le ferait réapparaître dans le sillage, c'est-à-dire à l'eau.
            movement?.Teleport(_ship.transform.position + Vector3.up * _deckHeight);
        }
    }
}
