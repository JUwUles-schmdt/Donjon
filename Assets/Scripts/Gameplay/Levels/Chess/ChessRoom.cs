using System;
using System.Collections.Generic;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Chess
{
    /// <summary>
    /// Une salle du niveau Échecs : quatre murs, la pièce qui la garde, et la porte qui mène à la
    /// suivante. Vider la salle ouvre la porte.
    ///
    /// Vider, et non abattre la garde : le pion se dédouble, et une porte qui s'ouvrirait à la
    /// mort de l'original laisserait l'équipe filer en abandonnant les doubles derrière elle.
    /// La salle suit donc tout ce qui vit chez elle, y compris ce qui est né après son ouverture.
    ///
    /// Les salles existent toutes dès le départ, murées ; c'est la garde qui est tenue à l'écart
    /// jusqu'à ce qu'on entre. Sans cela elle frapperait à travers les murs : sa portée se mesure
    /// à vol d'oiseau, et rien dans le décor n'arrête un calcul de distance.
    /// </summary>
    public class ChessRoom : MonoBehaviour
    {
        [SerializeField] private ChessPiece _piece;

        [Tooltip("Le battant qui ferme le passage vers la salle suivante. Absent sur la dernière.")]
        [SerializeField] private GameObject _door;

        [Header("Emprunt de tour")]
        [Tooltip("Capacités qu'une dame peut emprunter aux pièces déjà rencontrées.")]
        [SerializeField] private List<ChessAbility> _borrowableAbilities = new List<ChessAbility>();

        [Tooltip("Chance que la garde de cette salle reçoive une capacité empruntée à son réveil.")]
        [SerializeField, Range(0f, 1f)] private float _borrowChance;

        private readonly List<ChessPiece> _living = new List<ChessPiece>();

        /// <summary>Émis quand plus rien ne vit dans la salle.</summary>
        public event Action<ChessRoom> Cleared;

        public ChessPiece Piece => _piece;

        public bool IsDoorOpen => _door == null || !_door.activeSelf;

        public int LivingCount => _living.Count;

        /// <summary>Remet la salle dans son état de départ : porte close, garde en attente.</summary>
        public void Seal()
        {
            if (_door != null)
            {
                _door.SetActive(true);
            }

            foreach (ChessPiece piece in _living)
            {
                Forget(piece);
            }

            _living.Clear();

            if (_piece != null)
            {
                _piece.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Réveille la garde. C'est ici que la dame tire au sort le tour qu'elle emprunte, et non
        /// au montage : deux visites de la même salle ne doivent pas se ressembler.
        /// </summary>
        public void Awaken()
        {
            if (_piece == null)
            {
                return;
            }

            if (_borrowableAbilities.Count > 0 && UnityEngine.Random.value <= _borrowChance)
            {
                _piece.GrantAbility(_borrowableAbilities[UnityEngine.Random.Range(0, _borrowableAbilities.Count)]);
            }

            Track(_piece);
            _piece.gameObject.SetActive(true);
        }

        /// <summary>Ouvre le passage vers la salle suivante.</summary>
        public void OpenDoor()
        {
            if (_door != null)
            {
                _door.SetActive(false);
            }
        }

        private void Track(ChessPiece piece)
        {
            if (piece == null || _living.Contains(piece))
            {
                return;
            }

            _living.Add(piece);
            piece.Defeated += OnPieceDefeated;
            piece.Cloned += OnPieceCloned;
        }

        private void Forget(ChessPiece piece)
        {
            if (piece == null)
            {
                return;
            }

            piece.Defeated -= OnPieceDefeated;
            piece.Cloned -= OnPieceCloned;
        }

        /// <summary>Un double vient de naître : il compte comme tout le reste, et peut se dédoubler à son tour.</summary>
        private void OnPieceCloned(ChessPiece clone)
        {
            Track(clone);
        }

        private void OnPieceDefeated(ChessPiece piece)
        {
            Forget(piece);
            _living.Remove(piece);

            if (_living.Count == 0)
            {
                Cleared?.Invoke(this);
            }
        }
    }
}
