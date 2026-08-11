using System;
using UnityEngine;

namespace Donjon.Core.Economy
{
    /// <summary>
    /// La progression de l'équipe : sa cagnotte et ses paliers. C'est le seul point de mutation
    /// de l'état commun, et le seul endroit où l'autorité de l'hôte est vérifiée. Le jour où
    /// Photon Fusion arrive, c'est ce garde qui devient une vérification d'autorité réseau,
    /// sans que le reste de l'économie bouge.
    /// </summary>
    public class ProgressionState
    {
        private readonly UpgradeCatalog _catalog;
        private readonly Func<bool> _hasHostAuthority;

        public ProgressionState(UpgradeCatalog catalog, Func<bool> hasHostAuthority = null)
        {
            _catalog = catalog;
            // Sans fournisseur d'autorité, on est hors session (montage, test unitaire) :
            // la progression se comporte comme si elle était hébergée localement.
            _hasHostAuthority = hasHostAuthority ?? (() => true);
            Wallet = new Wallet();
            Upgrades = new UpgradeState(catalog);
        }

        public Wallet Wallet { get; }

        public UpgradeState Upgrades { get; }

        public bool HasHostAuthority => _hasHostAuthority();

        /// <summary>Émis après tout achat abouti, pour que le shop et les statistiques se rafraîchissent.</summary>
        public event Action<UpgradeKey> UpgradePurchased;

        /// <summary>
        /// Émis après tout versement abouti. Avec <see cref="UpgradePurchased"/>, ce sont les deux
        /// seuls moments où la progression doit être écrite sur le disque : jamais à chaque image.
        /// </summary>
        public event Action<int> RewardGranted;

        /// <summary>
        /// Achète le palier suivant d'une piste. Opération atomique : elle vérifie l'autorité,
        /// la piste, puis le solde, et n'applique le débit et le palier que si tout passe.
        /// Un refus laisse la cagnotte et tous les paliers exactement dans leur état antérieur.
        ///
        /// Le refus sort en code et non en phrase parce qu'il voyage : c'est l'hôte qui arbitre les
        /// achats de toute l'équipe, et sa réponse doit revenir au demandeur.
        /// </summary>
        public bool TryPurchaseNextTier(UpgradeKey key, out PurchaseRefusal refusal)
        {
            if (!HasHostAuthority)
            {
                refusal = PurchaseRefusal.AutoriteHote;
                Debug.LogWarning($"ProgressionState : achat de {key} refusé, autorité hôte absente.");
                return false;
            }

            if (_catalog == null || !_catalog.TryGetTrack(key, out _))
            {
                refusal = PurchaseRefusal.PisteInconnue;
                return false;
            }

            if (!Upgrades.TryGetNextTierPrice(key, out int price))
            {
                refusal = PurchaseRefusal.PalierMaximal;
                return false;
            }

            if (!Wallet.CanAfford(price))
            {
                refusal = PurchaseRefusal.SoldeInsuffisant;
                return false;
            }

            if (!Wallet.TryDebit(price))
            {
                refusal = PurchaseRefusal.OperationEchouee;
                return false;
            }

            if (!Upgrades.TryAdvance(key))
            {
                // Ne devrait pas arriver : le prix vient d'être obtenu pour ce même palier.
                // On rembourse plutôt que de laisser l'équipe payer pour rien.
                Wallet.TryCredit(price);
                refusal = PurchaseRefusal.OperationEchouee;
                return false;
            }

            refusal = PurchaseRefusal.Aucun;
            UpgradePurchased?.Invoke(key);
            return true;
        }

