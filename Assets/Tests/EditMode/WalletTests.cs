using Donjon.Core.Economy;
using NUnit.Framework;

namespace Donjon.Tests.EditMode
{
    public class WalletTests
    {
        [Test]
        public void UneCagnotteNeuve_EstAZero()
        {
            Assert.AreEqual(0, new Wallet().Balance);
        }

        [Test]
        public void Crediter_AugmenteLeSolde()
        {
            Wallet wallet = new Wallet();

            Assert.IsTrue(wallet.TryCredit(350));

            Assert.AreEqual(350, wallet.Balance);
        }

        [Test]
        public void CrediterUnMontantNulOuNegatif_EstRefuse()
        {
            Wallet wallet = new Wallet(100);

            Assert.IsFalse(wallet.TryCredit(0));
            Assert.IsFalse(wallet.TryCredit(-50));
            Assert.AreEqual(100, wallet.Balance);
        }

        [Test]
        public void DebiterPlusQueLeSolde_EstRefuseEtLaisseLeSoldeIntact()
        {
            Wallet wallet = new Wallet(150);

            Assert.IsFalse(wallet.TryDebit(151));

            Assert.AreEqual(150, wallet.Balance);
        }

        [Test]
        public void DebiterExactementLeSolde_EstAccepte()
        {
            Wallet wallet = new Wallet(400);

            Assert.IsTrue(wallet.TryDebit(400));

            Assert.AreEqual(0, wallet.Balance);
        }

        [Test]
        public void AucuneSuiteDOperations_NeRendLeSoldeNegatif()
        {
            Wallet wallet = new Wallet(100);

            wallet.TryDebit(60);
            wallet.TryDebit(60);
            wallet.TryDebit(1000);
            wallet.TryCredit(-500);

            Assert.AreEqual(40, wallet.Balance);
            Assert.GreaterOrEqual(wallet.Balance, 0);
        }

        [Test]
        public void UnSoldeInitialNegatif_EstRameneAZero()
        {
            Assert.AreEqual(0, new Wallet(-999).Balance);
        }

        [Test]
        public void ChaqueVariation_EmetLEvenementAvecLeNouveauSolde()
        {
            Wallet wallet = new Wallet();
            int dernierSolde = -1;
            int emissions = 0;
            wallet.BalanceChanged += solde =>
            {
                dernierSolde = solde;
                emissions++;
            };

            wallet.TryCredit(200);
            wallet.TryDebit(50);
            wallet.TryDebit(10000);

            Assert.AreEqual(2, emissions);
            Assert.AreEqual(150, dernierSolde);
        }

        [Test]
        public void UnDebitGratuit_NeFaitPasVarierLeSolde()
        {
            Wallet wallet = new Wallet(100);
            int emissions = 0;
            wallet.BalanceChanged += _ => emissions++;

            Assert.IsTrue(wallet.TryDebit(0));

            Assert.AreEqual(100, wallet.Balance);
            Assert.AreEqual(0, emissions);
        }
    }
}
