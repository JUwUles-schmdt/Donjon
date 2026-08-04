using Donjon.Core.Net;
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
