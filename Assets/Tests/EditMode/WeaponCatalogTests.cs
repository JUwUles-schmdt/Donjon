using System.Collections.Generic;
using Donjon.Core.Combat;
using Donjon.Core.Economy;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    public class WeaponCatalogTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object asset in _created)
            {
                Object.DestroyImmediate(asset);
            }

            _created.Clear();
        }

        [Test]
        public void TryGetWeapon_RendLaDefinitionDuTypeDemande()
        {
            WeaponCatalog catalog = CreateCatalog(
                CreateWeapon(WeaponType.Epee),
                CreateWeapon(WeaponType.Massue));

            Assert.IsTrue(catalog.TryGetWeapon(WeaponType.Massue, out WeaponDefinition massue));
            Assert.AreEqual(WeaponType.Massue, massue.WeaponType);
        }

        [Test]
        public void TryGetWeapon_RendFauxQuandLeTypeEstAbsent()
        {
            WeaponCatalog catalog = CreateCatalog(CreateWeapon(WeaponType.Epee));

            Assert.IsFalse(catalog.TryGetWeapon(WeaponType.Rapiere, out WeaponDefinition rapiere));
            Assert.IsNull(rapiere);
        }

        [Test]
        public void TryGetWeapon_IgnoreLesEntreesNulles()
        {
            WeaponCatalog catalog = ScriptableObject.CreateInstance<WeaponCatalog>();
            _created.Add(catalog);
            catalog.Configure(new List<WeaponDefinition> { null, CreateWeapon(WeaponType.Rapiere), null });

            Assert.IsTrue(catalog.TryGetWeapon(WeaponType.Rapiere, out _));
            Assert.AreEqual(3, catalog.Weapons.Count);
        }

        private WeaponCatalog CreateCatalog(params WeaponDefinition[] weapons)
        {
            WeaponCatalog catalog = ScriptableObject.CreateInstance<WeaponCatalog>();
            _created.Add(catalog);
            catalog.Configure(weapons);
            return catalog;
        }

        private WeaponDefinition CreateWeapon(WeaponType weaponType)
        {
            WeaponDefinition weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            _created.Add(weapon);
            weapon.Configure(weaponType, DamageType.Tranchant, weaponType.ToString(), 10f, 1f, 2f);
            return weapon;
        }
    }
}
