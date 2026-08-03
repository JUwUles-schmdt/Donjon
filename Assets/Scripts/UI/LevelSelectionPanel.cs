using Donjon.Core.Flow;
using Donjon.Core.Levels;
using TMPro;
using UnityEngine;

namespace Donjon.UI
{
    /// <summary>
    /// Les trois propositions du hub, une par pool. Le panneau ne tire rien et ne décide rien :
    /// il affiche l'offre courante et relaie la demande de lancement au contrôleur, qui tranche.
    /// </summary>
    public class LevelSelectionPanel : MonoBehaviour
    {
        [SerializeField] private LevelOfferCard[] _cards = new LevelOfferCard[3];
        [SerializeField] private TMP_Text _statusLabel;

        private void OnEnable()
        {
            GameFlowController flow = GameFlowController.Instance;

            if (flow != null)
            {
                flow.OfferChanged += OnOfferChanged;
            }

            foreach (LevelOfferCard card in _cards)
            {
                if (card != null)
                {
                    card.LaunchRequested += OnLaunchRequested;
                }
            }

            Refresh();
        }

        private void OnDisable()
        {
            GameFlowController flow = GameFlowController.Instance;

            if (flow != null)
            {
                flow.OfferChanged -= OnOfferChanged;
            }

            foreach (LevelOfferCard card in _cards)
            {
                if (card != null)
                {
                    card.LaunchRequested -= OnLaunchRequested;
                }
            }
        }

        private void OnOfferChanged(LevelOffer offer) => Refresh();

        private void Refresh()
        {
            GameFlowController flow = GameFlowController.Instance;
            bool canLaunch = flow != null && flow.Progression != null && flow.Progression.HasHostAuthority;

            foreach (LevelOfferCard card in _cards)
            {
                if (card != null)
                {
                    card.Bind(flow?.CurrentOffer, canLaunch);
                }
            }

            if (_statusLabel != null)
            {
                // Un client doit comprendre pourquoi ses boutons ne répondent pas : c'est l'hôte
                // qui décide, ce n'est pas une panne.
                _statusLabel.text = canLaunch
                    ? "À toi de choisir le niveau."
                    : "L'hôte choisit le niveau, patiente.";
            }
        }

        private void OnLaunchRequested(Difficulty difficulty)
        {
            GameFlowController.Instance?.TryStartLevel(difficulty);
        }
    }
}
