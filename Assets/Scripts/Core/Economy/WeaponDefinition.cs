using Donjon.Core.Combat;
using UnityEngine;

namespace Donjon.Core.Economy
{
    /// <summary>
    /// Les caractéristiques de base d'un type d'arme, avant application des paliers.
    /// C'est ce qui fait qu'épée, rapière et massue ne se jouent pas de la même façon.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponDefinition", menuName = "Donjon/Weapon Definition")]
    public class WeaponDefinition : ScriptableObject
    {
        [SerializeField] private WeaponType _weaponType;
        [SerializeField] private DamageType _damageType;
        [SerializeField] private string _displayName;
        [SerializeField] private float _baseDamage = 10f;
        [SerializeField] private float _attacksPerSecond = 1f;
        [SerializeField] private float _range = 2f;

        public WeaponType WeaponType => _weaponType;

        /// <summary>La nature des coups portés : l'épée tranche, la rapière perce, la massue assomme.</summary>
        public DamageType DamageType => _damageType;

        public string DisplayName => _displayName;

        /// <summary>Dégâts du premier palier, auxquels s'ajoute la valeur du palier atteint.</summary>
        public float BaseDamage => _baseDamage;

        public float AttacksPerSecond => _attacksPerSecond;

        /// <summary>Délai minimal entre deux frappes, déduit de la cadence.</summary>
        public float SecondsBetweenAttacks => _attacksPerSecond <= 0f ? 0f : 1f / _attacksPerSecond;

        public float Range => _range;

        /// <summary>
        /// Renseigne la définition par code. Utilisé par le générateur de montage et par les tests.
        /// </summary>
        public void Configure(
            WeaponType weaponType,
            DamageType damageType,
            string displayName,
            float baseDamage,
            float attacksPerSecond,
            float range)
        {
            _weaponType = weaponType;
            _damageType = damageType;
            _displayName = displayName;
            _baseDamage = baseDamage;
            _attacksPerSecond = attacksPerSecond;
            _range = range;
        }
    }
}
