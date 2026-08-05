using System.Collections.Generic;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Chess
{
    /// <summary>
    /// Niveau du pool difficile : six salles murées à la file, chacune tenue par une pièce plus
    /// redoutable que la précédente. Vider une salle ouvre la porte vers la suivante ; vider la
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

                room.Cleared += OnRoomCleared;
                room.Seal();
            }

            // Seul le garde de la dernière salle voit ses points de vie suivre l'effectif : c'est
            // le boss du niveau, et le seul qu'on affronte sans que le nombre soit déjà sa défense.
            // Fixé ici, au démarrage, parce que c'est le moment où l'équipe est au complet.
            _rooms[_rooms.Count - 1]?.Piece?.ApplyTeamScaling();

            EnterNextRoom();
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            foreach (ChessRoom room in _rooms)
            {
                if (room != null)
                {
                    room.Cleared -= OnRoomCleared;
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

        /// <summary>
        /// Une salle est vide. La porte ouverte est la sienne et non celle de la salle courante :
        /// la salle sait ce qu'elle avait à retenir, y compris les doubles nés en cours de route.
        /// </summary>
        private void OnRoomCleared(ChessRoom room)
        {
            if (!IsRunning)
            {
                return;
            }

            room.OpenDoor();
            EnterNextRoom();
        }
    }
}
