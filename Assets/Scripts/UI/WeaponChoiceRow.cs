using System;
using Donjon.Core.Economy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Une ligne de l'armurerie : un type d'arme, ce qu'il vaut au palier courant, et de quoi
    /// l'équiper. La ligne ne décide rien : elle relaie la demande d'équipement au panneau.
    /// </summary>
    public class WeaponChoiceRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text _nameLabel;
        [SerializeField] private TMP_Text _statsLabel;
        [SerializeField] private TMP_Text _stateLabel;
        [SerializeField] private Button _equipButton;

        private WeaponDefinition _weapon;

        /// <summary>Émis quand l'utilisateur demande à porter l'arme de cette ligne.</summary>
        public event Action<WeaponType> EquipRequested;

        public WeaponDefinition Weapon => _weapon;

        private void OnEnable()
        {
            if (_equipButton != null)
            {
                _equipButton.onClick.AddListener(OnEquipClicked);
            }
        }

        private void OnDisable()
        {
            if (_equipButton != null)
            {
                _equipButton.onClick.RemoveListener(OnEquipClicked);
            }
        }

        /// <summary>Rattache la ligne à un type d'arme, une fois pour toutes.</summary>
        public void Bind(WeaponDefinition weapon)
        {
            _weapon = weapon;

            if (_nameLabel != null)
            {
                _nameLabel.text = weapon != null ? weapon.DisplayName : "—";
            }
        }

        /// <summary>
        /// Remet la ligne à l'état courant : les dégâts affichés tiennent compte du palier acheté,
        /// sinon l'armurerie annoncerait des valeurs que le joueur ne fait plus depuis longtemps.
        /// </summary>
        public void Refresh(WeaponType equipped, ProgressionState progression)
        {
            if (_weapon == null)
            {
                return;
            }

            bool isEquipped = _weapon.WeaponType == equipped;

            if (_statsLabel != null)
            {
                // Dégâts et cadence sont ceux du palier atteint, pas ceux de l'arme neuve : une
                // armurerie qui annoncerait les seconds ferait croire qu'améliorer ne change rien.
                float damage = progression != null ? progression.GetWeaponDamage(_weapon) : _weapon.BaseDamage;
                float rate = progression != null ? progression.GetWeaponAttacksPerSecond(_weapon) : _weapon.AttacksPerSecond;
                float lifeSteal = progression != null ? progression.GetWeaponLifeSteal(_weapon) : 0f;

                string vol = lifeSteal > 0f ? $" · {lifeSteal * 100f:0} % volés" : string.Empty;
                _statsLabel.text = $"{damage:0} dégâts · {rate:0.0}/s · portée {_weapon.Range:0.0}{vol}";
            }

            if (_stateLabel != null)
            {
                _stateLabel.text = isEquipped ? "portée" : string.Empty;
            }

            // L'arme déjà portée reste visible mais ne se réclame pas : le bouton éteint dit
            // lequel des trois choix est actif, sans avoir à lire l'état écrit à côté.
            if (_equipButton != null)
            {
                _equipButton.interactable = !isEquipped;
            }
        }

        private void OnEquipClicked()
        {
            if (_weapon != null)
            {
                EquipRequested?.Invoke(_weapon.WeaponType);
            }
        }
    }
}
