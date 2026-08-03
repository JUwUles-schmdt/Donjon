using System;
using System.IO;
using System.Text.RegularExpressions;
using Donjon.Core.Economy;
using Donjon.Core.Save;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Donjon.Tests.EditMode
{
    public class SaveRepositoryTests
    {
        private string _filePath;
        private SaveRepository _repository;
        private UpgradeCatalog _catalog;

        [SetUp]
        public void SetUp()
        {
            _filePath = Path.Combine(Application.temporaryCachePath, "donjon-tests", $"{Guid.NewGuid():N}.json");
            _repository = new SaveRepository(_filePath);

            _catalog = ScriptableObject.CreateInstance<UpgradeCatalog>();
            _catalog.Configure(new[]
            {
                new UpgradeTrack(UpgradeKey.Armor, new[] { new UpgradeTier(0, 0f), new UpgradeTier(200, 25f), new UpgradeTier(1500, 100f) }),
                new UpgradeTrack(UpgradeKey.ForWeapon(WeaponType.Epee), new[] { new UpgradeTier(0, 0f), new UpgradeTier(150, 5f), new UpgradeTier(400, 15f) }),
                new UpgradeTrack(UpgradeKey.ForWeapon(WeaponType.Massue), new[] { new UpgradeTier(0, 0f), new UpgradeTier(150, 8f), new UpgradeTier(400, 20f) })
            });
        }

        [TearDown]
        public void TearDown()
        {
            _repository.Delete();
            // Qualifié : ce fichier importe System et UnityEngine, où Object est ambigu.
            UnityEngine.Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void UnAllerRetourDisque_RestitueLeSoldeEtLesPaliers()
        {
            ProgressionState source = new ProgressionState(_catalog);
            source.TryGrantReward(2000);
            source.TryPurchaseNextTier(UpgradeKey.Armor, out _);
            source.TryPurchaseNextTier(UpgradeKey.ForWeapon(WeaponType.Epee), out _);
            source.TryPurchaseNextTier(UpgradeKey.ForWeapon(WeaponType.Epee), out _);

            Assert.IsTrue(_repository.TrySave(SaveData.From(source, _catalog)));

            ProgressionState relue = new ProgressionState(_catalog);
            Assert.IsTrue(_repository.TryLoad(out SaveData data));
            data.ApplyTo(relue);

            Assert.AreEqual(source.Wallet.Balance, relue.Wallet.Balance);
            Assert.AreEqual(2, relue.Upgrades.GetTier(UpgradeKey.Armor));
            Assert.AreEqual(3, relue.Upgrades.GetTier(UpgradeKey.ForWeapon(WeaponType.Epee)));
            Assert.AreEqual(UpgradeTrack.FirstTier, relue.Upgrades.GetTier(UpgradeKey.ForWeapon(WeaponType.Massue)));
        }

        [Test]
        public void UnFichierAbsent_RendUneProgressionNeuve()
        {
            Assert.IsFalse(_repository.Exists);
            Assert.IsFalse(_repository.TryLoad(out SaveData data));
            Assert.IsNull(data);
        }

        [Test]
        public void UnFichierVide_RendUneProgressionNeuveSansPlanter()
        {
            EcrireBrut(string.Empty);

            LogAssert.Expect(LogType.Warning, new Regex(".*est vide.*"));

            Assert.IsFalse(_repository.TryLoad(out _));
        }

        [Test]
        public void UnFichierCorrompu_RendUneProgressionNeuveSansPlanter()
        {
            EcrireBrut("{ ceci n'est pas du json ]");

            LogAssert.Expect(LogType.Warning, new Regex(".*illisible.*"));

            Assert.IsFalse(_repository.TryLoad(out _));
        }

        [Test]
        public void UnePisteInconnue_EstIgnoreeSansToucherAuxAutres()
        {
            EcrireBrut("{\"_version\":1,\"_balance\":500,\"_trackIds\":[\"armure\",\"arme:Hallebarde\"],\"_trackTiers\":[3,2]}");

            Assert.IsTrue(_repository.TryLoad(out SaveData data));

            ProgressionState progression = new ProgressionState(_catalog);
            data.ApplyTo(progression);

            Assert.AreEqual(500, progression.Wallet.Balance);
            Assert.AreEqual(3, progression.Upgrades.GetTier(UpgradeKey.Armor));
            Assert.AreEqual(UpgradeTrack.FirstTier, progression.Upgrades.GetTier(UpgradeKey.ForWeapon(WeaponType.Epee)));
        }

        [Test]
        public void UnPalierHorsBornes_EstRameneDansLesBornes()
        {
            EcrireBrut("{\"_version\":1,\"_balance\":0,\"_trackIds\":[\"armure\",\"arme:Epee\"],\"_trackTiers\":[99,-4]}");

            Assert.IsTrue(_repository.TryLoad(out SaveData data));

            ProgressionState progression = new ProgressionState(_catalog);
            data.ApplyTo(progression);

            Assert.AreEqual(UpgradeTrack.TierCount, progression.Upgrades.GetTier(UpgradeKey.Armor));
            Assert.AreEqual(UpgradeTrack.FirstTier, progression.Upgrades.GetTier(UpgradeKey.ForWeapon(WeaponType.Epee)));
        }

        [Test]
        public void UnSoldeNegatifSurLeDisque_EstRameneAZero()
        {
            EcrireBrut("{\"_version\":1,\"_balance\":-750,\"_trackIds\":[],\"_trackTiers\":[]}");

            Assert.IsTrue(_repository.TryLoad(out SaveData data));

            ProgressionState progression = new ProgressionState(_catalog);
            data.ApplyTo(progression);

            Assert.AreEqual(0, progression.Wallet.Balance);
        }

        [Test]
        public void LaSauvegarde_PorteLaVersionDuFormat()
        {
            ProgressionState source = new ProgressionState(_catalog);

            _repository.TrySave(SaveData.From(source, _catalog));
            _repository.TryLoad(out SaveData data);

            Assert.AreEqual(SaveData.CurrentVersion, data.Version);
        }

        private void EcrireBrut(string contenu)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(_filePath));
            File.WriteAllText(_filePath, contenu);
        }
    }
}
