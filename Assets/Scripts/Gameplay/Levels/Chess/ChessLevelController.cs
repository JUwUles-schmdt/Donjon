using System.Collections.Generic;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Chess
{
    /// <summary>
    /// Niveau du pool difficile : une suite de salles, chacune gardée par une pièce plus forte que
    /// la précédente. Il prouve qu'un niveau peut enchaîner ses propres étapes sans que la boucle
    /// en sache quoi que ce soit.
    /// </summary>
    public class ChessLevelController : LevelController
    {
        [Header("Salles")]
        [Tooltip("Une pièce par salle, dans l'ordre de difficulté croissante : pion, fou, cavalier.")]
        [SerializeField] private List<ChessPiece> _rooms = new List<ChessPiece>();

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

            foreach (ChessPiece piece in _rooms)
            {
                if (piece == null)
                {
                    continue;
                }

                piece.Defeated += OnPieceDefeated;
                piece.gameObject.SetActive(false);
            }

            OpenNextRoom();
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            foreach (ChessPiece piece in _rooms)
            {
                if (piece != null)
                {
                    piece.Defeated -= OnPieceDefeated;
                }
            }
        }

        private void OpenNextRoom()
        {
            _currentRoom++;

            if (_currentRoom >= _rooms.Count)
            {
                ReportSuccess();
                return;
            }

            ChessPiece piece = _rooms[_currentRoom];

            if (piece == null)
            {
                // Une salle vide ne bloque pas la progression : on passe à la suivante.
                OpenNextRoom();
                return;
            }

            piece.gameObject.SetActive(true);
        }

        private void OnPieceDefeated(ChessPiece piece)
        {
            if (!IsRunning)
            {
                return;
            }

            OpenNextRoom();
        }
    }
}
