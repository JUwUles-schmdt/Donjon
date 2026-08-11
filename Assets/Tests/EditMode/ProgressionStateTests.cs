using System.Text.RegularExpressions;
using Donjon.Core.Combat;
using Donjon.Core.Economy;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Donjon.Tests.EditMode
{
    public class ProgressionStateTests
    {
        private UpgradeCatalog _catalog;
        private WeaponDefinition _epee;
        private WeaponDefinition _massue;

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

            _epee = ScriptableObject.CreateInstance<WeaponDefinition>();
            _epee.Configure(WeaponType.Epee, DamageType.Tranchant, "Épée", 10f, 1.5f, 2f);

            _massue = ScriptableObject.CreateInstance<WeaponDefinition>();
            _massue.Configure(WeaponType.Massue, DamageType.Contondant, "Massue", 18f, 0.7f, 1.8f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_catalog);
            Object.DestroyImmediate(_epee);
            Object.DestroyImmediate(_massue);
        }

        [Test]
        public void UnAchatAbouti_DebiteLaCagnotteEtAcquiertLePalier()
        {
            ProgressionState progression = new ProgressionState(_catalog);
            progression.TryGrantReward(350);

            Assert.IsTrue(progression.TryPurchaseNextTier(UpgradeKey.ForWeapon(WeaponType.Epee), out PurchaseRefusal refus));

            Assert.AreEqual(PurchaseRefusal.Aucun, refus);
            Assert.AreEqual(200, progression.Wallet.Balance);
            Assert.AreEqual(2, progression.Upgrades.GetTier(UpgradeKey.ForWeapon(WeaponType.Epee)));
        }

        [Test]
        public void UnAchatRefuseFauteDeSolde_NeChangeNiLaCagnotteNiLesPaliers()
        {
            ProgressionState progression = new ProgressionState(_catalog);
            progression.TryGrantReward(100);

            Assert.IsFalse(progression.TryPurchaseNextTier(UpgradeKey.Armor, out PurchaseRefusal refus));

            Assert.AreEqual(PurchaseRefusal.SoldeInsuffisant, refus);
            StringAssert.Contains("manque 100", progression.Describe(UpgradeKey.Armor, refus));
            Assert.AreEqual(100, progression.Wallet.Balance);
            Assert.AreEqual(UpgradeTrack.FirstTier, progression.Upgrades.GetTier(UpgradeKey.Armor));
        }

        [Test]
        public void UnAchatAuPalierMaximal_EstRefuse()
        {
            ProgressionState progression = new ProgressionState(_catalog);
            progression.TryGrantReward(10000);
            progression.TryPurchaseNextTier(UpgradeKey.Armor, out _);
            progression.TryPurchaseNextTier(UpgradeKey.Armor, out _);

            Assert.IsFalse(progression.TryPurchaseNextTier(UpgradeKey.Armor, out PurchaseRefusal refus));

            Assert.AreEqual(PurchaseRefusal.PalierMaximal, refus);
        }

        [Test]
        public void UnAchatDemandeParUnNonHote_EstRefuse()
        {
            ProgressionState progression = new ProgressionState(_catalog, () => false);

            LogAssert.Expect(LogType.Warning, new Regex(".*autorité hôte absente.*"));
            Assert.IsFalse(progression.TryPurchaseNextTier(UpgradeKey.Armor, out PurchaseRefusal refus));

            Assert.AreEqual(PurchaseRefusal.AutoriteHote, refus);
            Assert.AreEqual(UpgradeTrack.FirstTier, progression.Upgrades.GetTier(UpgradeKey.Armor));
        }

        [Test]
        public void UnVersementDemandeParUnNonHote_EstRefuse()
        {
            ProgressionState progression = new ProgressionState(_catalog, () => false);

            LogAssert.Expect(LogType.Warning, new Regex(".*autorité hôte absente.*"));
            Assert.IsFalse(progression.TryGrantReward(350));

            Assert.AreEqual(0, progression.Wallet.Balance);
        }

        [Test]
        public void AmeliorerUnTypeDArme_NAugmenteQueSesDegats()
        {
            ProgressionState progression = new ProgressionState(_catalog);
            progression.TryGrantReward(1000);
            float massueAvant = progression.GetWeaponDamage(_massue);

            progression.TryPurchaseNextTier(UpgradeKey.ForWeapon(WeaponType.Epee), out _);

            Assert.AreEqual(15f, progression.GetWeaponDamage(_epee));
            Assert.AreEqual(massueAvant, progression.GetWeaponDamage(_massue));
        }

        [Test]
        public void DeuxTypesDArmes_InfligentDesDegatsDifferents()
        {
            ProgressionState progression = new ProgressionState(_catalog);

            Assert.AreNotEqual(progression.GetWeaponDamage(_epee), progression.GetWeaponDamage(_massue));
        }

        [Test]
        public void AmeliorerLArmure_AugmenteLesPointsDeVieMaximum()
        {
            ProgressionState progression = new ProgressionState(_catalog);
            progression.TryGrantReward(1000);
            float avant = progression.GetMaxHealth(100f);

            progression.TryPurchaseNextTier(UpgradeKey.Armor, out _);

            Assert.AreEqual(avant + 25f, progression.GetMaxHealth(100f));
        }

        [Test]
        public void UnAchatAbouti_EmetLEvenement()
        {
            ProgressionState progression = new ProgressionState(_catalog);
            progression.TryGrantReward(200);
            UpgradeKey recue = default;
            int emissions = 0;
            progression.UpgradePurchased += key =>
            {
                recue = key;
                emissions++;
            };

            progression.TryPurchaseNextTier(UpgradeKey.ForWeapon(WeaponType.Epee), out _);
            progression.TryPurchaseNextTier(UpgradeKey.Armor, out _);

            Assert.AreEqual(1, emissions);
            Assert.AreEqual(UpgradeKey.ForWeapon(WeaponType.Epee), recue);
        }

        [Test]
        public void UnePisteInconnue_EstRefusee()
        {
            ProgressionState progression = new ProgressionState(_catalog);
            progression.TryGrantReward(1000);

            Assert.IsFalse(progression.TryPurchaseNextTier(UpgradeKey.ForWeapon(WeaponType.Rapiere), out PurchaseRefusal refus));

            Assert.AreEqual(PurchaseRefusal.PisteInconnue, refus);
        }

        [Test]
        public void UnClient_AdopteLaCagnotteEtLesPaliersDeLHote()
        {
            ProgressionState client = new ProgressionState(_catalog, () => false);

            client.AdoptHostBalance(750);
            client.AdoptHostTier(UpgradeKey.ForWeapon(WeaponType.Epee), 3);

            Assert.AreEqual(750, client.Wallet.Balance);
            Assert.AreEqual(3, client.Upgrades.GetTier(UpgradeKey.ForWeapon(WeaponType.Epee)));
        }

        [Test]
        public void LHote_NAdopteRienDePersonne()
        {
            ProgressionState hote = new ProgressionState(_catalog);
            hote.TryGrantReward(200);

            hote.AdoptHostBalance(9999);
            hote.AdoptHostTier(UpgradeKey.Armor, 3);

            Assert.AreEqual(200, hote.Wallet.Balance);
            Assert.AreEqual(UpgradeTrack.FirstTier, hote.Upgrades.GetTier(UpgradeKey.Armor));
        }
    }
}
