using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Ce qui sort d'un coffre : le symbole de la trouvaille et son nom, qui montent au-dessus du
    /// couvercle et s'effacent.
    ///
    /// Un coffre ouvert ne changeait que de couleur. Le pouvoir tombait dans l'inventaire sans que
    /// rien ne le montre : on savait qu'on avait ouvert quelque chose, jamais quoi — il fallait
    /// ouvrir le panneau de l'équipe pour l'apprendre, c'est-à-dire s'arrêter au milieu d'un dédale
    /// où l'on est poursuivi. La trouvaille se voit maintenant à l'endroit et au moment où on la
    /// prend.
    ///
    /// Le panneau fait face à la caméra à chaque image. Un carré posé dans le monde est illisible
    /// dès qu'on le regarde de côté, et un coffre s'ouvre rarement en lui faisant face.
    /// </summary>
    public class LootPopup : MonoBehaviour
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TMP_Text _label;
        [SerializeField] private CanvasGroup _group;

        [Tooltip("Durée d'affichage, effacement compris.")]
        [SerializeField] private float _seconds = 2.5f;

        [Tooltip("Hauteur dont la trouvaille s'élève pendant ce temps.")]
        [SerializeField] private float _rise = 1.4f;

        private Vector3 _origin;
        private float _endsAt;
        private bool _isShowing;

        /// <summary>Montre une trouvaille. Un second appel remplace ce qui était affiché.</summary>
        public void Show(Sprite icon, Color color, string label)
        {
            if (_icon != null)
            {
                _icon.sprite = icon;
                _icon.color = color;
            }

            if (_label != null)
            {
                _label.text = label;
                _label.color = color;
            }

            _origin = transform.localPosition;
            _endsAt = Time.time + _seconds;
            _isShowing = true;

            gameObject.SetActive(true);
        }

        private void Update()
        {
            if (!_isShowing)
            {
                return;
            }

            float remaining = _endsAt - Time.time;

            if (remaining <= 0f)
            {
                _isShowing = false;
                transform.localPosition = _origin;
                gameObject.SetActive(false);
                return;
            }

            float done = 1f - remaining / Mathf.Max(0.01f, _seconds);
            transform.localPosition = _origin + Vector3.up * (_rise * done);

            // L'effacement ne commence qu'à mi-parcours : une trouvaille qui pâlit dès le premier
            // instant se lit comme une trouvaille qu'on n'a pas eue.
            if (_group != null)
            {
                _group.alpha = Mathf.Clamp01((1f - done) * 2f);
            }

            Camera camera = Camera.main;

            if (camera != null)
            {
                transform.rotation = Quaternion.LookRotation(transform.position - camera.transform.position);
            }
        }
    }
}
