using Donjon.Core.Combat;
using Donjon.Core.Net;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// La coque du navire, vue comme une cible : ce qu'un boulet rencontre quand il touche.
    ///
    /// Elle porte le contrat de dégâts commun plutôt qu'un canal à part. C'est ce qui permet aux
    /// chaloupes de tirer de vrais boulets sans qu'un projectile ait à savoir ce qu'est une coque :
    /// il frappe ce qu'il croise, et la coque décide de ce que cela lui fait. Un projectile qui
    /// aurait dû reconnaître le navire pour l'entamer aurait demandé un second type de boulet,
    /// identique au premier à sa cible près.
    ///
    /// Elle refuse les coups venus d'un joueur, comme le font les joueurs entre eux : le canon de
    /// poupe tire par-dessus son propre pont, et rien ne doit permettre à un servant maladroit de
    /// couler le navire sur lequel il se tient.
    ///
    /// Elle n'encaisse que là où la traversée est arbitrée. Un boulet ennemi n'existe qu'une fois,
    /// mais il croise la coque sur toutes les machines à la fois : entamée partout, elle aurait
    /// cédé plusieurs fois pour un seul coup reçu.
    /// </summary>
    public class ShipHull : MonoBehaviour, IDamageable
    {
        [SerializeField] private PirateLevelController _level;

        public bool IsAlive => _level != null && _level.HullLeft > 0f;

        public void TakeDamage(DamageInfo damage)
        {
            if (damage.FromPlayer || _level == null || !NetworkAuthority.IsHost)
            {
                return;
            }

            _level.DamageHull(damage.Amount);
        }
    }
}
