using System.Collections.Generic;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Chess
{
    /// <summary>
    /// Niveau du pool difficile : six salles murées à la file, chacune gardée par une pièce plus
    /// forte que la précédente. Abattre la garde ouvre la porte vers la suivante ; franchir la
    /// dernière achève le niveau.
    ///
    /// Il prouve qu'un niveau peut enchaîner ses propres étapes sans que la boucle en sache quoi
    /// que ce soit : elle ne reçoit qu'une réussite, à la fin.
    /// </summary>
    public class ChessLevelController : LevelController
    {
        [Header("Salles")]
        [Tooltip("Une salle par étape, dans l'ordre de difficulté croissante.")]
        [SerializeField] private List<ChessRoom> _rooms = new List<ChessRoom>();

        private int _currentRoom = -1;

        /// <summary>Index de la salle en cours, à partir de 0.</summary>
        public int CurrentRoom => _currentRoom;

        public int RoomCount => _rooms.Count;

        protected override void OnLevelStarted()
        {
            if (_rooms.Count == 0)
            {
                Debug.LogWarning($"{nameof(ChessLevelController)} : aucune salle assignée.");
                ReportFailure();
                return;
            }

            foreach (ChessRoom room in _rooms)
            {
                if (room == null)
                {
                    continue;
                }

                room.Seal();

                if (room.Piece != null)
                {
                    room.Piece.Defeated += OnPieceDefeated;
                }
            }

            EnterNextRoom();
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            foreach (ChessRoom room in _rooms)
            {
                if (room != null && room.Piece != null)
                {
                    room.Piece.Defeated -= OnPieceDefeated;
                }
            }
        }

        private void EnterNextRoom()
        {
            _currentRoom++;

            if (_currentRoom >= _rooms.Count)
            {
                ReportSuccess();
                return;
            }

            ChessRoom room = _rooms[_currentRoom];

            if (room == null || room.Piece == null)
            {
                // Une salle sans garde ne bloque personne : sa porte s'ouvre et on passe.
                room?.OpenDoor();
                EnterNextRoom();
                return;
            }

            room.Awaken();
        }

        private void OnPieceDefeated(ChessPiece piece)
        {
            if (!IsRunning)
            {
                return;
            }

            // La porte de la salle où la pièce vient de tomber, et non celle de la salle courante :
            // deux gardes abattues dans le désordre ouvriraient sinon deux fois le même passage.
            ChessRoom cleared = FindRoomOf(piece);
            cleared?.OpenDoor();

            EnterNextRoom();
        }

        private ChessRoom FindRoomOf(ChessPiece piece)
        {
            foreach (ChessRoom room in _rooms)
            {
                if (room != null && room.Piece == piece)
                {
                    return room;
                }
            }

            return null;
        }
    }
}
