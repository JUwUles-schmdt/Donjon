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
    ///
    /// Il lit la pièce et rien d'autre, et c'est ce qui lui permet d'être resté tel quel quand le
    /// jeu est passé à plusieurs : la vie et l'annonce qu'il montre ne sont plus calculées ici en
    /// partie, elles arrivent de l'hôte et se posent dans la pièce elle-même. Un affichage qui
    /// aurait su distinguer les deux cas aurait eu deux façons de mentir au lieu d'une.
    /// </summary>
    public class ChessPieceHud : MonoBehaviour
    {
        [SerializeField] private ChessPiece _piece;
        [SerializeField] private Image _fill;
        [SerializeField] private TMP_Text _label;

        [Tooltip("Ce que la pièce s'apprête à faire. La couleur de son corps le dit déjà dans la salle ; ce texte le dit à qui regardait ailleurs.")]
        [SerializeField] private TMP_Text _actionLabel;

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
                // L'annonce est posée hors du cadre masqué : sans ce nettoyage, « à découvert »
                // resterait affiché au-dessus d'une pièce qui n'est plus là.
                if (_actionLabel != null)
                {
                    _actionLabel.text = string.Empty;
                }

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

            if (_actionLabel != null)
            {
                _actionLabel.text = ActionLabel();
            }

            // En LateUpdate et non en Update : la caméra bouge avec le joueur, et s'orienter avant
            // elle laisserait la barre en retard d'une image, ce qui se voit comme un tremblement.
            if (_faceCamera && Camera.main != null)
            {
                transform.rotation = Camera.main.transform.rotation;
            }
        }

        /// <summary>
        /// Met en mots ce que la pièce prépare. Chaque annonce dit aussi quoi en faire : lire
        /// « il charge » sans savoir qu'il faut quitter sa ligne ne sert à rien la première fois,
        /// et c'est la première fois qui compte.
        /// </summary>
        private string ActionLabel()
        {
            switch (_piece.CurrentAction)
            {
                case ChessPiece.Action.AnnonceFrappe:
                    return "ELLE ARME SON COUP";
                case ChessPiece.Action.AnnonceClonage:
                    return "ELLE SE DÉDOUBLE";
                case ChessPiece.Action.AnnonceTeleportation:
                    return "ELLE DISPARAÎT — regardez derrière vous";
                case ChessPiece.Action.AnnonceCharge:
                    return "ELLE S'ÉLANCE — dégagez sa ligne";
                case ChessPiece.Action.Charge:
                    return "CHARGE";
                case ChessPiece.Action.Fuite:
                    return "ELLE ROMPT — achevez-la ou laissez-la partir";
                default:
                    return string.Empty;
            }
        }
    }
}
