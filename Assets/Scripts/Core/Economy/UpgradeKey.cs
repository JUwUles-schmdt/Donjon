using System;
using UnityEngine;

namespace Donjon.Core.Economy
{
    /// <summary>
    /// Désigne une piste d'amélioration : soit l'armure, soit un type d'arme donné.
    /// Passer par une clé plutôt que par une énumération figée permet d'ajouter un type d'arme
    /// sans changer une seule signature de méthode.
    /// </summary>
    [Serializable]
    public struct UpgradeKey : IEquatable<UpgradeKey>
    {
        public const string ArmorId = "armure";
        public const string WeaponIdPrefix = "arme:";

        [SerializeField] private bool _isArmor;
        [SerializeField] private WeaponType _weaponType;

        private UpgradeKey(bool isArmor, WeaponType weaponType)
        {
            _isArmor = isArmor;
            _weaponType = weaponType;
        }

        /// <summary>La piste d'armure, unique et commune quel que soit l'équipement porté.</summary>
        public static UpgradeKey Armor => new UpgradeKey(true, default);

        public static UpgradeKey ForWeapon(WeaponType weaponType) => new UpgradeKey(false, weaponType);

        public bool IsArmor => _isArmor;

        /// <summary>Le type d'arme visé. N'a de sens que lorsque <see cref="IsArmor"/> est faux.</summary>
        public WeaponType WeaponType => _weaponType;

        /// <summary>
        /// Identifiant textuel stable, utilisé par la sauvegarde. Sa stabilité est ce qui permet
        /// à une sauvegarde ancienne de rester lisible quand un type d'arme est ajouté.
        /// </summary>
        public string Id => _isArmor ? ArmorId : WeaponIdPrefix + _weaponType;

        /// <summary>
        /// Relit un identifiant produit par <see cref="Id"/>. Un identifiant inconnu rend false
        /// plutôt qu'une exception, pour qu'une sauvegarde d'une version ultérieure reste relisible.
        /// </summary>
        public static bool TryParse(string id, out UpgradeKey key)
        {
            key = default;

            if (string.IsNullOrEmpty(id))
            {
                return false;
            }

            if (id == ArmorId)
            {
                key = Armor;
                return true;
            }

            if (!id.StartsWith(WeaponIdPrefix, StringComparison.Ordinal))
            {
                return false;
            }

            string weaponName = id.Substring(WeaponIdPrefix.Length);

            if (!Enum.TryParse(weaponName, out WeaponType weaponType) || !Enum.IsDefined(typeof(WeaponType), weaponType))
            {
                return false;
            }

            key = ForWeapon(weaponType);
            return true;
        }

        public bool Equals(UpgradeKey other) => _isArmor == other._isArmor && (_isArmor || _weaponType == other._weaponType);

        public override bool Equals(object obj) => obj is UpgradeKey other && Equals(other);

        public override int GetHashCode() => _isArmor ? -1 : (int)_weaponType;

        public override string ToString() => Id;

        public static bool operator ==(UpgradeKey left, UpgradeKey right) => left.Equals(right);

        public static bool operator !=(UpgradeKey left, UpgradeKey right) => !left.Equals(right);
    }
}
