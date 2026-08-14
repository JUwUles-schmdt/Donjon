using Donjon.Core.Flow;
using Donjon.Core.Net;
using Donjon.Core.Session;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Le bilan d'une partie, montré au moment de la quitter.
    ///
    /// La boucle n'a pas de fin — il n'y a pas de dernier niveau à battre — mais quitter renvoyait
    /// au menu principal sans un mot, comme si les deux heures précédentes n'avaient pas eu lieu.
    /// Ce panneau est la dernière chose qu'on voit, et il ne dit que ce qu'on a fait : combien de
    /// niveaux tenus, combien perdus, ce que la traversée a rapporté, et la plus longue suite de
    /// réussites.
    ///
    /// Il s'interpose entre le bouton et le départ plutôt que de s'afficher une fois arrivé au menu
    /// principal, et c'est une contrainte de durée de vie autant qu'un choix : la boucle qui tient
    /// ce relevé traverse les scènes de jeu mais pas le retour au menu, où la partie est close. Le
    /// bilan se lit donc tant qu'il existe encore.
    ///
    /// Il porte lui-même le départ : c'est en le fermant qu'on quitte, et il n'y a pas d'autre
    /// chemin depuis qu'il est là — sans quoi il ne serait qu'un écran de plus à traverser.
    /// </summary>
    public class SessionSummaryPanel : InteractablePanel
    {
        [SerializeField] private TMP_Text _headline;
        [SerializeField] private TMP_Text _body;
        [SerializeField] private Button _leaveButton;
        [SerializeField] private Button _stayButton;
        [SerializeField] private string _mainMenuSceneName = "MainMenu";

        protected override void OnEnable()
        {
            base.OnEnable();
            Refresh();

            if (_leaveButton != null)
            {
                _leaveButton.onClick.AddListener(OnLeaveClicked);
            }

            if (_stayButton != null)
            {
                _stayButton.onClick.AddListener(Close);
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            if (_leaveButton != null)
            {
                _leaveButton.onClick.RemoveListener(OnLeaveClicked);
            }

            if (_stayButton != null)
            {
                _stayButton.onClick.RemoveListener(Close);
            }
        }

        /// <summary>
        /// Relit le bilan à chaque ouverture, et non une fois pour toutes : on peut renoncer à
        /// partir, jouer trois niveaux de plus, et revenir. Un panneau qui garderait le texte de sa
        /// première ouverture mentirait sur tout ce qui s'est passé depuis.
        /// </summary>
        private void Refresh()
        {
            SessionTally tally = GameFlowController.Instance?.Tally;

            if (_headline != null)
            {
                _headline.text = Headline(tally);
            }

            if (_body != null)
            {
                _body.text = Body(tally);
            }
        }

        /// <summary>
        /// Le titre dit d'abord si quelque chose a eu lieu. Une partie ouverte puis refermée sans
        /// avoir rien tenté n'a pas de bilan, et lui en présenter un fait de quatre zéros un
        /// jugement — ce qu'un jeu n'a pas à porter sur quelqu'un qui vient de se connecter.
        /// </summary>
        private static string Headline(SessionTally tally)
        {
            if (tally == null || tally.IsEmpty)
            {
                return "Déjà reparti ?";
            }

            if (tally.LevelsLost == 0)
            {
                return "Traversée sans une chute";
            }

            return tally.LevelsWon > tally.LevelsLost ? "Belle traversée" : "Traversée rude";
        }

        private static string Body(SessionTally tally)
        {
            if (tally == null || tally.IsEmpty)
            {
                return "Aucun niveau mené à son terme cette fois-ci.";
            }

            string lines = $"Niveaux tenus : {tally.LevelsWon} sur {tally.LevelsPlayed}\n"
                           + $"Or ramassé : {tally.GoldEarned}";

            // La série n'est dite qu'à partir de deux : « meilleure série : 1 » sur une partie d'un
            // seul niveau réussi n'apprend rien et fait de la ligne un remplissage.
            if (tally.BestStreak >= 2)
            {
                lines += $"\nMeilleure série : {tally.BestStreak} d'affilée";
            }

            return lines;
        }

        private void OnLeaveClicked()
        {
            // Le même départ que celui du menu de pause, et pour les mêmes raisons : le niveau
            // quitté n'a pas eu lieu, et les autres machines doivent voir un départ plutôt qu'un
            // joueur qui cesse de répondre. Le relevé n'est effacé qu'ici, une fois qu'il a été lu
            // — c'est le clic sur ce bouton qui clôt la partie, pas son affichage.
            GameFlowController.Instance?.EndRun();
            NetworkLauncher.Instance?.Quitter();
            SceneManager.LoadScene(_mainMenuSceneName);
        }
    }
}
