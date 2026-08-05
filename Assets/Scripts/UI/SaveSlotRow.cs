using System;
using Donjon.Core.Save;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Une ligne d'emplacement de sauvegarde : ce qu'il contient, de quoi l'ouvrir et de quoi
    /// l'effacer.
    ///
    /// La ligne ne décide rien, elle relaie : c'est l'écran qui ouvre ou efface, parce qu'il est le
    /// seul à savoir ce qu'il faut rafraîchir ensuite. Effacer un emplacement change l'affichage
    /// des trois — celui qu'on efface se vide, et celui qui était ouvert peut avoir changé.
    /// </summary>
    public class SaveSlotRow : MonoBehaviour
    {
        [SerializeField] private int _slot = 1;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private Button _selectButton;
        [SerializeField] private Button _deleteButton;

        [Header("Couleurs")]
        [SerializeField] private Color _activeColor = new Color(1f, 0.85f, 0.4f);
        [SerializeField] private Color _restingColor = new Color(0.85f, 0.87f, 0.9f);

        /// <summary>Émis quand on demande à reprendre cet emplacement.</summary>
        public event Action<int> SelectRequested;

        /// <summary>Émis quand on demande à l'effacer.</summary>
        public event Action<int> DeleteRequested;

        public int Slot => _slot;

        private void OnEnable()
        {
            if (_selectButton != null)
            {
                _selectButton.onClick.AddListener(OnSelectClicked);
            }

            if (_deleteButton != null)
            {
                _deleteButton.onClick.AddListener(OnDeleteClicked);
            }
        }

        private void OnDisable()
        {
            if (_selectButton != null)
            {
                _selectButton.onClick.RemoveListener(OnSelectClicked);
            }

            if (_deleteButton != null)
            {
                _deleteButton.onClick.RemoveListener(OnDeleteClicked);
            }
        }

        /// <summary>Remet la ligne à l'état du disque, en marquant celui qui est ouvert.</summary>
        public void Refresh()
        {
            bool isActive = SaveSlots.Active == _slot;
            bool exists = SaveSlots.Exists(_slot);

            if (_label != null)
            {
                _label.text = $"Emplacement {_slot} — {SaveSlots.Describe(_slot)}";
                _label.color = isActive ? _activeColor : _restingColor;
            }

            // L'emplacement déjà ouvert ne se réclame pas : le bouton éteint dit lequel des trois
            // est actif, sans avoir à lire la couleur du texte à côté.
            if (_selectButton != null)
            {
                _selectButton.interactable = !isActive;
            }

            // Rien à effacer dans un emplacement vide.
            if (_deleteButton != null)
            {
                _deleteButton.interactable = exists;
            }
        }

        private void OnSelectClicked() => SelectRequested?.Invoke(_slot);

        private void OnDeleteClicked() => DeleteRequested?.Invoke(_slot);
    }
}
