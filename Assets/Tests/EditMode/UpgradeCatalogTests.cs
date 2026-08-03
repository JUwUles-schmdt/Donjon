using System.Collections.Generic;
using Donjon.Core.Economy;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    public class UpgradeCatalogTests
    {
        private UpgradeCatalog _catalog;

        [TearDown]
        public void TearDown()
        {
            if (_catalog != null)
            {
                Object.DestroyImmediate(_catalog);
                _catalog = null;
            }
        }

        [Test]
        public void Catalogue_RendLesQuatrePistesAttendues()
        {
            _catalog = CreateStandardCatalog();

            Assert.AreEqual(4, _catalog.Tracks.Count);
            Assert.IsTrue(_catalog.TryGetTrack(UpgradeKey.Armor, out _));
            Assert.IsTrue(_catalog.TryGetTrack(UpgradeKey.ForWeapon(WeaponType.Epee), out _));
            Assert.IsTrue(_catalog.TryGetTrack(UpgradeKey.ForWeapon(WeaponType.Rapiere), out _));
            Assert.IsTrue(_catalog.TryGetTrack(UpgradeKey.ForWeapon(WeaponType.Massue), out _));
        }

        [Test]
        public void ChaquePiste_ADeuxPaliersPayantsApresUnPremierGratuit()
        {
            _catalog = CreateStandardCatalog();

            foreach (UpgradeTrack track in _catalog.Tracks)
            {
                Assert.AreEqual(UpgradeTrack.TierCount, track.Tiers.Count, $"piste {track.Key}");
                Assert.AreEqual(0, track.GetTier(1).Price, $"piste {track.Key}");
                Assert.Greater(track.GetTier(2).Price, track.GetTier(1).Price, $"piste {track.Key}");
                Assert.Greater(track.GetTier(3).Price, track.GetTier(2).Price, $"piste {track.Key}");
            }
        }

        [Test]
        public void Catalogue_PorteLesPrixDuSpec()
        {
            _catalog = CreateStandardCatalog();

            _catalog.TryGetTrack(UpgradeKey.Armor, out UpgradeTrack armure);
            Assert.AreEqual(200, armure.GetTier(2).Price);
            Assert.AreEqual(1500, armure.GetTier(3).Price);

            _catalog.TryGetTrack(UpgradeKey.ForWeapon(WeaponType.Epee), out UpgradeTrack epee);
            Assert.AreEqual(150, epee.GetTier(2).Price);
            Assert.AreEqual(400, epee.GetTier(3).Price);
        }

        [Test]
        public void Validate_SignaleUnePisteQuiNaPasTroisPaliers()
        {
            _catalog = CreateCatalog(new UpgradeTrack(UpgradeKey.Armor, new[] { new UpgradeTier(0, 100f), new UpgradeTier(200, 150f) }));

            IReadOnlyList<string> errors = _catalog.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("2 paliers", errors[0]);
        }

        [Test]
        public void Validate_SignaleUnPremierPalierPayant()
        {
            _catalog = CreateCatalog(Track(UpgradeKey.Armor, 50, 200, 1500));

            IReadOnlyList<string> errors = _catalog.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("gratuit", errors[0]);
        }

        [Test]
        public void Validate_SignaleDesPrixQuiNeCroissentPas()
        {
            _catalog = CreateCatalog(Track(UpgradeKey.Armor, 0, 1500, 200));

            IReadOnlyList<string> errors = _catalog.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("croissants", errors[0]);
        }

        [Test]
        public void Validate_SignaleUneCleDeclareeDeuxFois()
        {
            _catalog = CreateCatalog(
                Track(UpgradeKey.Armor, 0, 200, 1500),
                Track(UpgradeKey.Armor, 0, 200, 1500));

            IReadOnlyList<string> errors = _catalog.Validate();

            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("plus d'une fois", errors[0]);
        }

        [Test]
        public void Validate_NeSignaleRienSurUnCatalogueBienForme()
        {
            _catalog = CreateStandardCatalog();

            Assert.IsEmpty(_catalog.Validate());
        }

        [Test]
        public void TryGetTrack_RendFauxSurUneCleAbsente()
        {
            _catalog = CreateCatalog(Track(UpgradeKey.Armor, 0, 200, 1500));

            Assert.IsFalse(_catalog.TryGetTrack(UpgradeKey.ForWeapon(WeaponType.Massue), out UpgradeTrack track));
            Assert.IsNull(track);
        }

        private UpgradeCatalog CreateStandardCatalog()
        {
            return CreateCatalog(
                Track(UpgradeKey.Armor, 0, 200, 1500),
                Track(UpgradeKey.ForWeapon(WeaponType.Epee), 0, 150, 400),
                Track(UpgradeKey.ForWeapon(WeaponType.Rapiere), 0, 150, 400),
                Track(UpgradeKey.ForWeapon(WeaponType.Massue), 0, 150, 400));
        }

        private UpgradeCatalog CreateCatalog(params UpgradeTrack[] tracks)
        {
            UpgradeCatalog catalog = ScriptableObject.CreateInstance<UpgradeCatalog>();
            catalog.Configure(tracks);
            return catalog;
        }

        private static UpgradeTrack Track(UpgradeKey key, int firstPrice, int secondPrice, int thirdPrice)
        {
            return new UpgradeTrack(key, new[]
            {
                new UpgradeTier(firstPrice, 0f),
                new UpgradeTier(secondPrice, 10f),
                new UpgradeTier(thirdPrice, 25f)
            });
        }
    }
}
