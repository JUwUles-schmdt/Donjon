using Donjon.Core.Flow;
using Donjon.Core.Net;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Le menu d'échappement : reprendre, revenir au menu principal, ou fermer le jeu.
    ///
    /// Il ne met pas le jeu en pause, et ce n'est pas un oubli. Le jeu se joue à quatre : un joueur
    /// qui gèlerait le monde parce qu'il ouvre un menu déciderait pour les trois autres, et un
    /// joueur qui gèlerait le sien seulement se réveillerait mort. Ce menu fait donc ce que font
    /// déjà le shop et l'armurerie — il rend le curseur et prend les touches, pendant que la partie
    /// continue. Le seul endroit où l'on est vraiment à l'abri reste le hub.
    ///
    /// Quitter passe par la fermeture de la partie en ligne : les autres machines voient un départ,
    /// et non un joueur qui cesse simplement de répondre.
    /// </summary>
    public class PausePanel : InteractablePanel
    {
        [SerializeField] private Button _resumeButton;
        [SerializeField] private Button _menuButton;
        [SerializeField] private Button _quitButton;
        [SerializeField] private string _mainMenuSceneName = "MainMenu";

        [Tooltip("Le bilan montré avant de partir. Sans lui, le bouton quitte directement.")]
        [SerializeField] private SessionSummaryPanel _summaryPanel;

        protected override void OnEnable()
        {
            base.OnEnable();

            if (_resumeButton != null)
            {
                _resumeButton.onClick.AddListener(Close);
            }

            if (_menuButton != null)
            {
                _menuButton.onClick.AddListener(OnMenuClicked);
            }

            if (_quitButton != null)
            {
                _quitButton.onClick.AddListener(OnQuitClicked);
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            if (_resumeButton != null)
            {
                _resumeButton.onClick.RemoveListener(Close);
            }

            if (_menuButton != null)
            {
                _menuButton.onClick.RemoveListener(OnMenuClicked);
            }

            if (_quitButton != null)
            {
                _quitButton.onClick.RemoveListener(OnQuitClicked);
            }
        }

        private void OnMenuClicked()
        {
            // Le bilan s'interpose : c'est lui qui porte le départ, et le seul endroit du jeu où
            // l'on voie ce que la partie aura donné. Il peut manquer — une scène montée avant qu'il
            // existe, un panneau retiré à la main — et le bouton reprend alors son ancien chemin
            // plutôt que de ne plus rien faire.
            if (_summaryPanel != null)
            {
                Close();
                _summaryPanel.Open();
                return;
            }

            LeaveNow();
        }

        /// <summary>
        /// Le départ sans bilan. La partie est close : le niveau qu'on quitte n'a pas eu lieu — ni
        /// réussite, ni échec, et rien à verser — et le relevé repart de zéro. La boucle traverse
        /// les changements de scène, et sans cette clôture elle garderait pour toujours ce
        /// niveau-là pour niveau en cours.
        /// </summary>
        private void LeaveNow()
        {
            GameFlowController.Instance?.EndRun();
            NetworkLauncher.Instance?.Quitter();
            SceneManager.LoadScene(_mainMenuSceneName);
        }

        private void OnQuitClicked()
        {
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
