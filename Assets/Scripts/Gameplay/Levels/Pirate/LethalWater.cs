using Donjon.Core.Combat;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// La mer, sous le niveau Pirate : y tomber met le joueur à terre sur-le-champ.
    ///
    /// C'est ce qui donne son poids au pont. Sans cela, quitter le bateau ne coûtait rien et le
    /// niveau se traversait à pied.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class LethalWater : MonoBehaviour
    {
        // Assez pour venir à bout de n'importe quel palier d'armure : la noyade ne se négocie pas.
        private const float DrowningDamage = 100000f;

        private void OnCollisionEnter(Collision collision)
        {
            Drown(collision.collider);
        }

        private void OnTriggerEnter(Collider other)
        {
            Drown(other);
        }

        private void Drown(Collider collider)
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

            // Un coup ordinaire, et non une mise à terre directe : la mise à terre, la fin de
            // niveau quand toute l'équipe est tombée et la relève par un coéquipier passent
            // toutes par le même chemin, qu'il ne faut pas court-circuiter.
            player.TakeDamage(new DamageInfo(DrowningDamage, gameObject, false));
        }
    }
}
