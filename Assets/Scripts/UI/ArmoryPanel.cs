using System.Collections.Generic;
using Donjon.Core.Economy;
using Donjon.Core.Flow;
using Donjon.Core.Session;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// L'armurerie du hub : c'est ici, et nulle part ailleurs, qu'un joueur choisit l'arme qu'il
    /// porte. Le choix est individuel — chacun équipe la sienne à son passage — là où les paliers
    /// achetés au shop restent communs à l'équipe. Ses lignes viennent du catalogue d'armes et non
    /// d'une liste codée en dur.
    /// </summary>
    public class ArmoryPanel : InteractablePanel
    {
        [SerializeField] private WeaponChoiceRow _rowTemplate;
        [SerializeField] private Transform _rowsRoot;
        [SerializeField] private TMP_Text _messageLabel;
        [SerializeField] private Button _closeButton;

        private readonly List<WeaponChoiceRow> _rows = new List<WeaponChoiceRow>();
        private bool _isBuilt;

        protected override void OnEnable()
        {
            base.OnEnable();

            if (_closeButton != null)
            {
                _closeButton.onClick.AddListener(Close);
            }

            if (GameSession.Instance != null)
            {
                GameSession.Instance.PlayerEquipmentChanged += OnEquipmentChanged;
            }

            BuildRows();
            Refresh();
        }

        protected override void OnDisable()
        {
            base.OnDisable();

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveListener(Close);
            }

            if (GameSession.Instance != null)
            {
                GameSession.Instance.PlayerEquipmentChanged -= OnEquipmentChanged;
            }
        }

        private void BuildRows()
        {
            if (_isBuilt)
            {
                return;
            }

            WeaponCatalog catalog = GameFlowController.Instance?.WeaponCatalog;

            if (catalog == null || _rowTemplate == null || _rowsRoot == null)
            {
                return;
            }

            // Le gabarit sert de moule et ne s'affiche pas lui-même.
            _rowTemplate.gameObject.SetActive(false);

            foreach (WeaponDefinition weapon in catalog.Weapons)
            {
                if (weapon == null)
                {
                    continue;
                }

                WeaponChoiceRow row = Instantiate(_rowTemplate, _rowsRoot);
                row.gameObject.SetActive(true);
                row.name = $"Row_{weapon.WeaponType}";
                row.Bind(weapon);
                row.EquipRequested += OnEquipRequested;
                _rows.Add(row);
            }

            _isBuilt = true;
        }

        private void OnEquipRequested(WeaponType weaponType)
        {
            SessionPlayer player = GameSession.Instance?.LocalPlayer;

            if (player == null)
            {
                SetMessage("Aucun joueur local : impossible de changer d'arme.");
                return;
            }

            // Chacun n'équipe que son propre avatar : l'armurerie ne touche pas à l'arme des autres,
            // même chez l'hôte.
            GameSession.Instance.TrySetEquippedWeapon(player.Id, weaponType);
        }

        private void OnEquipmentChanged(SessionPlayer player) => Refresh();

        private void Refresh()
        {
            SessionPlayer player = GameSession.Instance?.LocalPlayer;
            ProgressionState progression = GameFlowController.Instance?.Progression;
            WeaponType equipped = player?.EquippedWeapon ?? WeaponType.Epee;

            foreach (WeaponChoiceRow row in _rows)
            {
                if (row != null)
                {
                    row.Refresh(equipped, progression);
                }
            }

            if (_rows.Count == 0)
            {
                SetMessage("Aucune arme au catalogue : relance « Donjon/Monter le projet ».");
                return;
            }

            SetMessage(player == null
                ? "Aucun joueur local : l'arme portée ne peut pas changer."
                : $"{player.DisplayName} porte : {equipped}");
        }

        private void SetMessage(string message)
        {
            if (_messageLabel != null)
            {
                _messageLabel.text = message;
            }
        }
    }
}
