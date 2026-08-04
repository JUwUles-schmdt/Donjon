using System;
using Donjon.Core.Session;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Une ligne de l'écran de session : un joueur, son statut d'hôte et le type d'arme qu'il porte.
    /// L'arme n'y est qu'affichée : elle se choisit à l'armurerie du hub, devant le râtelier, et
    /// non depuis un écran de menu.
    /// </summary>
    public class SessionPlayerRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text _nameLabel;
        [SerializeField] private TMP_Text _weaponLabel;
        [SerializeField] private Button _removeButton;

        private SessionPlayer _player;

        /// <summary>Émis quand l'utilisateur demande le retrait de ce joueur.</summary>
        public event Action<SessionPlayer> RemoveRequested;

        public SessionPlayer Player => _player;

        private void OnEnable()
        {
            if (_removeButton != null)
            {
                _removeButton.onClick.AddListener(OnRemoveClicked);
            }
        }

        private void OnDisable()
        {
            if (_removeButton != null)
            {
                _removeButton.onClick.RemoveListener(OnRemoveClicked);
            }
        }

        /// <summary>Affiche un joueur, ou masque la ligne quand il n'y en a pas.</summary>
        public void Bind(SessionPlayer player)
        {
            _player = player;
            gameObject.SetActive(player != null);

            if (player == null)
            {
                return;
            }

            if (_nameLabel != null)
            {
                _nameLabel.text = player.IsHost ? $"{player.DisplayName}  (hôte)" : player.DisplayName;
            }

            if (_weaponLabel != null)
            {
                _weaponLabel.text = $"Arme : {player.EquippedWeapon}";
            }

            // L'hôte ne peut pas se retirer lui-même : la session perdrait son point d'autorité.
            if (_removeButton != null)
            {
                _removeButton.gameObject.SetActive(!player.IsHost);
            }
        }

        private void OnRemoveClicked()
        {
            if (_player != null)
            {
                RemoveRequested?.Invoke(_player);
            }
        }
    }
}
