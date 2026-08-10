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
    ///
    /// Pas de garde d'hôte ici, à la différence de <see cref="ShipHull"/> : les points de vie du
    /// joueur ne sont pas répliqués (<c>NetMessageKind.PvJoueur</c> est déclaré et n'est employé
    /// nulle part), ce qui est un non-goal explicite de ce chantier — la réplication des PV
    /// appartient à la phase 6 du chantier parent. Garder la noyade sous l'hôte sans les PV
    /// répliqués mettrait un client à terre chez l'hôte tout en le laissant vivant et sec chez lui :
    /// une divergence, pas une correction. La noyade se prononce donc là où l'on simule les
    /// avatars, et nulle part ailleurs. Tous les avatars de la partie sont présents sur chaque
    /// machine, y compris ceux qu'on ne pilote pas : la mer les voit donc tomber à quatre endroits
    /// à la fois, et un joueur peut se noyer sur un seul écran — le sien restant sec, celui de son
    /// coéquipier le montrant à terre. C'est le même défaut qu'avant ce chantier, pas une
    /// régression : il se referme quand les PV communs arrivent, en appariant la mise à terre à une
    /// annonce, comme <see cref="ShipHull"/> le fait déjà pour la coque.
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
