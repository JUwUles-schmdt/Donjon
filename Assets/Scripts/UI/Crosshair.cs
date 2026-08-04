using Donjon.Gameplay.Player;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Le viseur au centre de l'écran : un anneau qui sert aussi de jauge de rechargement.
    ///
    /// L'anneau se vide au moment du coup et se referme au rythme de la cadence de l'arme portée,
    /// si bien que la disponibilité de la frappe se lit là où le regard est déjà posé — sans
    /// descendre vers un coin de l'écran au milieu d'un combat.
    /// </summary>
    public class Crosshair : MonoBehaviour
    {
        [SerializeField] private Image _ring;
        [SerializeField] private Image _dot;

        [Header("Couleurs")]
        [SerializeField] private Color _readyColor = new Color(1f, 1f, 1f, 0.85f);
        [SerializeField] private Color _rechargingColor = new Color(1f, 0.65f, 0.2f, 0.75f);

        private PlayerWeapon _weapon;

        private void Update()
        {
            if (_weapon == null)
            {
                GameObject avatar = LocalAvatar.Find();
                _weapon = avatar == null ? null : avatar.GetComponent<PlayerWeapon>();
            }

            // Un viseur sous un curseur libre ne vise rien : il resterait au centre pendant qu'on
            // clique ailleurs dans un panneau ouvert.
            bool visible = _weapon != null && !InteractablePanel.IsAnyOpen;
            Show(visible);

            if (!visible)
            {
                return;
            }

            bool ready = _weapon.IsAttackReady;

            if (_ring != null)
            {
                _ring.fillAmount = ready ? 1f : _weapon.CooldownProgress;
                _ring.color = ready ? _readyColor : _rechargingColor;
            }

            if (_dot != null)
            {
                _dot.color = ready ? _readyColor : _rechargingColor;
            }
        }

        private void Show(bool visible)
        {
            if (_ring != null)
            {
                _ring.enabled = visible;
            }

            if (_dot != null)
            {
                _dot.enabled = visible;
            }
        }
    }
}
