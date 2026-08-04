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
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ShipDeck : MonoBehaviour
    {
        [SerializeField] private ShipController _ship;

        private readonly List<PlayerMovement> _aboard = new List<PlayerMovement>();

        private void OnTriggerEnter(Collider other)
        {
            PlayerMovement player = other.GetComponentInParent<PlayerMovement>();

            if (player != null && !_aboard.Contains(player))
            {
                _aboard.Add(player);
            }
        }

        private void OnTriggerExit(Collider other)
        {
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
