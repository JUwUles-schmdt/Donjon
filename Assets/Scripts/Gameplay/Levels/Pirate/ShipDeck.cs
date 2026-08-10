using System.Collections.Generic;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Le pont du bateau : il emmène avec lui ceux qui s'y tiennent.
    ///
    /// Les passagers ne sont pas rattachés au navire : leur déplacement s'ajoute au sien, sous
    /// forme de vitesse. Un joueur accroché au bateau serait déplacé par la hiérarchie pendant que
    /// sa propre physique le retient, et les deux se disputeraient sa position à chaque image.
    ///
    /// Le pont communique son élan sur toutes les machines, y compris là où la pose du navire
    /// arrive du réseau plutôt que d'une manœuvre : c'est le navire qui sait dire son allure dans
    /// les deux régimes, et le pont n'a pas à savoir dans lequel il se trouve. C'est ce qui rend le
    /// saut praticable à bord — sans cet élan, sauter du pont d'un navire lancé, c'est sauter à la
    /// mer.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ShipDeck : MonoBehaviour
    {
        [SerializeField] private ShipController _ship;

        private readonly List<PlayerMovement> _aboard = new List<PlayerMovement>();

        /// <summary>
        /// Les assaillants qui ont pris pied sur le pont. Le navire s'arrête tant qu'il en reste un,
        /// et c'est le pont qui le sait : c'est lui, et rien d'autre dans le niveau, qui distingue
        /// ce qui est monté à bord de ce qui flotte encore autour.
        /// </summary>
        private readonly List<PirateBoarder> _boarders = new List<PirateBoarder>();

        private void OnTriggerEnter(Collider other)
        {
            PlayerMovement player = other.GetComponentInParent<PlayerMovement>();

            if (player != null && !_aboard.Contains(player))
            {
                _aboard.Add(player);
            }

            PirateBoarder boarder = other.GetComponentInParent<PirateBoarder>();

            if (boarder != null && !_boarders.Contains(boarder))
            {
                _boarders.Add(boarder);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            PirateBoarder boarder = other.GetComponentInParent<PirateBoarder>();

            if (boarder != null)
            {
                _boarders.Remove(boarder);
            }

            PlayerMovement player = other.GetComponentInParent<PlayerMovement>();

            if (player == null)
            {
                return;
            }

            // Le pont est lâché, pas l'élan : sauter fait sortir du volume, et un joueur qui
            // perdrait là la vitesse du navire retomberait derrière lui, à la mer.
            player.ReleasePlatform();
            _aboard.Remove(player);
        }

        private void Update()
        {
            // Un assaillant abattu s'éteint sans quitter le volume : le compte se fait donc sur ce
            // qui est encore debout, faute de quoi le navire resterait à l'arrêt pour un mort.
            for (int i = _boarders.Count - 1; i >= 0; i--)
            {
                if (_boarders[i] == null || !_boarders[i].isActiveAndEnabled)
                {
                    _boarders.RemoveAt(i);
                }
            }

            // L'abordage se constate là où le navire est simulé : ailleurs, le pont ne voit que des
            // copies d'assaillants, et le compte n'y voudrait rien dire.
            if (_ship != null && _ship.HasAuthority)
            {
                _ship.SetBoarded(_boarders.Count > 0);
            }

            Vector3 velocity = _ship == null ? Vector3.zero : _ship.Velocity;

            // Parcouru à l'envers : un avatar détruit en cours de niveau se retire de la liste
            // sans décaler ceux qui restent à visiter.
            for (int i = _aboard.Count - 1; i >= 0; i--)
            {
                if (_aboard[i] == null)
                {
                    _aboard.RemoveAt(i);
                    continue;
                }

                _aboard[i].SetPlatformVelocity(velocity);
            }
        }
    }
}
