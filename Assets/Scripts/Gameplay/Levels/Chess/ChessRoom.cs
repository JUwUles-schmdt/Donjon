using UnityEngine;

namespace Donjon.Gameplay.Levels.Chess
{
    /// <summary>
    /// Une salle du niveau Échecs : quatre murs, la pièce qui la garde, et la porte qui mène à la
    /// suivante. Abattre la pièce ouvre la porte.
    ///
    /// Les salles existent toutes dès le départ, murées ; c'est la pièce qui est tenue à l'écart
    /// jusqu'à ce qu'on entre. Sans cela elle frapperait à travers les murs : sa portée se mesure
    /// à vol d'oiseau, et rien dans le décor n'arrête un calcul de distance.
    /// </summary>
    public class ChessRoom : MonoBehaviour
    {
        [SerializeField] private ChessPiece _piece;

        [Tooltip("Le battant qui ferme le passage vers la salle suivante. Absent sur la dernière.")]
        [SerializeField] private GameObject _door;

        public ChessPiece Piece => _piece;

        public bool IsDoorOpen => _door == null || !_door.activeSelf;

        /// <summary>Remet la salle dans son état de départ : porte close, pièce en attente.</summary>
        public void Seal()
        {
            if (_door != null)
            {
                _door.SetActive(true);
            }

            if (_piece != null)
            {
                _piece.gameObject.SetActive(false);
            }
        }

        /// <summary>Réveille la pièce. Appelé quand l'équipe entre dans la salle.</summary>
        public void Awaken()
        {
            if (_piece != null)
            {
                _piece.gameObject.SetActive(true);
            }
        }

        /// <summary>Ouvre le passage vers la salle suivante.</summary>
        public void OpenDoor()
        {
            if (_door != null)
            {
                _door.SetActive(false);
            }
        }
    }
}
