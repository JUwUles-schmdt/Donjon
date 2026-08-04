using Donjon.Core.Flow;
using Donjon.Core.Levels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Les trois propositions du hub, une par pool. Le panneau ne tire rien et ne décide rien :
    /// il affiche l'offre courante et relaie la demande de lancement au contrôleur, qui tranche.
    /// Comme le shop, il s'ouvre depuis un point d'intérêt du hub, ici le tableau de quêtes.
    /// </summary>
    public class LevelSelectionPanel : InteractablePanel
    {
        [SerializeField] private LevelOfferCard[] _cards = new LevelOfferCard[3];
        [SerializeField] private TMP_Text _statusLabel;
        [SerializeField] private Button _closeButton;

        protected override void OnEnable()
        {
            base.OnEnable();

            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(Close);
            }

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

        protected override void OnDisable()
        {
            base.OnDisable();

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(Close);
            }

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

            if (_statusLabel == null)
            {
                return;
            }

            // Trois cartes vides ont deux causes opposées : ou bien la boucle n'existe pas, ou
            // bien elle existe et c'est l'hôte qui décide. Les distinguer ici évite de chercher
            // une panne de tirage là où il n'y en a pas.
            if (flow == null)
            {
                _statusLabel.text = "Aucune boucle de jeu active : lance la partie depuis la scène Session.";
                return;
            }

            _statusLabel.text = canLaunch
                ? "À toi de choisir le niveau."
                : "L'hôte choisit le niveau, patiente.";
        }

        private void OnLaunchRequested(Difficulty difficulty)
        {
            GameFlowController.Instance?.TryStartLevel(difficulty);
        }
    }
}
