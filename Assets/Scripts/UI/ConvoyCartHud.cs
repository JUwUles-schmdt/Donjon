using Donjon.Gameplay.Levels.Convoy;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// La structure de la charrette, suspendue au-dessus d'elle.
    ///
    /// En l'air et non dans un coin de l'écran : c'est la charrette qu'on défend, et l'on regarde
    /// déjà dans sa direction quand on la défend. Une jauge posée ailleurs obligerait à quitter des
    /// yeux ce qui est en train d'être cassé pour savoir dans quel état c'est.
    ///
    /// Elle se tourne vers la caméra à chaque image, comme les barres des pièces d'échecs : une
    /// jauge vue de profil ne se lit pas.
    /// </summary>
    public class ConvoyCartHud : MonoBehaviour
    {
        [SerializeField] private ConvoyCart _cart;
        [SerializeField] private Image _fill;

        [Header("Couleurs")]
        [SerializeField] private Color _healthyColor = new Color(0.55f, 0.75f, 0.45f, 0.95f);
        [SerializeField] private Color _brokenColor = new Color(0.9f, 0.35f, 0.3f, 0.95f);

        private void Awake()
        {
            if (_cart == null)
            {
                _cart = GetComponentInParent<ConvoyCart>();
            }
        }

        private void LateUpdate()
        {
            if (_cart == null)
            {
                return;
            }

            if (_fill != null)
            {
                float ratio = _cart.Structure.Ratio;
                _fill.fillAmount = ratio;

                // Elle vire au rouge à mesure qu'elle cède : la couleur dit l'urgence avant que la
                // longueur ne la dise, et c'est ce qu'on perçoit du coin de l'œil.
                _fill.color = Color.Lerp(_brokenColor, _healthyColor, ratio);
            }

            // En LateUpdate : la caméra bouge avec le joueur, et s'orienter avant elle laisserait
            // la jauge en retard d'une image, ce qui se voit comme un tremblement.
            if (Camera.main != null)
            {
                transform.rotation = Camera.main.transform.rotation;
            }
        }
    }
}
