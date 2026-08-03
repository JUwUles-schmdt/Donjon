using System;
using System.Collections.Generic;
using Donjon.Core.Economy;
using Donjon.Core.Session;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Une ligne de l'écran de session : un joueur, son statut d'hôte et le type d'arme qu'il porte.
    /// Le choix d'arme est individuel ; les paliers, eux, restent communs à l'équipe.
    /// </summary>
    public class SessionPlayerRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text _nameLabel;
        [SerializeField] private TMP_Dropdown _weaponDropdown;
        [SerializeField] private Button _removeButton;

        private SessionPlayer _player;
        private static readonly WeaponType[] s_weaponOrder =
        {
            WeaponType.Epee,
            WeaponType.Rapiere,
            WeaponType.Massue
        };

        /// <summary>Émis quand l'utilisateur demande le retrait de ce joueur.</summary>
        public event Action<SessionPlayer> RemoveRequested;

        public SessionPlayer Player => _player;

        private void Awake()
        {
            PopulateWeaponOptions();
        }

        private void OnEnable()
        {
            PopulateWeaponOptions();

            if (_weaponDropdown != null)
            {
                _weaponDropdown.onValueChanged.AddListener(OnWeaponChosen);
            }

            if (_removeButton != null)
            {
                _removeButton.onClick.AddListener(OnRemoveClicked);
            }
        }

        private void OnDisable()
        {
            if (_weaponDropdown != null)
            {
                _weaponDropdown.onValueChanged.RemoveListener(OnWeaponChosen);
            }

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

            if (_weaponDropdown != null)
            {
                _weaponDropdown.SetValueWithoutNotify(Array.IndexOf(s_weaponOrder, player.EquippedWeapon));
                _weaponDropdown.RefreshShownValue();
            }

            // L'hôte ne peut pas se retirer lui-même : la session perdrait son point d'autorité.
            if (_removeButton != null)
            {
                _removeButton.gameObject.SetActive(!player.IsHost);
            }
        }

        private void PopulateWeaponOptions()
        {
            if (_weaponDropdown == null || _weaponDropdown.options.Count == s_weaponOrder.Length)
            {
                return;
            }

            List<string> options = new List<string>();

            foreach (WeaponType weapon in s_weaponOrder)
            {
                options.Add(weapon.ToString());
            }

            _weaponDropdown.ClearOptions();
            _weaponDropdown.AddOptions(options);
        }

        private void OnWeaponChosen(int index)
        {
            if (_player == null || GameSession.Instance == null)
            {
                return;
            }

            if (index < 0 || index >= s_weaponOrder.Length)
            {
                return;
            }

            GameSession.Instance.TrySetEquippedWeapon(_player.Id, s_weaponOrder[index]);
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
