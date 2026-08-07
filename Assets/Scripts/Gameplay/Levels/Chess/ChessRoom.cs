using System;
using System.Collections.Generic;
using Donjon.Core.Net;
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
    ///
    /// Ce qu'une salle a d'imprévisible — le tour que la dame emprunte — est tiré une fois pour
    /// toutes au démarrage du niveau, et non au moment où l'on entre. La différence n'est visible
    /// qu'à plusieurs : les six salles puisent alors dans la suite de la partie d'un seul tenant et
    /// dans le même ordre sur chaque machine, là où un tirage fait à l'ouverture s'intercalerait
    /// entre ceux que l'hôte fait pendant les combats, et donnerait à chacun une dame différente.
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

        /// <summary>Le tour emprunté, tiré au démarrage du niveau. Aucun quand la salle n'emprunte pas.</summary>
        private ChessAbility? _borrowed;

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
        /// Décide de ce que la salle opposera, sans encore rien réveiller.
        ///
        /// Tirée de la suite du niveau et non du hasard du moteur : c'est ce qui fait que les deux
        /// équipiers affronteront la même dame, avec le même tour emprunté. Appelée au démarrage du
        /// niveau pour toutes les salles à la file, de sorte que chaque machine y puise le même
        /// nombre de fois et dans le même ordre.
        /// </summary>
        public void Compose(SessionRandom random)
        {
            _borrowed = null;

            if (_borrowableAbilities.Count == 0 || random == null)
            {
                return;
            }

            // Le tirage a lieu même quand la salle n'empruntera rien : ce sont deux valeurs prises
            // à la suite dans tous les cas, et en sauter une décalerait les salles suivantes.
            bool borrows = random.Chance(_borrowChance);
            ChessAbility candidate = random.Pick(_borrowableAbilities);

            if (borrows)
            {
                _borrowed = candidate;
            }
        }

        /// <summary>
        /// Réveille la garde, avec le tour que <see cref="Compose"/> lui a choisi. Deux visites de
        /// la même salle ne se ressemblent donc pas, la suite du niveau étant elle-même dérivée du
        /// rang auquel il est lancé.
        /// </summary>
        public void Awaken()
        {
            if (_piece == null)
            {
                return;
            }

            if (_borrowed.HasValue)
            {
                _piece.GrantAbility(_borrowed.Value);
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
