using System.Collections.Generic;

namespace Donjon.Core.Economy
{
    /// <summary>
    /// Le palier atteint sur chaque piste d'amélioration. Communs à toute l'équipe : un palier
    /// payé par un joueur est acquis pour tous ceux qui portent le type concerné.
    /// Toute piste démarre à son premier palier, gratuit et déjà acquis.
    /// </summary>
    public class UpgradeState
    {
        private readonly UpgradeCatalog _catalog;
        private readonly Dictionary<UpgradeKey, int> _tiers = new Dictionary<UpgradeKey, int>();

        public UpgradeState(UpgradeCatalog catalog)
        {
            _catalog = catalog;
        }

        /// <summary>
        /// Le palier atteint sur une piste, à partir de 1. Rend 0 pour une piste absente du
        /// catalogue, ce qui distingue « pas encore amélioré » de « n'existe pas ».
        /// </summary>
        public int GetTier(UpgradeKey key)
        {
            if (_catalog == null || !_catalog.TryGetTrack(key, out _))
            {
                return 0;
            }

            return _tiers.TryGetValue(key, out int tier) ? tier : UpgradeTrack.FirstTier;
        }

        public bool HasNextTier(UpgradeKey key)
        {
            int current = GetTier(key);
            return current > 0 && current < UpgradeTrack.TierCount;
        }

        /// <summary>
        /// Le prix du prochain palier d'une piste. Rend false quand le palier maximal est atteint,
        /// ce que le shop traduit par une ligne sans bouton d'achat.
        /// </summary>
        public bool TryGetNextTierPrice(UpgradeKey key, out int price)
        {
            price = 0;

            if (!HasNextTier(key) || !_catalog.TryGetTrack(key, out UpgradeTrack track))
            {
                return false;
            }

            UpgradeTier next = track.GetTier(GetTier(key) + 1);

            if (next == null)
            {
                return false;
            }

            price = next.Price;
            return true;
        }

        /// <summary>
        /// Fait passer une piste à son palier suivant, sans aucune notion d'argent : le débit est
        /// la responsabilité de <see cref="ProgressionState"/>, qui seul enchaîne les deux.
        /// </summary>
        public bool TryAdvance(UpgradeKey key)
        {
            if (!HasNextTier(key))
            {
                return false;
            }

            _tiers[key] = GetTier(key) + 1;
            return true;
        }

        /// <summary>Valeur apportée par le palier courant d'une piste : PV pour l'armure, dégâts pour une arme.</summary>
        public float GetCurrentValue(UpgradeKey key)
        {
            if (_catalog == null || !_catalog.TryGetTrack(key, out UpgradeTrack track))
            {
                return 0f;
            }

            UpgradeTier tier = track.GetTier(GetTier(key));
            return tier == null ? 0f : tier.Value;
        }

        /// <summary>Restaure un palier relu depuis une sauvegarde, en le bornant aux valeurs légales.</summary>
        internal void RestoreTier(UpgradeKey key, int tier)
        {
            if (_catalog == null || !_catalog.TryGetTrack(key, out _))
            {
                return;
            }

            if (tier < UpgradeTrack.FirstTier)
            {
                tier = UpgradeTrack.FirstTier;
            }
            else if (tier > UpgradeTrack.TierCount)
            {
                tier = UpgradeTrack.TierCount;
            }

            _tiers[key] = tier;
        }
    }
}
