using System.Collections.Generic;
using Donjon.Core.Audio;
using Donjon.Core.Economy;
using Donjon.Core.Flow;
using Donjon.Core.Net;
using Donjon.Gameplay.Audio;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Le shop du hub. Ses lignes sont produites à partir du catalogue et non codées en dur :
    /// ajouter un type d'arme y ajoute sa piste sans qu'une ligne de ce panneau change.
    /// </summary>
    public class ShopPanel : InteractablePanel
    {
        [SerializeField] private UpgradeTrackRow _rowTemplate;
        [SerializeField] private Transform _rowsRoot;
        [SerializeField] private TMP_Text _balanceLabel;
        [SerializeField] private TMP_Text _messageLabel;
        [SerializeField] private Button _closeButton;

        private readonly List<UpgradeTrackRow> _rows = new List<UpgradeTrackRow>();

        /// <summary>
        /// Les pistes dont ce client attend la confirmation, avec le palier qu'elles portaient à la
        /// demande. C'est en comparant à ce palier, une fois l'état de l'hôte revenu, que ce client
        /// sait si l'achat a abouti — sans cela, un état adopté ne dirait ni pourquoi ni pour qui il
        /// a changé, et pourrait tout aussi bien venir d'une récompense de niveau.
        /// </summary>
        private readonly Dictionary<UpgradeKey, int> _pendingPurchases = new Dictionary<UpgradeKey, int>();

        private ProgressionState _progression;
        private ProgressionRelay _relay;
        private UpgradeCatalog _catalog;
        private bool _isBuilt;

        protected override void OnEnable()
        {
            base.OnEnable();

            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(Close);
            }

            BuildRows();
            RefreshAll();
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(Close);
            }

            if (_progression != null)
            {
                _progression.Wallet.BalanceChanged -= OnBalanceChanged;
            }

            if (_relay != null)
            {
                _relay.StateAdopted -= OnStateAdopted;
                _relay.PurchaseRefused -= OnPurchaseRefused;
            }
        }

        private void BuildRows()
        {
            GameFlowController flow = GameFlowController.Instance;
            _progression = flow?.Progression;
            _catalog = flow?.UpgradeCatalog;
            _relay = flow?.ProgressionRelay;

            if (_progression == null || _catalog == null || _rowTemplate == null || _rowsRoot == null)
            {
                return;
            }

            _progression.Wallet.BalanceChanged -= OnBalanceChanged;
            _progression.Wallet.BalanceChanged += OnBalanceChanged;

            if (_relay != null)
            {
                // Chez un client, un palier acquis ne fait pas bouger sa cagnotte à lui : c'est
                // l'hôte qui a payé. Sans cette écoute, la ligne resterait au palier d'avant jusqu'à
                // ce qu'autre chose vienne rafraîchir le panneau.
                _relay.StateAdopted -= OnStateAdopted;
                _relay.StateAdopted += OnStateAdopted;
                _relay.PurchaseRefused -= OnPurchaseRefused;
                _relay.PurchaseRefused += OnPurchaseRefused;
            }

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

            // Un client n'achète pas, il demande. La cagnotte est celle de l'équipe et c'est l'hôte
            // qui la tient : appliquer l'achat ici le laisserait croire un instant qu'il a payé, et
            // le prochain état venu de l'hôte le démentirait sans rien expliquer. Il vaut mieux
            // attendre l'achat que l'annuler.
            if (!_progression.HasHostAuthority)
            {
                if (_relay == null)
                {
                    SetMessage("Seul l'hôte de la session peut acheter une amélioration.");
                    return;
                }

                // Retenu avant l'envoi : c'est ce palier-ci qui dira, à la réponse de l'hôte, si
                // cette demande précise a abouti.
                _pendingPurchases[key] = _progression.Upgrades.GetTier(key);
                _relay.RequestPurchase(key);
                SetMessage("Demande envoyée à l'hôte…");
                return;
            }

            bool purchased = _progression.TryPurchaseNextTier(key, out PurchaseRefusal refusal);
            SetMessage(purchased ? string.Empty : _progression.Describe(key, refusal));

            if (purchased)
            {
                SoundDirector.Instance?.Play(SoundRoles.AchatBoutique);
            }

            // Les paliers sont communs à l'équipe : toutes les lignes se rafraîchissent, pas
            // seulement celle qui vient d'être achetée.
            RefreshAll();
        }

        private void OnBalanceChanged(int balance)
        {
            RefreshAll();
        }

        private void OnStateAdopted()
        {
            // L'état de l'hôte vient d'arriver : s'il porte le palier demandé, la ligne le montre,
            // et le message d'attente n'a plus lieu d'être.
            SetMessage(string.Empty);
            AnnouncePendingPurchases();
            RefreshAll();
        }

        /// <summary>
        /// Parmi les demandes en attente, celles dont le palier a réellement avancé : c'est un
        /// achat conclu, et lui seul se fait entendre. Un état adopté pour une autre raison — la
        /// récompense d'un niveau, l'achat d'un coéquipier sur une piste qu'on n'a pas soi-même
        /// demandée — ne porte l'entrée d'aucune piste en attente, et reste donc silencieux ici.
        /// </summary>
        private void AnnouncePendingPurchases()
        {
            if (_pendingPurchases.Count == 0 || _progression == null)
            {
                return;
            }

            List<UpgradeKey> resolved = null;

            foreach (KeyValuePair<UpgradeKey, int> pending in _pendingPurchases)
            {
                if (_progression.Upgrades.GetTier(pending.Key) <= pending.Value)
                {
                    continue;
                }

                SoundDirector.Instance?.Play(SoundRoles.AchatBoutique);
                resolved ??= new List<UpgradeKey>();
                resolved.Add(pending.Key);
            }

            if (resolved == null)
            {
                return;
            }

            foreach (UpgradeKey key in resolved)
            {
                _pendingPurchases.Remove(key);
            }
        }

        private void OnPurchaseRefused(UpgradeKey key, PurchaseRefusal refusal)
        {
            // Une demande refusée n'aboutira jamais : la garder en attente ferait sonner un achat
            // au prochain état adopté pour une tout autre raison, si le palier venait à avancer
            // par ailleurs.
            _pendingPurchases.Remove(key);

            // Le refus est dit avec ce que cette machine sait de la piste : le prix vient de son
            // propre catalogue, si bien que « il manque 50 » est calculé ici et non transporté.
            SetMessage(_progression?.Describe(key, refusal));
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
