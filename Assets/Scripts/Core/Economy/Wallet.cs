using System;

namespace Donjon.Core.Economy
{
    /// <summary>
    /// La cagnotte unique de l'équipe. Un seul solde, partagé par tous les joueurs,
    /// débité par n'importe quel achat quel qu'en soit l'acheteur.
    /// Aucune opération ne peut le rendre négatif.
    /// </summary>
    public class Wallet
    {
        private int _balance;

        public Wallet(int initialBalance = 0)
        {
            _balance = Math.Max(0, initialBalance);
        }

        public int Balance => _balance;

        /// <summary>Émis à chaque variation effective du solde, avec le nouveau solde.</summary>
        public event Action<int> BalanceChanged;

        public bool CanAfford(int amount) => amount >= 0 && _balance >= amount;

        /// <summary>
        /// Crédite la cagnotte. Un montant nul ou négatif est refusé plutôt que silencieusement
        /// absorbé : c'est le signe d'un barème mal renseigné, pas d'une situation de jeu.
        /// </summary>
        public bool TryCredit(int amount)
        {
            if (amount <= 0)
            {
                return false;
            }

            _balance += amount;
            BalanceChanged?.Invoke(_balance);
            return true;
        }

        /// <summary>
        /// Débite la cagnotte si elle couvre le montant. En cas de refus, le solde est laissé
        /// exactement tel qu'il était.
        /// </summary>
        public bool TryDebit(int amount)
        {
            if (amount < 0 || !CanAfford(amount))
            {
                return false;
            }

            if (amount == 0)
            {
                // Un palier gratuit ne fait pas varier le solde : rien à émettre.
                return true;
            }

            _balance -= amount;
            BalanceChanged?.Invoke(_balance);
            return true;
        }

        /// <summary>
        /// Restaure un solde relu depuis une sauvegarde. Un solde négatif sur le disque, corrompu
        /// ou bricolé, est ramené à zéro plutôt que rejeté : la partie reste jouable.
        /// </summary>
        internal void Restore(int balance)
        {
            _balance = Math.Max(0, balance);
            BalanceChanged?.Invoke(_balance);
        }
    }
}
