using Donjon.Core.Session;
using TMPro;
using UnityEngine;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// Le pseudo qui flotte au-dessus d'un avatar.
    ///
    /// Il ne s'affiche que sur les autres. Le sien serait accroché juste au-dessus de sa propre
    /// caméra, où il ne se verrait pas — et où il ne servirait à rien : on sait qui l'on est.
    /// Ce que l'étiquette apporte, c'est de savoir lequel des trois autres capsules jaunes est en
    /// train de se faire encercler à l'autre bout de la salle.
    ///
    /// Elle se tourne vers la caméra à chaque image plutôt que de rester face à une direction : un
    /// texte vu de profil ne se lit pas, et vu de dos il se lit à l'envers.
    /// </summary>
    public class PlayerNameplate : MonoBehaviour
    {
        [SerializeField] private TMP_Text _label;

        [Tooltip("Ce qui est masqué sur son propre avatar. À défaut, l'objet portant ce composant.")]
        [SerializeField] private GameObject _visuals;

        private PlayerMovement _movement;

        private void Awake()
        {
            _movement = GetComponentInParent<PlayerMovement>();
        }

        private void LateUpdate()
        {
            // En fin d'image et non en Update : la caméra bouge avec le joueur, et s'orienter avant
            // elle laisserait l'étiquette en retard d'une image, ce qui se voit comme un tremblement.
            GameObject target = _visuals != null ? _visuals : gameObject;
            bool visible = _movement != null && !_movement.IsLocalPlayer;

            if (target.activeSelf != visible)
            {
                target.SetActive(visible);
            }

            if (!visible)
            {
                return;
            }

            if (_label != null)
            {
                SessionPlayer player = _movement.SessionPlayer;
                _label.text = player == null ? string.Empty : player.DisplayName;
            }

            Camera camera = Camera.main;

            if (camera != null)
            {
                transform.rotation = camera.transform.rotation;
            }
        }
    }
}
