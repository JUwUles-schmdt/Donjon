using System;
using System.Collections.Generic;
using UnityEngine;

namespace Donjon.Core.Economy
{
    /// <summary>
    /// Une piste d'amélioration : trois paliers achetés dans l'ordre, le premier gratuit.
    /// Chaque type d'arme possède la sienne, et l'armure possède la sienne.
    /// </summary>
    [Serializable]
    public class UpgradeTrack
    {
        /// <summary>Nombre de paliers de toute piste, premier palier gratuit compris.</summary>
        public const int TierCount = 3;

        /// <summary>Palier possédé au départ, sans achat ni débit.</summary>
        public const int FirstTier = 1;

        [SerializeField] private UpgradeKey _key;
        [SerializeField] private List<UpgradeTier> _tiers = new List<UpgradeTier>();

        public UpgradeTrack()
        {
        }

        public UpgradeTrack(UpgradeKey key, IEnumerable<UpgradeTier> tiers)
        {
            _key = key;
            _tiers = new List<UpgradeTier>(tiers);
        }

        public UpgradeKey Key => _key;

        public IReadOnlyList<UpgradeTier> Tiers => _tiers;

        /// <summary>Dernier palier atteignable, une fois la piste entièrement achetée.</summary>
        public int MaxTier => TierCount;

        /// <summary>
        /// Rend le palier demandé, numéroté à partir de 1. Un numéro hors bornes rend null
        /// plutôt qu'une exception, pour que l'appelant décide quoi en faire.
        /// </summary>
        public UpgradeTier GetTier(int tier)
        {
            if (tier < FirstTier || tier > _tiers.Count)
            {
                return null;
            }

            return _tiers[tier - FirstTier];
        }

        /// <summary>
        /// Vérifie la forme de la piste : trois paliers, le premier gratuit, les prix strictement croissants.
        /// Une piste mal formée est un défaut d'asset, pas une situation de jeu.
        /// </summary>
        public bool TryValidate(out string error)
        {
            if (_tiers.Count != TierCount)
            {
                error = $"La piste {_key} compte {_tiers.Count} paliers au lieu de {TierCount}.";
                return false;
            }

            for (int i = 0; i < _tiers.Count; i++)
            {
                if (_tiers[i] == null)
                {
                    error = $"La piste {_key} a un palier {i + FirstTier} non renseigné.";
                    return false;
                }
            }

            if (_tiers[0].Price != 0)
            {
                error = $"Le premier palier de la piste {_key} doit être gratuit, il coûte {_tiers[0].Price}.";
                return false;
            }

            for (int i = 1; i < _tiers.Count; i++)
            {
                if (_tiers[i].Price <= _tiers[i - 1].Price)
                {
                    error = $"Les prix de la piste {_key} ne sont pas strictement croissants au palier {i + FirstTier}.";
                    return false;
                }
            }

            error = null;
            return true;
        }
    }
}
