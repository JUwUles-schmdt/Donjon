using Donjon.Core.Flow;
using Donjon.Core.Session;
using TMPro;
using UnityEngine;

namespace Donjon.UI
{
    /// <summary>
    /// Le bandeau permanent du hub : la cagnotte commune et la composition de l'équipe.
    /// Une seule vérité affichée, la même pour tous les joueurs.
    /// </summary>
    public class WalletHud : MonoBehaviour
    {
        [SerializeField] private TMP_Text _balanceLabel;
        [SerializeField] private TMP_Text _playersLabel;

        private void OnEnable()
        {
            GameFlowController flow = GameFlowController.Instance;

            if (flow?.Progression != null)
            {
                flow.Progression.Wallet.BalanceChanged += OnBalanceChanged;
            }

            if (GameSession.Instance != null)
            {
                GameSession.Instance.RosterChanged += RefreshPlayers;
            }

            RefreshAll();
        }

        private void OnDisable()
        {
            GameFlowController flow = GameFlowController.Instance;

            if (flow?.Progression != null)
            {
                flow.Progression.Wallet.BalanceChanged -= OnBalanceChanged;
            }

            if (GameSession.Instance != null)
            {
                GameSession.Instance.RosterChanged -= RefreshPlayers;
            }
        }

        private void RefreshAll()
        {
            GameFlowController flow = GameFlowController.Instance;
            OnBalanceChanged(flow?.Progression?.Wallet.Balance ?? 0);
            RefreshPlayers();
        }

        private void OnBalanceChanged(int balance)
        {
            if (_balanceLabel != null)
            {
                _balanceLabel.text = $"Cagnotte : {balance}";
            }
        }

        private void RefreshPlayers()
        {
            if (_playersLabel == null)
            {
                return;
            }

            int count = GameSession.Instance == null ? 0 : GameSession.Instance.Players.Count;
            _playersLabel.text = count <= 1 ? "1 joueur" : $"{count} joueurs";
        }
    }
}
