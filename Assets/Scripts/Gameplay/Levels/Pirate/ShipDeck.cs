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

        /// <summary>Le volume du pont, relu à l'éveil : c'est lui qui dit qui se tient à bord.</summary>
        private BoxCollider _volume;

        private void Awake()
        {
            _volume = GetComponent<BoxCollider>();

            if (_volume == null)
            {
                Debug.LogWarning($"{nameof(ShipDeck)} : aucun volume de pont, personne ne sera emmené.", this);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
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

            CarryPlayers(velocity);
        }

        /// <summary>
        /// Emmène les joueurs qui se tiennent sur le pont, en constatant leur présence à la
        /// géométrie plutôt qu'aux volumes de déclenchement.
        ///
        /// Le volume marchait en solo et pas en partie, et la raison tient à ce qu'un avatar y
        /// devient : hors ligne il est un corps que la physique pousse, en partie il est cinématique
        /// et sa position est écrite à la main, au pas de simulation, par la machine qui le simule.
        /// Une position écrite ne franchit pas un volume, elle y est déjà — et les entrées et
        /// sorties dont ce pont tenait sa liste n'arrivaient plus. Le navire filait donc sous des
        /// joueurs qu'il n'emmenait pas, jusqu'à les laisser derrière lui, c'est-à-dire à la mer.
        ///
        /// Constaté à chaque image et pour tout le monde : c'est une lecture, pas une décision, et
        /// elle donne la même réponse partout. L'élan, lui, n'est appliqué que là où l'avatar est
        /// simulé — <c>PlayerMovement</c> s'en charge, et rien ne change de ce côté.
        /// </summary>
        private void CarryPlayers(Vector3 velocity)
        {
            _aboard.Clear();

            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player == null)
                {
                    continue;
                }

                PlayerMovement movement = player.GetComponent<PlayerMovement>();

                if (movement == null)
                {
                    continue;
                }

                if (StandsOnDeck(movement.transform.position))
                {
                    _aboard.Add(movement);
                    movement.SetPlatformVelocity(velocity);
                    continue;
                }

                // Le pont lâché, l'élan reste : sauter fait sortir du volume, et un joueur qui
                // perdrait là la vitesse du navire retomberait derrière lui.
                movement.ReleasePlatform();
            }
        }

        /// <summary>
        /// Vrai quand ce point se trouve dans le volume du pont. Le rabattement se fait dans le
        /// repère du navire, si bien qu'un bateau qui vire emporte son volume avec lui — ce qu'une
        /// boîte alignée sur le monde ne saurait pas faire.
        /// </summary>
        private bool StandsOnDeck(Vector3 position)
        {
            if (_volume == null)
            {
                return false;
            }

            Vector3 local = transform.InverseTransformPoint(position) - _volume.center;
            Vector3 half = _volume.size * 0.5f;

            return Mathf.Abs(local.x) <= half.x
                   && Mathf.Abs(local.y) <= half.y
                   && Mathf.Abs(local.z) <= half.z;
        }
    }
}
