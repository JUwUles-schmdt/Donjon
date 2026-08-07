using System.Collections.Generic;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using Donjon.Core.Net;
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
    ///
    /// L'avancée d'une salle à l'autre est annoncée, et c'est le seul de ses états qui ait besoin
    /// de l'être. Elle est indéductible chez un client pour une raison structurelle : c'est la
    /// salle qui recense ce qui vit chez elle, et ce recensement — doubles nés en cours de combat
    /// compris — n'existe que chez celui qui simule les pièces. Un client verrait bien tomber la
    /// dernière garde ; rien ne lui dirait qu'il n'en reste aucune.
    /// </summary>
    public class ChessLevelController : LevelController
    {
        [Header("Salles")]
        [Tooltip("Une salle par étape, dans l'ordre de difficulté croissante.")]
        [SerializeField] private List<ChessRoom> _rooms = new List<ChessRoom>();

        private int _currentRoom = -1;

        /// <summary>
        /// Le dernier rang annoncé, ou moins un.
        ///
        /// Il est gardé parce que l'annonce peut précéder le démarrage du niveau chez celui qui la
        /// reçoit : le canal écoute dès le chargement de la scène, alors que le contrôleur n'ouvre
        /// ses salles qu'une fois l'équipe au complet. Sans cette mémoire, l'ouverture de la
        /// première salle tomberait dans le vide, serait murée un instant plus tard par la remise à
        /// zéro du démarrage, et le client resterait devant une porte close que rien ne rouvrirait.
        /// </summary>
        private int _announcedRoom = -1;

        /// <summary>Index de la salle en cours, à partir de 0.</summary>
        public int CurrentRoom => _currentRoom;

        public int RoomCount => _rooms.Count;

        protected override void OnEnable()
        {
            base.OnEnable();
            NetMessageRelay.Listen(NetMessageKind.EtatNiveau, OnLevelStateReceived);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            NetMessageRelay.Forget(NetMessageKind.EtatNiveau, OnLevelStateReceived);
        }

        protected override void OnLevelStarted()
        {
            if (_rooms.Count == 0)
            {
                Debug.LogWarning($"{nameof(ChessLevelController)} : aucune salle assignée.");
                ReportFailure();
                return;
            }

            _currentRoom = -1;

            foreach (ChessRoom room in _rooms)
            {
                if (room == null)
                {
                    continue;
                }

                room.Cleared += OnRoomCleared;
                room.Seal();
            }

            // La suite du niveau est ouverte, puis les six salles y puisent à la file. Ce bloc est
            // le seul tirage commun du niveau : il a lieu sur chaque machine, avant tout ce que
            // l'hôte tirera ensuite pour lui seul, et c'est cet ordre qui garantit que les deux
            // équipiers rencontreront la même dame.
            SessionRandom.BeginLevel(Definition != null ? Definition.Id : gameObject.scene.name);

            foreach (ChessRoom room in _rooms)
            {
                room?.Compose(SessionRandom.Level);
            }

            // Seul le garde de la dernière salle voit ses points de vie suivre l'effectif : c'est
            // le boss du niveau, et le seul qu'on affronte sans que le nombre soit déjà sa défense.
            // Fixé ici, au démarrage, parce que c'est le moment où l'équipe est au complet.
            _rooms[_rooms.Count - 1]?.Piece?.ApplyTeamScaling();

            // Un client n'ouvre aucune salle de lui-même : la première lui sera annoncée comme
            // toutes les autres. C'est ce qui met les deux équipes devant la même porte au même
            // instant, plutôt que devant deux portes que chacun aurait ouvertes à son rythme.
            if (NetworkAuthority.IsHost)
            {
                EnterNextRoom();
                return;
            }

            EnterRoom(_announcedRoom);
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

        /// <summary>
        /// Passe à la salle suivante et l'annonce. Réservée à l'hôte : c'est lui qui constate
        /// qu'une salle est vide, et lui seul.
        /// </summary>
        private void EnterNextRoom()
        {
            int next = _currentRoom + 1;

            // Une salle sans garde ne bloque personne : on la traverse. Le saut est résolu ici, de
            // sorte que l'annonce ne porte que le rang où l'équipe s'arrête vraiment — ceux qui la
            // reçoivent ouvrent alors tout ce qui précède, sans avoir à rejouer ce raisonnement.
            while (next < _rooms.Count && (_rooms[next] == null || _rooms[next].Piece == null))
            {
                _rooms[next]?.OpenDoor();
                next++;
            }

            EnterRoom(next);
            AnnounceRoom(next);

            if (next >= _rooms.Count)
            {
                ReportSuccess();
            }
        }

        /// <summary>
        /// Amène le niveau au rang donné : tout ce qui précède est ouvert, et la garde de ce rang
        /// se réveille. Écrite pour être rejouable depuis n'importe quel état, parce que c'est par
        /// elle que passe aussi bien celui qui décide que celui qui l'apprend — un rang reçu deux
        /// fois, ou reçu après un autre plus avancé, ne doit rien casser.
        /// </summary>
        private void EnterRoom(int index)
        {
            if (index < 0 || index <= _currentRoom)
            {
                return;
            }

            _currentRoom = index;

            for (int i = 0; i < index && i < _rooms.Count; i++)
            {
                _rooms[i]?.OpenDoor();
            }

            if (index < _rooms.Count)
            {
                _rooms[index]?.Awaken();
            }
        }

        /// <summary>
        /// Dit où en est l'équipe. Un rang égal au nombre de salles annonce qu'il n'en reste
        /// aucune : c'est ce qui fait tomber la dernière porte chez ceux qui n'ont rien décidé.
        /// </summary>
        private void AnnounceRoom(int index)
        {
            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)LevelStateAspect.SalleOuverte);
            writer.WriteByte((byte)Mathf.Clamp(index, 0, 255));
            NetMessageRelay.Announce(NetMessageKind.EtatNiveau, 0u, writer);
        }

        private void OnLevelStateReceived(NetMessage message)
        {
            // L'hôte reçoit ses propres annonces : il vient de les appliquer en les décidant, et
            // les rejouer ne ferait que réveiller deux fois la même garde.
            if (NetworkAuthority.IsHost)
            {
                return;
            }

            NetReader reader = message.OpenPayload();

            if ((LevelStateAspect)reader.ReadByte() != LevelStateAspect.SalleOuverte)
            {
                return;
            }

            int index = reader.ReadByte();

            if (!reader.IsIntact)
            {
                return;
            }

            _announcedRoom = index;
            EnterRoom(index);
        }

        /// <summary>
        /// Une salle est vide. La porte ouverte est la sienne et non celle de la salle courante :
        /// la salle sait ce qu'elle avait à retenir, y compris les doubles nés en cours de route.
        ///
        /// Réservée à l'hôte, et pas seulement par principe d'autorité : le recensement d'une salle
        /// est incomplet partout ailleurs. Les doubles naissent chez celui qui décide, et lui seul
        /// les inscrit ; un client verrait donc sa salle se vider à la mort de la garde d'origine,
        /// et sa porte s'ouvrirait sur trois pions encore debout.
        /// </summary>
        private void OnRoomCleared(ChessRoom room)
        {
            if (!IsRunning || !NetworkAuthority.IsHost)
            {
                return;
            }

            room.OpenDoor();
            EnterNextRoom();
        }
    }
}
