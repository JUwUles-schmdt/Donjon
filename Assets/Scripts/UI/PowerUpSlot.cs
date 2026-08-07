using Donjon.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Une case du panneau des trouvailles : le symbole d'un pouvoir, et ce qu'on en porte.
    ///
    /// La case est montrée même vide, en gris. C'est ce qui fait du panneau une table de ce que le
    /// dédale peut donner, et pas seulement de ce qu'on a déjà : survoler une case éteinte apprend
    /// ce qu'il y a à gagner à ouvrir un coffre de plus, ce qu'un emplacement absent n'apprendrait
    /// à personne.
    /// </summary>
    public class PowerUpSlot : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private PowerUpKind _kind;
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _countLabel;
        [SerializeField] private TooltipBubble _tooltip;

        [Header("Couleurs")]
        [Tooltip("La teinte du symbole quand la trouvaille est portée.")]
        [SerializeField] private Color _carriedTint = Color.white;

        [Tooltip("La teinte du symbole tant qu'on ne l'a pas ramassée.")]
        [SerializeField] private Color _emptyTint = new Color(1f, 1f, 1f, 0.22f);

        private string _description;

        public PowerUpKind Kind => _kind;

        /// <summary>
        /// Affiche ce que le joueur porte de cette trouvaille. Un compte de zéro éteint la case sans
        /// la masquer ; au-delà de un, le nombre s'écrit — c'est le seul moyen de voir qu'un passif
        /// a été ramassé deux fois, ses effets se confondant une fois appliqués.
        /// </summary>
        public void Bind(int count, string description)
        {
            _description = description;

            if (_icon != null)
            {
                _icon.color = count > 0 ? _carriedTint : _emptyTint;
            }

            if (_countLabel != null)
            {
                _countLabel.text = count > 1 ? $"×{count}" : string.Empty;
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            _tooltip?.Show(PlayerPowerUps.NameOf(_kind), _description, transform as RectTransform);
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            _tooltip?.Hide();
        }

        private void OnDisable()
        {
            // Le panneau se referme sur une case survolée : sans cela la bulle resterait allumée
            // derrière lui, seule au milieu de l'écran, jusqu'au prochain survol.
            _tooltip?.Hide();
        }
    }
}
