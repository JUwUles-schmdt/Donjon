using Donjon.Core.Net;
using Donjon.Core.Save;
using Donjon.Core.Session;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Le menu principal : l'écran sur lequel le jeu s'ouvre.
    ///
    /// Séparé de l'écran de session pour que celui-ci n'ait qu'un sujet — composer la partie —
    /// et pour que quitter le jeu ne soit pas une décision à prendre au milieu d'une jonction.
    /// </summary>
    public class MainMenuScreen : MonoBehaviour
    {
        [SerializeField] private Button _playButton;
        [SerializeField] private Button _quitButton;
        [SerializeField] private TMP_Text _versionLabel;
        [SerializeField] private string _sessionSceneName = "Session";

        [Header("Pseudo")]
        [SerializeField] private TMP_InputField _nameField;

        [Tooltip("Ce qui est dit quand le pseudo manque, sous le champ.")]
        [SerializeField] private TMP_Text _nameHint;

        [Header("Sauvegardes")]
        [SerializeField] private SaveSlotRow[] _slotRows = new SaveSlotRow[SaveSlots.Count];

        private void OnEnable()
        {
            // Le curseur est rendu à qui arrive d'une partie : un avatar quitté laisse la vue
            // verrouillée, et le menu serait inutilisable.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;

            if (_playButton != null)
            {
                _playButton.onClick.AddListener(OnPlayClicked);
            }

            if (_quitButton != null)
            {
                _quitButton.onClick.AddListener(OnQuitClicked);
            }

            if (_versionLabel != null)
            {
                _versionLabel.text = $"v{Application.version}";
            }

            if (_nameField != null)
            {
                // Le champ s'ouvre sur ce qui a été saisi la dernière fois : un pseudo se choisit
                // une fois, pas à chaque lancement.
                _nameField.characterLimit = PlayerIdentity.MaxLength;
                _nameField.SetTextWithoutNotify(PlayerIdentity.Name);
                _nameField.onValueChanged.AddListener(OnNameChanged);
            }

            foreach (SaveSlotRow row in _slotRows)
            {
                if (row != null)
                {
                    row.SelectRequested += OnSlotSelected;
                    row.DeleteRequested += OnSlotDeleted;
                }
            }

            RefreshNameHint();
            RefreshSlots();
        }

        private void OnDisable()
        {
            if (_playButton != null)
            {
                _playButton.onClick.RemoveListener(OnPlayClicked);
            }

            if (_quitButton != null)
            {
                _quitButton.onClick.RemoveListener(OnQuitClicked);
            }

            if (_nameField != null)
            {
                _nameField.onValueChanged.RemoveListener(OnNameChanged);
            }

            foreach (SaveSlotRow row in _slotRows)
            {
                if (row != null)
                {
                    row.SelectRequested -= OnSlotSelected;
                    row.DeleteRequested -= OnSlotDeleted;
                }
            }
        }

        /// <summary>
        /// Ouvre un emplacement. Les trois lignes sont remises à jour et non la seule choisie :
        /// celle qui était ouverte ne l'est plus, et doit cesser de le dire.
        /// </summary>
        private void OnSlotSelected(int slot)
        {
            SaveSlots.Select(slot);
            RefreshSlots();
        }

        private void OnSlotDeleted(int slot)
        {
            SaveSlots.Delete(slot);
            RefreshSlots();
        }

        private void RefreshSlots()
        {
            foreach (SaveSlotRow row in _slotRows)
            {
                row?.Refresh();
            }
        }

        /// <summary>
        /// Retient le pseudo à mesure qu'il se tape. Enregistré à chaque frappe plutôt qu'à la
        /// validation : il n'y a pas de bouton pour valider, et un pseudo saisi puis perdu parce
        /// qu'on a cliqué ailleurs serait à retaper à chaque partie.
        /// </summary>
        private void OnNameChanged(string value)
        {
            PlayerIdentity.SetName(value);
            RefreshNameHint();
        }

        private void RefreshNameHint()
        {
            if (_nameHint != null)
            {
                _nameHint.text = PlayerIdentity.HasName
                    ? string.Empty
                    : "Un pseudo est nécessaire pour jouer en ligne.";
            }
        }

        private void OnPlayClicked()
        {
            SceneManager.LoadScene(_sessionSceneName);
        }

        private void OnQuitClicked()
        {
            // Une partie en ligne se referme proprement avant que le jeu ne s'arrête : les autres
            // machines voient un départ, et non un joueur qui cesse simplement de répondre.
            NetworkLauncher.Instance?.Quitter();

#if UNITY_EDITOR
            // Application.Quit ne fait rien dans l'éditeur : sans ce cas, le bouton donnerait
            // l'impression d'être mort à chaque essai.
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
