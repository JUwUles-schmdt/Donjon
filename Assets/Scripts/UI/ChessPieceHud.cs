using Donjon.Gameplay.Levels.Chess;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// La vie d'une pièce d'échecs, au-dessus de sa tête ou en barre de boss.
    ///
    /// Un seul composant pour les deux : ce qui distingue la barre du roi de celle d'un pion est
    /// son montage — un canevas d'écran d'un côté, un canevas suspendu à la pièce de l'autre — et
    /// non ce qu'elle affiche. En écrire deux les aurait fait diverger au premier réglage.
    /// </summary>
    public class ChessPieceHud : MonoBehaviour
    {
        [SerializeField] private ChessPiece _piece;
        [SerializeField] private Image _fill;
        [SerializeField] private TMP_Text _label;

        [Tooltip("Fait pivoter la barre vers la caméra. Pour les barres suspendues en jeu, pas pour celle du boss.")]
        [SerializeField] private bool _faceCamera;

        [Tooltip("Ce qui est masqué quand la pièce n'est plus là. À défaut, l'objet portant ce composant.")]
        [SerializeField] private GameObject _visuals;

        private void Awake()
        {
            // Une barre suspendue est fille de sa pièce et voyage avec elle : le dédoublement d'un
            // pion en produit donc une copie, qu'il faut rattacher au double et non à l'original.
            if (_piece == null)
            {
                _piece = GetComponentInParent<ChessPiece>();
            }
        }

        private void LateUpdate()
        {
            bool visible = _piece != null && _piece.isActiveAndEnabled && _piece.IsAlive;
            GameObject target = _visuals != null ? _visuals : gameObject;

            if (target != gameObject)
            {
                target.SetActive(visible);
            }

            if (!visible)
            {
                return;
            }

            if (_fill != null)
            {
                _fill.fillAmount = _piece.Health.Ratio;
            }

            if (_label != null)
            {
                _label.text = _piece.DisplayName;
            }

            // En LateUpdate et non en Update : la caméra bouge avec le joueur, et s'orienter avant
            // elle laisserait la barre en retard d'une image, ce qui se voit comme un tremblement.
            if (_faceCamera && Camera.main != null)
            {
                transform.rotation = Camera.main.transform.rotation;
            }
        }
    }
}
