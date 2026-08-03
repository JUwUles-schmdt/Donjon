using System.Collections.Generic;
using Donjon.Core.Economy;
using Donjon.Core.Flow;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Le shop du hub. Ses lignes sont produites à partir du catalogue et non codées en dur :
    /// ajouter un type d'arme y ajoute sa piste sans qu'une ligne de ce panneau change.
    /// </summary>
    public class ShopPanel : MonoBehaviour
    {
        [SerializeField] private UpgradeTrackRow _rowTemplate;
        [SerializeField] private Transform _rowsRoot;
        [SerializeField] private TMP_Text _balanceLabel;
        [SerializeField] private TMP_Text _messageLabel;
        [SerializeField] private Button _closeButton;

        private readonly List<UpgradeTrackRow> _rows = new List<UpgradeTrackRow>();
        private ProgressionState _progression;
        private UpgradeCatalog _catalog;
        private bool _isBuilt;

        private static int s_openPanels;

        public bool IsOpen => gameObject.activeSelf;

        /// <summary>
        /// Vrai tant qu'un panneau est ouvert. Le déplacement s'en sert pour ne pas faire pivoter
        /// la caméra ni reverrouiller le curseur pendant qu'on clique dans une interface.
        /// </summary>
        public static bool IsAnyOpen => s_openPanels > 0;

        private void OnEnable()
        {
            s_openPanels++;

            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(Close);
            }

            BuildRows();
            RefreshAll();
        }

        private void OnDisable()
        {
            s_openPanels = Mathf.Max(0, s_openPanels - 1);

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(Close);
            }

            if (_progression != null)
            {
                _progression.Wallet.BalanceChanged -= OnBalanceChanged;
            }
        }

        public void Open()
        {
            gameObject.SetActive(true);
        }

        public void Close()
        {
            gameObject.SetActive(false);
        }

        private void BuildRows()
        {
            GameFlowController flow = GameFlowController.Instance;
            _progression = flow?.Progression;
            _catalog = flow?.UpgradeCatalog;

            if (_progression == null || _catalog == null || _rowTemplate == null || _rowsRoot == null)
            {
                return;
            }

            _progression.Wallet.BalanceChanged -= OnBalanceChanged;
            _progression.Wallet.BalanceChanged += OnBalanceChanged;

            if (_isBuilt)
            {
                return;
            }

            // Le gabarit sert de moule et ne s'affiche pas lui-même.
            _rowTemplate.gameObject.SetActive(false);

            foreach (UpgradeTrack track in _catalog.Tracks)
            {
                if (track == null)
                {
                    continue;
                }

                UpgradeTrackRow row = Instantiate(_rowTemplate, _rowsRoot);
                row.gameObject.SetActive(true);
                row.name = $"Row_{track.Key.Id}";
                row.Bind(track.Key, _progression, _catalog);
                row.PurchaseRequested += OnPurchaseRequested;
                _rows.Add(row);
            }

            _isBuilt = true;
        }

        private void OnPurchaseRequested(UpgradeKey key)
        {
            if (_progression == null)
            {
                return;
            }

            if (_progression.TryPurchaseNextTier(key, out string error))
            {
                SetMessage(string.Empty);
            }
            else
            {
                SetMessage(error);
            }

            // Les paliers sont communs à l'équipe : toutes les lignes se rafraîchissent, pas
            // seulement celle qui vient d'être achetée.
            RefreshAll();
        }

        private void OnBalanceChanged(int balance)
        {
            RefreshAll();
        }

        private void RefreshAll()
        {
            if (_balanceLabel != null)
            {
                _balanceLabel.text = $"Cagnotte : {_progression?.Wallet.Balance ?? 0}";
            }

            foreach (UpgradeTrackRow row in _rows)
            {
                if (row != null)
                {
                    row.Refresh();
                }
            }
        }

        private void SetMessage(string message)
        {
            if (_messageLabel != null)
            {
                _messageLabel.text = message;
            }
        }
    }
}
