using System;
using System.Collections.Generic;
using System.Text;
using Donjon.Core.Economy;
using Donjon.Core.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Une piste d'amélioration dans le shop : les paliers acquis, l'effet et le prix du prochain.
    /// Une ligne par piste du catalogue, armure comme types d'armes.
    /// </summary>
    public class UpgradeTrackRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text _nameLabel;
        [SerializeField] private TMP_Text _tiersLabel;
        [SerializeField] private TMP_Text _effectLabel;
        [SerializeField] private TMP_Text _priceLabel;
        [SerializeField] private Button _buyButton;

        private UpgradeKey _key;
        private ProgressionState _progression;
        private UpgradeCatalog _catalog;

        /// <summary>Émis quand l'utilisateur demande l'achat du prochain palier de cette piste.</summary>
        public event Action<UpgradeKey> PurchaseRequested;

        public UpgradeKey Key => _key;

        private void OnEnable()
        {
            if (_buyButton != null)
            {
                _buyButton.onClick.AddListener(OnBuyClicked);
            }
        }

        private void OnDisable()
        {
            if (_buyButton != null)
            {
                _buyButton.onClick.RemoveListener(OnBuyClicked);
            }
        }

        public void Bind(UpgradeKey key, ProgressionState progression, UpgradeCatalog catalog)
        {
            _key = key;
            _progression = progression;
            _catalog = catalog;
            Refresh();
        }

        public void Refresh()
        {
            if (_progression == null || _catalog == null)
            {
                return;
            }

            if (_nameLabel != null)
            {
                _nameLabel.text = _key.IsArmor ? "ARMURE" : _key.WeaponType.ToString().ToUpperInvariant();
            }

            int tier = _progression.Upgrades.GetTier(_key);

            if (_tiersLabel != null)
            {
                _tiersLabel.text = BuildTierGauge(tier);
            }

            bool hasNext = _progression.Upgrades.TryGetNextTierPrice(_key, out int price);

            if (_effectLabel != null)
            {
                _effectLabel.text = hasNext ? DescribeNextEffect(tier) : "palier maximal";
            }

            if (_priceLabel != null)
            {
                _priceLabel.text = hasNext ? price.ToString() : string.Empty;
            }

            if (_buyButton != null)
            {
                _buyButton.gameObject.SetActive(hasNext);
                _buyButton.interactable = hasNext
                    && _progression.HasHostAuthority
                    && _progression.Wallet.CanAfford(price);
            }
        }

        private string DescribeNextEffect(int currentTier)
        {
            if (!_catalog.TryGetTrack(_key, out UpgradeTrack track))
            {
                return string.Empty;
            }

            UpgradeTier next = track.GetTier(currentTier + 1);

            if (next == null)
            {
                return string.Empty;
            }

            if (_key.IsArmor)
            {
                return $"+{next.Value:0} PV max";
            }

            return DescribeWeaponTier(next.Value);
        }

        /// <summary>
        /// Ce qu'un palier apporte à l'arme de cette piste. Les trois n'achètent pas la même chose
        /// avec la même somme : annoncer « + tant de dégâts » pour toutes cacherait précisément ce
        /// qui distingue une pointe d'une masse, et donnerait à croire qu'améliorer la rapière ne
        /// sert à rien.
        /// </summary>
        private string DescribeWeaponTier(float tierPoints)
        {
            WeaponCatalog weapons = GameFlowController.Instance?.WeaponCatalog;

            if (weapons == null || !weapons.TryGetWeapon(_key.WeaponType, out WeaponDefinition weapon))
            {
                return $"+{tierPoints:0} dégâts";
            }

            List<string> gains = new List<string>();

            if (weapon.DamagePerTierPoint != 0f)
            {
                gains.Add($"+{tierPoints * weapon.DamagePerTierPoint:0} dégâts");
            }

            if (weapon.AttacksPerSecondPerTierPoint != 0f)
            {
                // Le signe est écrit en toutes lettres pour la massue : une cadence qui baisse est
                // le prix qu'elle fait payer, et l'acheteur doit le voir avant de payer.
                float rate = tierPoints * weapon.AttacksPerSecondPerTierPoint;
                gains.Add($"{(rate >= 0f ? "+" : string.Empty)}{rate:0.0} coup/s");
            }

            if (weapon.LifeStealPerTierPoint != 0f)
            {
                gains.Add($"{tierPoints * weapon.LifeStealPerTierPoint * 100f:0} % de vie volée");
            }

            return gains.Count == 0 ? "—" : string.Join(" · ", gains);
        }

        private string BuildTierGauge(int tier)
        {
            StringBuilder gauge = new StringBuilder();

            for (int i = UpgradeTrack.FirstTier; i <= UpgradeTrack.TierCount; i++)
            {
                gauge.Append(i <= tier ? '●' : '○');
                gauge.Append(' ');
            }

            return gauge.ToString().TrimEnd();
        }

        private void OnBuyClicked()
        {
            PurchaseRequested?.Invoke(_key);
        }
    }
}
