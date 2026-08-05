using System;
using System.Collections.Generic;
using Donjon.Core.Levels;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Une proposition du hub : le niveau tiré et ce qu'il rapporte.
    ///
    /// Chaque carte occupe un rang dans la colonne de son pool. Elle va chercher elle-même la
    /// proposition de ce rang plutôt que de recevoir passivement ce qu'on lui donne : c'est ce qui
    /// évite au tableau de tenir un tableau d'index parallèle, où une carte déplacée afficherait le
    /// niveau d'une autre sans que rien ne le signale.
    ///
    /// La carte ne décide rien : elle relaie la demande de lancement.
    /// </summary>
    public class LevelOfferCard : MonoBehaviour
    {
        [SerializeField] private Difficulty _difficulty;

        [Tooltip("Rang de cette carte dans la colonne de son pool, à partir de 0.")]
        [SerializeField] private int _slot;

        [SerializeField] private TMP_Text _difficultyLabel;
        [SerializeField] private TMP_Text _nameLabel;
        [SerializeField] private TMP_Text _rewardLabel;
        [SerializeField] private Button _launchButton;

        private LevelDefinition _proposal;

        /// <summary>Émis quand l'utilisateur demande le lancement du niveau de cette carte.</summary>
        public event Action<LevelDefinition> LaunchRequested;

        public Difficulty Difficulty => _difficulty;

        public int Slot => _slot;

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
        /// Affiche la proposition de son rang. La première carte d'un pool reste visible même
        /// vide — elle dit alors qu'il n'y a rien à y faire — mais les suivantes s'effacent : trois
        /// cartes dont deux barrées se liraient comme un défaut plutôt que comme un pool étroit.
        /// </summary>
        public void Bind(LevelOffer offer, bool canLaunch)
        {
            IReadOnlyList<LevelDefinition> pool = offer == null
                ? System.Array.Empty<LevelDefinition>()
                : offer.ForDifficulty(_difficulty);

            _proposal = _slot < pool.Count ? pool[_slot] : null;

            bool visible = _proposal != null || _slot == 0;

            if (gameObject.activeSelf != visible)
            {
                gameObject.SetActive(visible);
            }

            if (!visible)
            {
                return;
            }

            if (_difficultyLabel != null)
            {
                // Seule la première carte porte le nom du pool : répété trois fois dans la même
                // colonne, il prendrait la place du seul texte qui distingue les cartes entre elles.
                _difficultyLabel.text = _slot == 0 ? _difficulty.ToString().ToUpperInvariant() : string.Empty;
            }

            if (_nameLabel != null)
            {
                _nameLabel.text = _proposal != null ? _proposal.DisplayName : "aucun niveau";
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
                LaunchRequested?.Invoke(_proposal);
            }
        }
    }
}
