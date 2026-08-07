using Donjon.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Ce dont on dispose, en bas à droite de l'écran : le tour de l'arme et son délai de réemploi,
    /// et l'actif trouvé qu'on tient en main.
    ///
    /// Le délai n'était visible nulle part. On appuyait, il ne se passait rien, et rien ne disait si
    /// c'était trop tôt ou si la touche était morte — le seul moyen de le savoir était de réessayer
    /// jusqu'à ce que ça marche. Un arc qui se remplit et un chiffre qui descend répondent à la
    /// question avant qu'on la pose.
    ///
    /// L'actif l'accompagne parce que les deux se posent la même question au même instant : qu'est-ce
    /// que je peux dépenser, là, maintenant. L'un revient tout seul, l'autre ne sert qu'une fois, et
    /// c'est justement cette différence qu'on veut voir côte à côte.
    ///
    /// L'état est relu à chaque image plutôt qu'écouté, comme le reste de l'ATH : l'avatar peut
    /// disparaître et revenir, et un abonnement pris sur le précédent laisserait l'affichage figé.
    /// </summary>
    public class PlayerAbilityHud : MonoBehaviour
    {
        [Header("Tour de l'arme")]
        [SerializeField] private Image _cooldownFill;
        [SerializeField] private TMP_Text _cooldownLabel;

        [Header("Actif trouvé")]
        [SerializeField] private GameObject _powerRoot;
        [SerializeField] private Image _powerIcon;
        [SerializeField] private TMP_Text _powerCooldownLabel;

        [Tooltip("Les symboles des trouvailles, dans l'ordre de PowerUpKind.")]
        [SerializeField] private Sprite[] _powerIcons = new Sprite[6];

        [Header("Couleurs")]
        [SerializeField] private Color _readyColor = new Color(0.95f, 0.9f, 0.6f, 0.95f);
        [SerializeField] private Color _waitingColor = new Color(0.5f, 0.55f, 0.65f, 0.9f);

        private PlayerSpell _spell;
        private PlayerPowerUps _powers;

        private void Update()
        {
            if (_spell == null || _powers == null)
            {
                GameObject avatar = LocalAvatar.Find();
                _spell = avatar == null ? null : avatar.GetComponent<PlayerSpell>();
                _powers = avatar == null ? null : avatar.GetComponent<PlayerPowerUps>();
            }

            RefreshCooldown();
            RefreshPower();
        }

        private void RefreshCooldown()
        {
            // Pas d'avatar : masquer plutôt que d'afficher un arc vide, qui se lirait comme un tour
            // indisponible pour toujours.
            if (_cooldownFill != null)
            {
                _cooldownFill.transform.parent.gameObject.SetActive(_spell != null);
            }

            if (_spell == null)
            {
                return;
            }

            bool ready = _spell.IsSpellReady;

            if (_cooldownFill != null)
            {
                _cooldownFill.fillAmount = ready ? 1f : _spell.CooldownProgress;
                _cooldownFill.color = ready ? _readyColor : _waitingColor;
            }

            if (_cooldownLabel != null)
            {
                // Arrondi au-dessus : à 0,2 seconde près, un « 0 » affiché sur un tour qui n'est pas
                // encore revenu ferait mentir le chiffre au moment précis où on le regarde.
                _cooldownLabel.text = ready ? "PRÊT" : Mathf.CeilToInt(_spell.CooldownRemaining).ToString();
                _cooldownLabel.color = ready ? _readyColor : _waitingColor;
            }
        }

        private void RefreshPower()
        {
            bool carried = _powers != null && _powers.HasActive;

            if (_powerRoot != null)
            {
                _powerRoot.SetActive(carried);
            }

            if (!carried || _powerIcon == null)
            {
                return;
            }

            int index = (int)_powers.Active;

            if (_powerIcons != null && index >= 0 && index < _powerIcons.Length)
            {
                _powerIcon.sprite = _powerIcons[index];
            }

            // Éteint pendant son délai, rendu à sa couleur quand il revient : l'actif se rallume,
            // et c'est ce rallumage qu'on guette du coin de l'œil sans quitter le combat des yeux.
            bool ready = _powers.IsActiveReady;
            Color tint = PowerUpVisuals.ColorOf(_powers.Active);
            _powerIcon.color = ready ? tint : new Color(tint.r, tint.g, tint.b, 0.25f);

            if (_powerCooldownLabel != null)
            {
                _powerCooldownLabel.text = ready ? string.Empty : Mathf.CeilToInt(_powers.ActiveCooldownRemaining).ToString();
            }
        }
    }
}
