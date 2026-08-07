using TMPro;
using UnityEngine;

namespace Donjon.UI
{
    /// <summary>
    /// La bulle qui explique ce que le curseur survole.
    ///
    /// Une seule pour tout le panneau, déplacée d'un élément à l'autre : autant de bulles que
    /// d'éléments aurait demandé de toutes les éteindre à chaque mouvement, et il en serait resté
    /// une allumée le jour où l'on en oublie une.
    ///
    /// Elle se pose au-dessus de ce qu'elle décrit, jamais dessus : une infobulle qui recouvre son
    /// propre déclencheur fait sortir le curseur de la zone survolée, ce qui la referme aussitôt et
    /// la fait clignoter tant qu'on ne bouge pas.
    /// </summary>
    public class TooltipBubble : MonoBehaviour
    {
        [SerializeField] private RectTransform _bubble;
        [SerializeField] private TMP_Text _titleLabel;
        [SerializeField] private TMP_Text _bodyLabel;

        [Tooltip("Écart entre le haut de l'élément survolé et le bas de la bulle.")]
        [SerializeField] private float _gap = 10f;

        private void Awake()
        {
            Hide();
        }

        public void Show(string title, string body, RectTransform anchor)
        {
            if (_bubble == null || anchor == null)
            {
                return;
            }

            if (_titleLabel != null)
            {
                _titleLabel.text = title;
            }

            if (_bodyLabel != null)
            {
                _bodyLabel.text = body;
            }

            _bubble.gameObject.SetActive(true);

            // La position passe par le repère du monde plutôt que par des coordonnées d'ancrage :
            // la bulle et l'élément survolé ne vivent pas au même endroit de la hiérarchie, et
            // c'est le seul point de vue qu'ils partagent — quelle que soit l'échelle du canevas.
            _bubble.position = anchor.TransformPoint(new Vector3(0f, anchor.rect.yMax + _gap, 0f));
        }

        public void Hide()
        {
            if (_bubble != null)
            {
                _bubble.gameObject.SetActive(false);
            }
        }
    }
}
