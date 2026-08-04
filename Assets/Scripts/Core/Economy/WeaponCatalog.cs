using System.Collections.Generic;
using UnityEngine;

namespace Donjon.Core.Economy
{
    /// <summary>
    /// Les types d'armes jouables, interrogeables par type. C'est la source unique dont l'armurerie
    /// tire ses lignes : ajouter une arme au catalogue l'y fait apparaître sans toucher à l'interface.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponCatalog", menuName = "Donjon/Weapon Catalog")]
    public class WeaponCatalog : ScriptableObject
    {
        [SerializeField] private List<WeaponDefinition> _weapons = new List<WeaponDefinition>();

        public IReadOnlyList<WeaponDefinition> Weapons => _weapons;

        /// <summary>
        /// Rend la définition du type demandé. Un type absent rend false : c'est le cas d'une
        /// sauvegarde ou d'une session qui porte une arme retirée depuis, et il ne doit pas
        /// faire tomber l'armurerie.
        /// </summary>
        public bool TryGetWeapon(WeaponType weaponType, out WeaponDefinition weapon)
        {
            foreach (WeaponDefinition candidate in _weapons)
            {
                if (candidate != null && candidate.WeaponType == weaponType)
                {
                    weapon = candidate;
                    return true;
                }
            }

            weapon = null;
            return false;
        }

        /// <summary>
        /// Renseigne le catalogue par code. Utilisé par le générateur de montage et par les tests.
        /// </summary>
        public void Configure(IEnumerable<WeaponDefinition> weapons)
        {
            _weapons = new List<WeaponDefinition>(weapons);
        }
    }
}
