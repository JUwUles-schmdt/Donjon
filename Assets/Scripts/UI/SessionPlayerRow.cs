using System;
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
        [SerializeField] private TMP_Text _weaponLabel;
        [SerializeField] private Button _weaponButton;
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

        private void OnEnable()
        {
            if (_weaponButton != null)
            {
                _weaponButton.onClick.AddListener(OnWeaponCycled);
            }

            if (_removeButton != null)
            {
                _removeButton.onClick.AddListener(OnRemoveClicked);
            }
        }

        private void OnDisable()
        {
            if (_weaponButton != null)
            {
                _weaponButton.onClick.RemoveListener(OnWeaponCycled);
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

            if (_weaponLabel != null)
            {
                _weaponLabel.text = $"{player.EquippedWeapon}  ⟳";
            }

            // L'hôte ne peut pas se retirer lui-même : la session perdrait son point d'autorité.
            if (_removeButton != null)
            {
                _removeButton.gameObject.SetActive(!player.IsHost);
            }
        }

        /// <summary>
        /// Passe au type d'arme suivant. Un bouton qui fait défiler trois valeurs remplace une
        /// liste déroulante : le générateur de montage sait le construire entièrement par code,
        /// là où un TMP_Dropdown exige un gabarit de liste monté à la main.
        /// </summary>
        private void OnWeaponCycled()
        {
            if (_player == null || GameSession.Instance == null)
            {
                return;
            }

            int index = Array.IndexOf(s_weaponOrder, _player.EquippedWeapon);
            int next = (index + 1) % s_weaponOrder.Length;

            GameSession.Instance.TrySetEquippedWeapon(_player.Id, s_weaponOrder[next]);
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
