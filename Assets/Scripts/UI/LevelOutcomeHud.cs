using Donjon.Core.Flow;
using Donjon.Core.Levels;
using TMPro;
using UnityEngine;

namespace Donjon.UI
{
    /// <summary>
    /// Le bandeau d'issue : ce que le niveau a donné, et dans combien de temps le hub reprend.
    ///
    /// Il ne s'abonne à rien et se contente de lire la boucle à chaque image. Un affichage posé
    /// dans la scène du niveau naît bien après le démarrage de la boucle, et un abonnement pris
    /// trop tard ne rattrape pas l'événement déjà passé — alors que l'état, lui, est toujours là.
    ///
    /// Le décompte est affiché plutôt que subi : cinq secondes d'écran figé sans rien qui bouge se
    /// lisent comme un blocage, les mêmes cinq secondes avec un compte à rebours se lisent comme un
    /// entracte.
    /// </summary>
    public class LevelOutcomeHud : MonoBehaviour
    {
        [SerializeField] private GameObject _panel;
        [SerializeField] private TMP_Text _titleLabel;
        [SerializeField] private TMP_Text _detailLabel;

        [Header("Couleurs")]
        [SerializeField] private Color _successColor = new Color(0.55f, 0.9f, 0.5f);
        [SerializeField] private Color _failureColor = new Color(0.9f, 0.4f, 0.35f);

        private void Update()
        {
            GameFlowController flow = GameFlowController.Instance;
            bool visible = flow != null && flow.IsReturningToHub;

            if (_panel != null && _panel.activeSelf != visible)
            {
                _panel.SetActive(visible);
            }

            if (!visible)
            {
                return;
            }

            bool won = flow.LastOutcome == LevelOutcome.Reussite;

            if (_titleLabel != null)
            {
                _titleLabel.text = won ? "NIVEAU RÉUSSI" : "NIVEAU PERDU";
                _titleLabel.color = won ? _successColor : _failureColor;
            }

            if (_detailLabel != null)
            {
                // Arrondi par le haut : un décompte qui afficherait « 0 » pendant sa dernière
                // seconde donnerait l'impression d'être resté bloqué à la fin.
                int seconds = Mathf.CeilToInt(flow.ReturnCountdown);
                string gain = won && flow.LastReward > 0 ? $"+{flow.LastReward} pièces · " : string.Empty;
                _detailLabel.text = $"{gain}retour au hub dans {seconds} s";
            }
        }
    }
}
