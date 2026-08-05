using Donjon.Core.Economy;
using UnityEngine;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// Le modèle d'une arme porté par l'avatar : l'assemblage de formes qu'on voit dans sa main.
    ///
    /// Le composant ne fait que dire quel type d'arme il représente. C'est ce qui permet à
    /// <see cref="WeaponAnimator"/> de retrouver le bon modèle sans que l'ordre des enfants compte :
    /// un modèle qui se déclare lui-même ne peut pas être mal rangé, là où une liste indexée sur les
    /// valeurs de l'énumération donnerait un jour l'épée à qui porte la massue.
    /// </summary>
    public class WeaponModel : MonoBehaviour
    {
        [SerializeField] private WeaponType _weaponType;

        public WeaponType WeaponType => _weaponType;
    }
}
