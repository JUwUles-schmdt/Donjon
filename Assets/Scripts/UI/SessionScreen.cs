using Donjon.Core.Flow;
using Donjon.Core.Net;
using Donjon.Core.Session;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// L'écran d'ouverture : héberger une partie ou en rejoindre une par son code, puis entrer
    /// dans le hub. Le choix de l'arme, lui, se fait à l'armurerie du hub et non ici.
    ///
    /// La composition ne se compose plus : elle est celle des connectés, et l'écran ne fait que
    /// la montrer. Sans partie en ligne, le jeu reste jouable seul — c'est le joueur local que
    /// la session pose d'elle-même.
    /// </summary>
    public class SessionScreen : MonoBehaviour
    {
        [SerializeField] private SessionPlayerRow[] _rows = new SessionPlayerRow[GameSession.MaxPlayers];
        [SerializeField] private Button _hostButton;
        [SerializeField] private Button _joinButton;
        [SerializeField] private Button _leaveButton;
        [SerializeField] private Button _playButton;
        [SerializeField] private TMP_InputField _codeField;
        [SerializeField] private TMP_Text _countLabel;
        [SerializeField] private TMP_Text _statusLabel;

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

            if (NetworkLauncher.Instance != null)
            {
                NetworkLauncher.Instance.StatusChanged += OnStatusChanged;
            }

            if (_hostButton != null)
            {
                _hostButton.onClick.AddListener(OnHostClicked);
            }

            if (_joinButton != null)
            {
                _joinButton.onClick.AddListener(OnJoinClicked);
            }

            if (_leaveButton != null)
            {
                _leaveButton.onClick.AddListener(OnLeaveClicked);
            }

            if (_playButton != null)
            {
                _playButton.onClick.AddListener(OnPlayClicked);
            }

            if (_codeField != null)
            {
                _codeField.characterLimit = NetworkLauncher.CodeLength;
                _codeField.onValueChanged.AddListener(OnCodeChanged);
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

            if (NetworkLauncher.Instance != null)
            {
                NetworkLauncher.Instance.StatusChanged -= OnStatusChanged;
            }

            if (_hostButton != null)
            {
                _hostButton.onClick.RemoveListener(OnHostClicked);
            }

            if (_joinButton != null)
            {
                _joinButton.onClick.RemoveListener(OnJoinClicked);
            }

            if (_leaveButton != null)
            {
                _leaveButton.onClick.RemoveListener(OnLeaveClicked);
            }

            if (_playButton != null)
            {
                _playButton.onClick.RemoveListener(OnPlayClicked);
            }

            if (_codeField != null)
            {
                _codeField.onValueChanged.RemoveListener(OnCodeChanged);
            }
        }

        private void Refresh()
        {
            GameSession session = GameSession.Instance;
            NetworkLauncher launcher = NetworkLauncher.Instance;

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

            // Tant que la connexion est en cours, ni héberger ni rejoindre : le second clic
            // tomberait sur un runner déjà en train de démarrer et serait refusé sans rien dire.
            bool libre = launcher == null || launcher.Status == NetworkStatus.Hors
                || launcher.Status == NetworkStatus.Echec;

            // Et jamais sans pseudo : en ligne, c'est le seul moyen qu'ont les autres de savoir
            // qui vient d'arriver et qui est en train de se faire encercler. Le solo, lui, reste
            // ouvert — personne n'a besoin d'un nom pour jouer seul.
            bool nomme = PlayerIdentity.HasName;

            if (_hostButton != null)
            {
                _hostButton.interactable = libre && nomme;
            }

            if (_joinButton != null)
            {
                _joinButton.interactable = libre && nomme && _codeField != null
                    && !string.IsNullOrWhiteSpace(_codeField.text);
            }

            // Dit pourquoi les deux boutons sont éteints : sans cela, l'écran se contenterait de
            // refuser, et l'on chercherait la panne du côté du réseau.
            if (!nomme && _statusLabel != null && string.IsNullOrEmpty(_statusLabel.text))
            {
                _statusLabel.text = "Choisis un pseudo au menu principal pour jouer en ligne.";
            }

            if (_codeField != null)
            {
                _codeField.interactable = libre;
            }

            // Quitter n'a de sens que dans une partie : hors ligne il n'y a rien à quitter.
            if (_leaveButton != null)
            {
                _leaveButton.gameObject.SetActive(launcher != null && launcher.IsConnected);
            }

            // En ligne, seul l'hôte lance la partie ; les autres le suivent. Un client qui
            // chargerait le hub de son côté se retrouverait dans une partie parallèle.
            if (_playButton != null)
            {
                bool estClient = session != null && session.IsNetworked && !session.HasHostAuthority;
                _playButton.interactable = count > 0 && !estClient;
            }
        }

        private void OnEquipmentChanged(SessionPlayer player) => Refresh();

        /// <summary>
        /// Reprend le fil du réseau. Le retour hors ligne repose un joueur local : sans lui la
        /// session sortirait d'une partie sans personne, donc sans autorité, et plus rien ne
        /// serait lançable après une simple déconnexion.
        /// </summary>
        private void OnStatusChanged(NetworkStatus status, string message)
        {
            if (status == NetworkStatus.Hors)
            {
                GameSession.Instance?.EnsureLocalPlayer();
            }

            if (_statusLabel != null)
            {
                _statusLabel.text = message;
            }

            Refresh();
        }

        private void OnCodeChanged(string code) => Refresh();

        private async void OnHostClicked()
        {
            NetworkLauncher launcher = NetworkLauncher.Instance;

            if (launcher == null)
            {
                Debug.LogError($"{nameof(SessionScreen)} : aucun {nameof(NetworkLauncher)} actif, impossible d'héberger.");
                return;
            }

            // Pas de Refresh ici : le lancement bascule le statut en Connexion avant sa première
            // attente, et c'est ce changement qui éteint les boutons.
            await launcher.Heberger();
        }

        private async void OnJoinClicked()
        {
            NetworkLauncher launcher = NetworkLauncher.Instance;

            if (launcher == null)
            {
                Debug.LogError($"{nameof(SessionScreen)} : aucun {nameof(NetworkLauncher)} actif, impossible de rejoindre.");
                return;
            }

            await launcher.Rejoindre(_codeField == null ? string.Empty : _codeField.text);
        }

        private async void OnLeaveClicked()
        {
            NetworkLauncher launcher = NetworkLauncher.Instance;

            if (launcher != null)
            {
                await launcher.Quitter();
            }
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
