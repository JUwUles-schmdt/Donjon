using System.Collections.Generic;
using Donjon.Core.Economy;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using Donjon.Core.Net;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// La fenêtre d'essai, ouverte par F1 : aller droit à un niveau, se donner de l'or, monter un
    /// palier.
    ///
    /// Elle existe parce que la boucle du jeu est un chemin long. Éprouver un défaut du dédale
    /// demandait de partir du menu, d'ouvrir une partie, d'entrer au hub, d'attendre une offre qui
    /// propose ce niveau-là — un tirage, donc pas toujours — puis de le lancer. À deux machines,
    /// tout cela en double et synchronisé. Ce qu'on veut voir se trouvait à quatre minutes de
    /// distance de chaque essai.
    ///
    /// <b>Elle n'est pas un chemin de jeu, et ne triche pas avec l'autorité.</b> Tout ce qu'elle
    /// demande passe par les mêmes portes que le reste — <see cref="GameFlowController.StartLevel"/>
    /// pour un niveau, la progression pour l'or et les paliers — si bien qu'un client qui l'ouvre
    /// obtient ce qu'un client a le droit d'obtenir, et rien de plus. Une fenêtre qui court-
    /// circuiterait l'hôte donnerait deux jeux différents sur les deux écrans, et l'on croirait
    /// avoir trouvé un défaut qu'on vient de fabriquer.
    ///
    /// Sa touche est lue sur le clavier directement, sans passer par les actions du jeu : c'est un
    /// outil, il n'a pas à figurer dans les commandes qu'un joueur peut remapper, ni à réclamer une
    /// ligne dans le fichier d'entrées.
    /// </summary>
    public class DebugPanel : InteractablePanel
    {
        [Tooltip("Où les boutons de niveau sont empilés.")]
        [SerializeField] private Transform _levelRoot;

        [Tooltip("Le modèle de bouton, éteint, recopié pour chaque niveau du catalogue.")]
        [SerializeField] private Button _levelButtonTemplate;

        [SerializeField] private TMP_Text _statusLabel;
        [SerializeField] private Button _goldButton;
        [SerializeField] private Button _upgradeButton;
        [SerializeField] private Button _closeButton;

        [Tooltip("Ce que le bouton d'or verse d'un coup.")]
        [SerializeField] private int _goldPerClick = 500;

        private readonly List<Button> _levelButtons = new List<Button>();
        private bool _isBuilt;

        protected override void OnEnable()
        {
            base.OnEnable();

            BuildLevelButtons();
            Refresh();

            if (_goldButton != null)
            {
                _goldButton.onClick.AddListener(OnGoldClicked);
            }

            if (_upgradeButton != null)
            {
                _upgradeButton.onClick.AddListener(OnUpgradeClicked);
            }

            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(Close);
            }
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            if (_goldButton != null)
            {
                _goldButton.onClick.RemoveListener(OnGoldClicked);
            }

            if (_upgradeButton != null)
            {
                _upgradeButton.onClick.RemoveListener(OnUpgradeClicked);
            }

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(Close);
            }
        }

        /// <summary>
        /// Un bouton par niveau du catalogue, monté à la première ouverture.
        ///
        /// À l'ouverture et non au montage : le catalogue est une référence sérialisée de la boucle,
        /// et la boucle n'existe qu'une fois la partie ouverte. Monter ces boutons dans l'éditeur
        /// aurait figé la liste des niveaux du jour dans chaque scène.
        /// </summary>
        private void BuildLevelButtons()
        {
            if (_isBuilt || _levelRoot == null || _levelButtonTemplate == null)
            {
                return;
            }

            LevelCatalog catalog = GameFlowController.Instance?.LevelCatalog;

            if (catalog == null)
            {
                return;
            }

            _isBuilt = true;

            foreach (LevelDefinition level in catalog.Levels)
            {
                if (level == null)
                {
                    continue;
                }

                Button button = Instantiate(_levelButtonTemplate, _levelRoot);
                button.gameObject.SetActive(true);
                button.name = $"Level_{level.Id}";

                TMP_Text label = button.GetComponentInChildren<TMP_Text>(true);

                if (label != null)
                {
                    label.text = $"{level.DisplayName}  ({level.Difficulty})";
                }

                LevelDefinition captured = level;
                button.onClick.AddListener(() => OnLevelClicked(captured));

                _levelButtons.Add(button);
            }
        }

        /// <summary>
        /// Lance le niveau demandé, chez l'hôte seul.
        ///
        /// Un client qui le demanderait ne ferait rien de bon : c'est l'hôte qui charge les scènes
        /// pour toute la table, et un client qui basculerait la sienne se retrouverait à jouer seul
        /// dans un niveau que personne d'autre ne simule. La fenêtre le dit plutôt que de laisser
        /// croire à une panne.
        /// </summary>
        private void OnLevelClicked(LevelDefinition level)
        {
            GameFlowController flow = GameFlowController.Instance;

            if (flow == null)
            {
                Say("Aucune boucle de jeu active.");
                return;
            }

            if (!NetworkAuthority.IsHost && !NetworkAuthority.IsOffline)
            {
                Say("Seul l'hôte peut lancer un niveau.");
                return;
            }

            Close();
            flow.TryStartLevel(level);
        }

        /// <summary>
        /// Verse de l'or. Par la même porte que les récompenses de niveau : chez un client, elle
        /// refuse, et c'est la bonne réponse — une cagnotte qu'un client s'accorderait serait
        /// effacée au premier état que l'hôte redescend.
        /// </summary>
        private void OnGoldClicked()
        {
            GameFlowController flow = GameFlowController.Instance;

            if (flow?.Progression == null)
            {
                Say("Aucune progression active.");
                return;
            }

            Say(flow.Progression.TryGrantReward(_goldPerClick)
                ? $"+{_goldPerClick} or."
                : "Seul l'hôte peut verser de l'or.");

            Refresh();
        }

        /// <summary>
        /// Monte d'un cran la première piste qui accepte de l'être, et le dit. Toutes les monter
        /// d'un coup irait plus vite, mais on ne saurait plus laquelle vient de changer.
        /// </summary>
        private void OnUpgradeClicked()
        {
            GameFlowController flow = GameFlowController.Instance;

            if (flow?.Progression == null)
            {
                Say("Aucune progression active.");
                return;
            }

            foreach (UpgradeKey key in System.Enum.GetValues(typeof(UpgradeKey)))
            {
                if (flow.Progression.TryPurchaseNextTier(key, out PurchaseRefusal refusal))
                {
                    Say($"{key} : palier acheté.");
                    Refresh();
                    return;
                }

                // Une piste au maximum n'est pas un mur : on passe à la suivante. Les autres refus
                // — pas d'or, pas l'autorité — valent pour toutes, et il n'y a rien à essayer de
                // plus : on les dit et on s'arrête.
                if (refusal == PurchaseRefusal.PalierMaximal)
                {
                    continue;
                }

                Say(flow.Progression.Describe(key, refusal));
                return;
            }

            Say("Toutes les pistes sont au maximum.");
        }

        private void Refresh()
        {
            if (_statusLabel == null || _statusLabel.text.Length > 0 && !_isBuilt)
            {
                return;
            }

            GameFlowController flow = GameFlowController.Instance;

            if (flow?.Progression == null)
            {
                _statusLabel.text = "Aucune partie en cours.";
                return;
            }

            string role = NetworkAuthority.IsOffline ? "solo" : NetworkAuthority.IsHost ? "hôte" : "client";
            _statusLabel.text = $"Or : {flow.Progression.Wallet.Balance}   —   {role}";
        }

        private void Say(string message)
        {
            if (_statusLabel != null)
            {
                _statusLabel.text = message;
            }
        }
    }
}
