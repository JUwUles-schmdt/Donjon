using Donjon.Core.Flow;
using Donjon.Core.Session;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// L'écran d'ouverture : composer la session de un à quatre joueurs, puis entrer dans le hub.
    /// Le choix de l'arme, lui, se fait à l'armurerie du hub et non ici. Tant que le réseau
    /// n'existe pas, les joueurs ajoutés sont locaux et servent à observer les règles communes
    /// à plusieurs.
    /// </summary>
    public class SessionScreen : MonoBehaviour
    {
        [SerializeField] private SessionPlayerRow[] _rows = new SessionPlayerRow[GameSession.MaxPlayers];
        [SerializeField] private Button _addPlayerButton;
        [SerializeField] private Button _playButton;
        [SerializeField] private TMP_Text _countLabel;
        [SerializeField] private string _hubSceneName = "Hub";

        private void OnEnable()
        {
            // Le premier joueur est déjà là : la session en pose un au réveil, pour qu'une partie
            // solo soit jouable sans rien cliquer, y compris quand on lance une scène directement.
            GameSession.Instance?.EnsureLocalPlayer();

            if (GameSession.Instance != null)
            {
                GameSession.Instance.RosterChanged += Refresh;
                GameSession.Instance.PlayerEquipmentChanged += OnEquipmentChanged;
            }

            if (_addPlayerButton != null)
            {
                _addPlayerButton.onClick.AddListener(OnAddPlayerClicked);
            }

            if (_playButton != null)
            {
                _playButton.onClick.AddListener(OnPlayClicked);
            }

            foreach (SessionPlayerRow row in _rows)
            {
                if (row != null)
                {
                    row.RemoveRequested += OnRemoveRequested;
                }
            }

            Refresh();
        }

        private void OnDisable()
        {
            if (GameSession.Instance != null)
            {
                GameSession.Instance.RosterChanged -= Refresh;
                GameSession.Instance.PlayerEquipmentChanged -= OnEquipmentChanged;
            }

            if (_addPlayerButton != null)
            {
                _addPlayerButton.onClick.RemoveListener(OnAddPlayerClicked);
            }

            if (_playButton != null)
            {
                _playButton.onClick.RemoveListener(OnPlayClicked);
            }

            foreach (SessionPlayerRow row in _rows)
            {
                if (row != null)
                {
                    row.RemoveRequested -= OnRemoveRequested;
                }
            }
        }

        private void Refresh()
        {
            GameSession session = GameSession.Instance;

            for (int i = 0; i < _rows.Length; i++)
            {
                if (_rows[i] == null)
                {
                    continue;
                }

                SessionPlayer player = session != null && i < session.Players.Count ? session.Players[i] : null;
                _rows[i].Bind(player);
            }

            int count = session == null ? 0 : session.Players.Count;

            if (_countLabel != null)
            {
                _countLabel.text = $"{count}/{GameSession.MaxPlayers}";
            }

            if (_addPlayerButton != null)
            {
                _addPlayerButton.interactable = session != null && !session.IsFull;
            }

            if (_playButton != null)
            {
                _playButton.interactable = count > 0;
            }
        }

        private void OnEquipmentChanged(SessionPlayer player) => Refresh();

        private void OnAddPlayerClicked()
        {
            GameSession session = GameSession.Instance;

            if (session == null || session.IsFull)
            {
                return;
            }

            session.TryAddPlayer(out _);
        }

        private void OnRemoveRequested(SessionPlayer player)
        {
            GameSession.Instance?.RemovePlayer(player.Id);
        }

        private void OnPlayClicked()
        {
            GameFlowController flow = GameFlowController.Instance;

            if (flow == null)
            {
                Debug.LogError($"{nameof(SessionScreen)} : aucune boucle de jeu active, impossible d'entrer dans le hub.");
                return;
            }

            flow.LoadHub();
        }
    }
}
