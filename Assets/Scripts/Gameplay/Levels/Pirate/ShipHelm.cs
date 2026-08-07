using System.Collections.Generic;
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
    /// des intentions de jeu, celui-là même qui fait marcher les avatars, si bien que le navire n'a
    /// besoin d'aucun message à lui.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ShipHelm : MonoBehaviour
    {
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

        /// <summary>Le joueur actuellement à la barre, ou null si personne ne tient le gouvernail.</summary>
        public PlayerMovement Pilot => _pilot;

        private void OnEnable()
        {
            _interactAction?.action.Enable();
            _moveAction?.action.Enable();
        }

        private void OnDisable()
        {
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
            // continuerait de piloter depuis l'eau.
            if (_pilot == player)
            {
                ReleaseHelm();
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
            // change de main, et sa position revient ensuite à tout le monde.
            if (_ship == null || !_ship.HasAuthority)
            {
                return;
            }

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
                    return;
                }

                if (_pilot == null)
                {
                    TakeHelm(player);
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

        private void ShowPrompt(bool visible)
        {
            if (_promptUI != null)
            {
                _promptUI.SetActive(visible);
            }
        }
    }
}
