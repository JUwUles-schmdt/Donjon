using Donjon.Core.Economy;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    public class UpgradeStateTests
    {
        private UpgradeCatalog _catalog;
        private UpgradeState _upgrades;

        [SetUp]
        public void SetUp()
        {
            _catalog = ScriptableObject.CreateInstance<UpgradeCatalog>();
            _catalog.Configure(new[]
            {
                new UpgradeTrack(UpgradeKey.Armor, new[] { new UpgradeTier(0, 0f), new UpgradeTier(200, 25f), new UpgradeTier(1500, 100f) }),
                new UpgradeTrack(UpgradeKey.ForWeapon(WeaponType.Epee), new[] { new UpgradeTier(0, 0f), new UpgradeTier(150, 5f), new UpgradeTier(400, 15f) }),
                new UpgradeTrack(UpgradeKey.ForWeapon(WeaponType.Massue), new[] { new UpgradeTier(0, 0f), new UpgradeTier(150, 8f), new UpgradeTier(400, 20f) })
            });

            _upgrades = new UpgradeState(_catalog);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void ToutePiste_DemarreAuPremierPalierSansAchat()
        {
            Assert.AreEqual(UpgradeTrack.FirstTier, _upgrades.GetTier(UpgradeKey.Armor));
            Assert.AreEqual(UpgradeTrack.FirstTier, _upgrades.GetTier(UpgradeKey.ForWeapon(WeaponType.Epee)));
        }

        [Test]
        public void UnePisteAbsenteDuCatalogue_RendZero()
        {
            Assert.AreEqual(0, _upgrades.GetTier(UpgradeKey.ForWeapon(WeaponType.Rapiere)));
        }

        [Test]
        public void LePrixDuProchainPalier_EstCeluiDuPalierSuivantDeLaPiste()
        {
            Assert.IsTrue(_upgrades.TryGetNextTierPrice(UpgradeKey.Armor, out int prix));

            Assert.AreEqual(200, prix);
        }

        [Test]
        public void AvancerDUnPalier_ChangeLePrixDuSuivant()
        {
            _upgrades.TryAdvance(UpgradeKey.Armor);

            Assert.IsTrue(_upgrades.TryGetNextTierPrice(UpgradeKey.Armor, out int prix));
            Assert.AreEqual(1500, prix);
        }

        [Test]
        public void AuPalierMaximal_PlusAucunPrixNEstProposeEtToutAchatEstRefuse()
        {
            _upgrades.TryAdvance(UpgradeKey.Armor);
            _upgrades.TryAdvance(UpgradeKey.Armor);

            Assert.AreEqual(UpgradeTrack.TierCount, _upgrades.GetTier(UpgradeKey.Armor));
            Assert.IsFalse(_upgrades.HasNextTier(UpgradeKey.Armor));
            Assert.IsFalse(_upgrades.TryGetNextTierPrice(UpgradeKey.Armor, out _));
            Assert.IsFalse(_upgrades.TryAdvance(UpgradeKey.Armor));
        }

        [Test]
        public void AvancerUnePiste_NeToucheAAucuneAutre()
        {
            _upgrades.TryAdvance(UpgradeKey.ForWeapon(WeaponType.Epee));

            Assert.AreEqual(2, _upgrades.GetTier(UpgradeKey.ForWeapon(WeaponType.Epee)));
            Assert.AreEqual(UpgradeTrack.FirstTier, _upgrades.GetTier(UpgradeKey.ForWeapon(WeaponType.Massue)));
            Assert.AreEqual(UpgradeTrack.FirstTier, _upgrades.GetTier(UpgradeKey.Armor));
        }

        [Test]
        public void LaValeurCourante_SuitLePalierAtteint()
        {
            UpgradeKey epee = UpgradeKey.ForWeapon(WeaponType.Epee);

            Assert.AreEqual(0f, _upgrades.GetCurrentValue(epee));

            _upgrades.TryAdvance(epee);
            Assert.AreEqual(5f, _upgrades.GetCurrentValue(epee));

            _upgrades.TryAdvance(epee);
            Assert.AreEqual(15f, _upgrades.GetCurrentValue(epee));
        }

        [Test]
        public void AvancerUnePisteInconnue_EstRefuse()
        {
            Assert.IsFalse(_upgrades.TryAdvance(UpgradeKey.ForWeapon(WeaponType.Rapiere)));
        }
    }
}
