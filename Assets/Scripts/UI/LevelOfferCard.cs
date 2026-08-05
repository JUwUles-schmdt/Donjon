using System;
using Donjon.Core.Levels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Une proposition du hub : son pool, le niveau tiré et ce qu'il rapporte.
    /// La carte ne décide rien : elle relaie la demande de lancement.
    /// </summary>
    public class LevelOfferCard : MonoBehaviour
    {
        [SerializeField] private Difficulty _difficulty;
        [SerializeField] private TMP_Text _difficultyLabel;
        [SerializeField] private TMP_Text _nameLabel;
        [SerializeField] private TMP_Text _descriptionLabel;
        [SerializeField] private TMP_Text _rewardLabel;
        [SerializeField] private Button _launchButton;

        private LevelDefinition _proposal;

        /// <summary>Émis quand l'utilisateur demande le lancement du pool de cette carte.</summary>
        public event Action<Difficulty> LaunchRequested;

        public Difficulty Difficulty => _difficulty;

        private void OnEnable()
        {
            if (_launchButton != null)
            {
                _launchButton.onClick.AddListener(OnLaunchClicked);
            }
        }

        private void OnDisable()
        {
            if (_launchButton != null)
            {
                _launchButton.onClick.RemoveListener(OnLaunchClicked);
            }
        }

        /// <summary>
        /// Affiche la proposition du pool. Un pool sans proposition laisse une carte visible mais
        /// inerte, plutôt qu'une carte absente : la disposition du hub ne bouge pas d'un tirage à l'autre.
        /// </summary>
        public void Bind(LevelOffer offer, bool canLaunch)
        {
            _proposal = null;
            offer?.TryGet(_difficulty, out _proposal);

            if (_difficultyLabel != null)
            {
                _difficultyLabel.text = _difficulty.ToString().ToUpperInvariant();
            }

            if (_nameLabel != null)
            {
                _nameLabel.text = _proposal != null ? _proposal.DisplayName : "aucun niveau";
            }

            if (_descriptionLabel != null)
            {
                _descriptionLabel.text = _proposal != null ? _proposal.Description : string.Empty;
            }

            if (_rewardLabel != null)
            {
                _rewardLabel.text = _proposal != null ? $"Gain : {LevelReward.ForDifficulty(_difficulty)}" : string.Empty;
            }

            if (_launchButton != null)
            {
                _launchButton.interactable = _proposal != null && canLaunch;
            }
        }

        private void OnLaunchClicked()
        {
            if (_proposal != null)
            {
                LaunchRequested?.Invoke(_difficulty);
            }
        }
    }
}
