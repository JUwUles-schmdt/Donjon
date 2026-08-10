using System.Collections.Generic;
using Donjon.Core.Net;
using Donjon.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Le gouvernail : s'en approcher et presser la touche d'interaction met le joueur à la barre,
    /// où ses touches de déplacement pilotent le navire au lieu de ses jambes.
    ///
    /// C'est la même action de déplacement que d'ordinaire, et non un jeu de touches à part : sur
    /// un clavier AZERTY elle tombe déjà sur Z, Q et D, l'Input System liant les touches par leur
    /// position physique. En inventer d'autres n'aurait fait qu'ajouter une chose à apprendre.
    ///
    /// C'est l'hôte qui décide qui tient la barre, et non chaque machine pour elle-même. Le poste
    /// est un objet du monde : deux joueurs ne peuvent pas le tenir chacun de leur côté. Les gestes
    /// du pilote — sa touche d'interaction, sa barre — arrivent chez l'hôte par le chemin ordinaire
    /// des intentions de jeu, celui-là même qui fait marcher les avatars.
    ///
    /// Sa décision, elle, repart par le canal. Elle ne se déduit de rien : les machines tierces
    /// voient bien un coéquipier planté devant le gouvernail, mais rien ne leur dirait qu'il le
    /// tient — ni qu'il faut lui retirer ses jambes le temps qu'il manœuvre.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ShipHelm : MonoBehaviour
    {
        /// <summary>
        /// Le numéro de ce poste dans l'annonce. Un navire n'en a que deux — la barre et le canon —
        /// et deux constantes se lisent mieux qu'une table de deux entrées ; l'autre est dans
        /// <see cref="ShipCannon"/>, et les deux ne se renumérotent pas plus qu'un aspect.
        /// </summary>
        public const byte StationNumber = 0;

        /// <summary>Aucun tenant. Aucun joueur ne porte un identifiant négatif.</summary>
        private const int NoPlayer = -1;

        [Header("Input Actions")]
        [SerializeField] private InputActionReference _interactAction;
        [SerializeField] private InputActionReference _moveAction;

        [Header("Bateau")]
        [SerializeField] private ShipController _ship;

        [Header("UI")]
        [SerializeField] private GameObject _promptUI;

        private readonly List<PlayerMovement> _inRange = new List<PlayerMovement>();

        /// <summary>La touche d'interaction de chacun au pas précédent, pour n'en lire que les appuis.</summary>
        private readonly Dictionary<PlayerMovement, bool> _wasHeld = new Dictionary<PlayerMovement, bool>();

        private PlayerMovement _pilot;
        private PlayerMovement _localInRange;

        /// <summary>
        /// Le tenant tel qu'annoncé, gardé même quand son avatar n'est pas encore identifiable ici.
        ///
        /// L'annonce peut arriver avant que le joueur qu'elle désigne ne soit entré dans le volume
        /// de ce poste sur cette machine : sa pose y arrive du réseau, avec le retard qui va avec.
        /// Retenue, elle est rejouée à son entrée, et le pilote finit par tenir la barre partout.
        /// </summary>
        private int _announcedPilot = NoPlayer;

        /// <summary>Le joueur actuellement à la barre, ou null si personne ne tient le gouvernail.</summary>
        public PlayerMovement Pilot => _pilot;

        private void OnEnable()
        {
            _interactAction?.action.Enable();
            _moveAction?.action.Enable();
            NetMessageRelay.Listen(NetMessageKind.EtatNiveau, OnLevelStateReceived);
        }

        private void OnDisable()
        {
            NetMessageRelay.Forget(NetMessageKind.EtatNiveau, OnLevelStateReceived);

            // La barre est lâchée avant tout le reste : un niveau qui se termine pendant qu'un
            // joueur tient le gouvernail le laisserait sinon paralysé dans le hub.
            ReleaseHelm();
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerMovement player = other.GetComponentInParent<PlayerMovement>();

            if (player == null)
            {
                return;
            }

            if (!_inRange.Contains(player))
            {
                _inRange.Add(player);
            }

            // Le tenant annoncé pendant qu'il n'était pas encore là prend enfin sa barre.
            if (_pilot == null && _announcedPilot != NoPlayer && player.NetworkPlayerId == _announcedPilot)
            {
                TakeHelm(player);
            }

            // L'invite ne s'affiche que pour celui qui est assis devant cet écran : les autres ont
            // la leur, sur leur machine.
            if (player.IsLocalPlayer)
            {
                _localInRange = player;
                ShowPrompt(_pilot == null);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerMovement player = other.GetComponentInParent<PlayerMovement>();

            if (player == null)
            {
                return;
            }

            _inRange.Remove(player);
            _wasHeld.Remove(player);

            // S'éloigner du gouvernail, c'est le lâcher : sans cela un joueur tombé à la mer
            // continuerait de piloter depuis l'eau. Constaté partout, mais annoncé par le seul qui
            // en décide — ailleurs, la libération reviendra par le canal.
            if (_pilot == player && _ship != null && _ship.HasAuthority)
            {
                ReleaseHelm();
                AnnounceStation();
            }

            if (player == _localInRange)
            {
                _localInRange = null;
                ShowPrompt(false);
            }
        }

        private void Update()
        {
            // Rien ne se décide là où le navire n'est qu'une copie : c'est chez l'hôte que le poste
            // change de main, et sa décision revient ensuite à tout le monde.
            if (_ship == null || !_ship.HasAuthority)
            {
                return;
            }

            ReleaseIfPilotIsGone();
            TakeOrRelease();

            if (_pilot == null)
            {
                return;
            }

            Vector2 input = _pilot.RawMoveIntent;

            // Hors ligne, aucune intention ne vient du réseau : c'est le clavier qui fait foi.
            if (input == Vector2.zero && _moveAction != null && _pilot.IsLocalPlayer)
            {
                input = _moveAction.action.ReadValue<Vector2>();
            }

            // Seule la poussée en avant est transmise : le navire n'a pas de marche arrière.
            _ship.SetHelmInput(Mathf.Max(0f, input.y), input.x);
        }

        /// <summary>
        /// Reprend la barre à qui ne peut plus la tenir : celui qui est tombé, et celui dont
        /// l'avatar a disparu de la partie. C'est ce qui fait qu'un poste ne reste jamais bloqué par
        /// une machine qui ne répond plus — chez l'hôte, l'avatar d'un joueur parti s'en va, et le
        /// gouvernail redevient libre sans que personne ait à le demander.
        /// </summary>
        private void ReleaseIfPilotIsGone()
        {
            if (_pilot == null)
            {
                return;
            }

            PlayerHealth health = _pilot.GetComponent<PlayerHealth>();

            if (_pilot.isActiveAndEnabled && (health == null || !health.IsDowned))
            {
                return;
            }

            _inRange.Remove(_pilot);
            ReleaseHelm();
            AnnounceStation();
        }

        /// <summary>
        /// Donne la barre à qui vient d'appuyer, ou la reprend à qui appuie de nouveau. L'appui est
        /// lu sur son changement et non sur son état : une touche tenue prendrait et lâcherait la
        /// barre à chaque image.
        /// </summary>
        private void TakeOrRelease()
        {
            for (int i = _inRange.Count - 1; i >= 0; i--)
            {
                PlayerMovement player = _inRange[i];

                if (player == null)
                {
                    _inRange.RemoveAt(i);
                    continue;
                }

                bool held = IsInteracting(player);
                _wasHeld.TryGetValue(player, out bool was);
                _wasHeld[player] = held;

                if (!held || was)
                {
                    continue;
                }

                if (_pilot == player)
                {
                    ReleaseHelm();
                    ShowPrompt(_localInRange != null);
                    AnnounceStation();
                    return;
                }

                if (_pilot == null)
                {
                    TakeHelm(player);
                    AnnounceStation();
                    return;
                }
            }
        }

        /// <summary>
        /// La touche d'interaction d'un joueur. En partie elle arrive avec ses intentions ; hors
        /// ligne, où rien ne les transporte, elle se lit sur le clavier de la machine.
        /// </summary>
        private bool IsInteracting(PlayerMovement player)
        {
            if (player.InteractHeld)
            {
                return true;
            }

            return player.IsLocalPlayer && _interactAction != null && _interactAction.action.IsPressed();
        }

        private void TakeHelm(PlayerMovement player)
        {
            _pilot = player;

            // Le verrou est posé sur toutes les machines et pas seulement chez celle qui décide :
            // c'est lui qui empêche un pilote de sauter par-dessus le bastingage et de donner des
            // coups d'épée en manœuvrant, et sa propre machine doit le savoir aussi.
            _pilot.SetControlLocked(true);
            ShowPrompt(false);
        }

        private void ReleaseHelm()
        {
            if (_pilot != null)
            {
                _pilot.SetControlLocked(false);
                _pilot = null;
            }

            _ship?.ReleaseHelm();
        }

        /// <summary>
        /// Dit qui tient la barre, ou que plus personne ne la tient. Annoncée aux seuls changements
        /// de main : un poste se prend et se lâche quelques fois par traversée, et rien ne bouge
        /// entre les deux.
        /// </summary>
        private void AnnounceStation()
        {
            int pilot = _pilot == null ? NoPlayer : _pilot.NetworkPlayerId;
            _announcedPilot = pilot;

            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)LevelStateAspect.PosteTenu);
            writer.WriteByte(StationNumber);
            writer.WriteShort((short)Mathf.Clamp(pilot, short.MinValue, short.MaxValue));
            NetMessageRelay.Announce(NetMessageKind.EtatNiveau, 0u, writer);
        }

        private void OnLevelStateReceived(NetMessage message)
        {
            // L'hôte reçoit ses propres annonces : il vient de les appliquer en les décidant.
            if (NetworkAuthority.IsHost)
            {
                return;
            }

            NetReader reader = message.OpenPayload();

            if ((LevelStateAspect)reader.ReadByte() != LevelStateAspect.PosteTenu)
            {
                return;
            }

            byte station = reader.ReadByte();
            int pilot = reader.ReadShort();

            if (!reader.IsIntact || station != StationNumber)
            {
                return;
            }

            _announcedPilot = pilot;
            ApplyStation(pilot);
        }

        /// <summary>
        /// Applique la décision de l'hôte. Écrite pour être rejouable depuis n'importe quel état :
        /// un tenant reçu deux fois, ou reçu alors qu'un autre tenait, ne doit rien casser.
        /// </summary>
        private void ApplyStation(int pilot)
        {
            if (_pilot != null && _pilot.NetworkPlayerId != pilot)
            {
                ReleaseHelm();
            }

            if (pilot == NoPlayer)
            {
                ReleaseHelm();
                ShowPrompt(_localInRange != null);
                return;
            }

            if (_pilot != null)
            {
                return;
            }

            // Le tenant est cherché parmi ceux que ce volume connaît ; s'il n'y est pas encore, son
            // entrée s'en chargera — l'annonce est retenue pour cela.
            for (int i = 0; i < _inRange.Count; i++)
            {
                if (_inRange[i] != null && _inRange[i].NetworkPlayerId == pilot)
                {
                    TakeHelm(_inRange[i]);
                    return;
                }
            }
        }

        private void ShowPrompt(bool visible)
        {
            if (_promptUI != null)
            {
                _promptUI.SetActive(visible);
            }
        }
    }
}