        /// <summary>
        /// Met un refus en phrase, avec ce que cette machine sait de la piste : le prix manquant est
        /// calculé ici et non transporté, parce qu'il se relit dans le catalogue et la cagnotte que
        /// l'on a déjà sous la main.
        /// </summary>
        public string Describe(UpgradeKey key, PurchaseRefusal refusal)
        {
            switch (refusal)
            {
                case PurchaseRefusal.Aucun:
                    return null;

                case PurchaseRefusal.AutoriteHote:
                    return "Seul l'hôte de la session peut acheter une amélioration.";

                case PurchaseRefusal.PisteInconnue:
                    return "Cette amélioration n'existe pas.";

                case PurchaseRefusal.PalierMaximal:
                    return "Palier maximal déjà atteint.";

                case PurchaseRefusal.SoldeInsuffisant:
                    return Upgrades.TryGetNextTierPrice(key, out int price)
                        ? $"Il manque {price - Wallet.Balance} pour ce palier."
                        : "La cagnotte ne couvre pas ce palier.";

                default:
                    return "L'amélioration n'a pas pu être appliquée.";
            }
        }

        /// <summary>
        /// Adopte la cagnotte que l'hôte tient. Sans effet chez l'hôte lui-même, et donc hors ligne :
        /// il n'a personne de qui tenir son solde, et un chemin qui pourrait l'écrire sans passer par
        /// <see cref="TryGrantReward"/> ou <see cref="TryPurchaseNextTier"/> ferait de cette classe
        /// autre chose que le point de passage unique qu'elle est.
        /// </summary>
        public void AdoptHostBalance(int balance)
        {
            if (HasHostAuthority)
            {
                return;
            }

            Wallet.Restore(balance);
        }

        /// <summary>Adopte un palier tel que l'hôte le tient. Sans effet chez l'hôte, comme ci-dessus.</summary>
        public void AdoptHostTier(UpgradeKey key, int tier)
        {
            if (HasHostAuthority)
            {
                return;
            }

            Upgrades.RestoreTier(key, tier);
        }

        /// <summary>Verse la récompense d'un niveau réussi. Réservée à l'hôte, comme tout gain.</summary>
        public bool TryGrantReward(int amount)
        {
            if (!HasHostAuthority)
            {
                Debug.LogWarning($"ProgressionState : versement de {amount} refusé, autorité hôte absente.");
                return false;
            }

            if (!Wallet.TryCredit(amount))
            {
                return false;
            }

            RewardGranted?.Invoke(amount);
            return true;
        }

        /// <summary>
        /// Les dégâts courants d'un type d'arme : sa valeur de base, majorée du palier atteint
        /// sur la piste de ce type. Améliorer un type ne touche pas aux autres.
        /// </summary>
        public float GetWeaponDamage(WeaponDefinition weapon)
        {
            if (weapon == null)
            {
                return 0f;
            }

            return weapon.BaseDamage + TierPoints(weapon) * weapon.DamagePerTierPoint;
        }

        /// <summary>
        /// La cadence courante d'un type d'arme. Bornée par le bas : une arme qui s'alourdit à
        /// chaque palier finirait par ne plus frapper du tout, et un achat ne doit jamais rendre
        /// une arme inutilisable.
        /// </summary>
        public float GetWeaponAttacksPerSecond(WeaponDefinition weapon)
        {
            if (weapon == null)
            {
                return 0f;
            }

            return Mathf.Max(0.1f, weapon.AttacksPerSecond + TierPoints(weapon) * weapon.AttacksPerSecondPerTierPoint);
        }

        /// <summary>
        /// La part des dégâts qu'un type d'arme rend en points de vie, de 0 à 1. Nulle pour qui
        /// n'a pas cette propriété, quel que soit le palier atteint.
        /// </summary>
        public float GetWeaponLifeSteal(WeaponDefinition weapon)
        {
            if (weapon == null)
            {
                return 0f;
            }

            return Mathf.Clamp01(TierPoints(weapon) * weapon.LifeStealPerTierPoint);
        }

        /// <summary>La force du palier atteint sur la piste de ce type d'arme.</summary>
        private float TierPoints(WeaponDefinition weapon)
        {
            return Upgrades.GetCurrentValue(UpgradeKey.ForWeapon(weapon.WeaponType));
        }

        /// <summary>Les points de vie maximum courants : la base du joueur, majorée du palier d'armure.</summary>
        public float GetMaxHealth(float baseMaxHealth)
        {
            return baseMaxHealth + Upgrades.GetCurrentValue(UpgradeKey.Armor);
        }
    }
}
