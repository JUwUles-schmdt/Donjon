using System;
using System.Collections.Generic;
using Donjon.Core.Economy;
using UnityEngine;

namespace Donjon.Core.Save
{
    /// <summary>
    /// La forme sérialisée de la progression de l'équipe. Volontairement plate : JsonUtility ne
    /// sérialise ni les dictionnaires ni les types polymorphes, d'où deux tableaux parallèles
    /// plutôt qu'une table clé-valeur.
    /// </summary>
    [Serializable]
    public class SaveData
    {
        /// <summary>Version du format, à incrémenter dès qu'un champ change de sens.</summary>
        public const int CurrentVersion = 1;

        [SerializeField] private int _version = CurrentVersion;
        [SerializeField] private int _balance;
        [SerializeField] private string[] _trackIds = Array.Empty<string>();
        [SerializeField] private int[] _trackTiers = Array.Empty<int>();

        public int Version => _version;

        public int Balance => _balance;

        public IReadOnlyList<string> TrackIds => _trackIds;

        public IReadOnlyList<int> TrackTiers => _trackTiers;

        /// <summary>Capture l'état courant d'une progression.</summary>
        public static SaveData From(ProgressionState progression, UpgradeCatalog catalog)
        {
            SaveData data = new SaveData
            {
                _version = CurrentVersion,
                _balance = progression.Wallet.Balance
            };

            List<string> ids = new List<string>();
            List<int> tiers = new List<int>();

            if (catalog != null)
            {
                foreach (UpgradeTrack track in catalog.Tracks)
                {
                    if (track == null)
                    {
                        continue;
                    }

                    ids.Add(track.Key.Id);
                    tiers.Add(progression.Upgrades.GetTier(track.Key));
                }
            }

            data._trackIds = ids.ToArray();
            data._trackTiers = tiers.ToArray();
            return data;
        }

        /// <summary>
        /// Applique la sauvegarde à une progression. Une piste inconnue du catalogue courant est
        /// ignorée sans erreur : c'est ce qui permet d'ajouter ou de retirer un type d'arme sans
        /// invalider les sauvegardes existantes.
        /// </summary>
        public void ApplyTo(ProgressionState progression)
        {
            progression.Wallet.Restore(_balance);

            if (_trackIds == null || _trackTiers == null)
            {
                return;
            }

            int count = Math.Min(_trackIds.Length, _trackTiers.Length);

            for (int i = 0; i < count; i++)
            {
                if (UpgradeKey.TryParse(_trackIds[i], out UpgradeKey key))
                {
                    progression.Upgrades.RestoreTier(key, _trackTiers[i]);
                }
            }
        }
    }
}
