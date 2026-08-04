using Donjon.Core.Session;
using TMPro;
using UnityEngine;

namespace Donjon.UI
{
    /// <summary>
    /// Une ligne de l'écran de session : un joueur, et son statut d'hôte.
    ///
    /// Rien sur l'armement : l'arme se choisit à l'armurerie du hub, devant le râtelier, et
    /// l'annoncer ici avant même d'être entré ne renseignerait que sur un défaut. Aucune action
    /// non plus sur le joueur lui-même : on ne raye personne d'une liste, on quitte la partie ou
    /// on s'en fait exclure par sa propre déconnexion.
    /// </summary>
    public class SessionPlayerRow : MonoBehaviour
    {
        [SerializeField] private TMP_Text _nameLabel;

        private SessionPlayer _player;

        public SessionPlayer Player => _player;

        /// <summary>Affiche un joueur, ou masque la ligne quand il n'y en a pas.</summary>
        public void Bind(SessionPlayer player)
        {
            _player = player;
            gameObject.SetActive(player != null);

            if (player == null)
            {
                return;
            }

            if (_nameLabel != null)
            {
                _nameLabel.text = player.IsHost ? $"{player.DisplayName}  (hôte)" : player.DisplayName;
            }
        }
    }
}
