using System;
using Donjon.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.Gameplay.Levels.Vault
{
    /// <summary>
    /// Un coffre du dédale : on s'en approche, on l'ouvre, on prend ce qu'il y a.
    ///
    /// Ce qu'il contient est tiré à son ouverture et non au montage. Un dédale dont les coffres
    /// seraient garnis d'avance s'apprendrait par cœur : on saurait où aller chercher le soin, et
    /// le reste du plan ne servirait plus à rien. Tiré à l'ouverture, chaque coffre est un pari,
    /// et le détour qu'on fait pour l'atteindre en est un aussi.
    ///
    /// Il ne se referme jamais et ne se repartage pas : vidé, il disparaît de la salle. Ce qui a
    /// été pris est pris — c'est ce qui fait qu'explorer plus loin vaut mieux que revenir sur ses
    /// pas — et il ne disparaît que pour celui qui l'a ouvert, chacun faisant sa propre récolte.
    ///
    /// <b>Ce composant est délibérément à contre-courant de tout le reste du jeu en ligne, et il
    /// doit le rester.</b> Partout ailleurs, l'hôte décide seul et les autres machines suivent :
    /// c'est ce qui met deux joueurs dans le même monde. Ici, non — le tirage de la trouvaille est
    /// fait par la machine de celui qui ouvre, avec le hasard du moteur et non la suite de la
    /// partie, et l'ouverture ne s'annonce à personne. Deux coéquipiers qui passent par le même
    /// couloir y trouvent chacun leur coffre et ne se volent rien.
    ///
    /// C'est une <b>règle de jeu arrêtée par Jules le 2026-08-06</b>, et non un raccordement qu'on
    /// aurait oublié de faire. La raison est que le dédale se jouerait autrement à courir plus vite
    /// que les siens plutôt qu'à s'y orienter, et que le premier à s'égarer perdrait deux fois.
    /// Le tracé du dédale et l'emplacement des coffres, eux, sont bien communs : c'est <i>où</i>
    /// l'on cherche qui se partage, jamais <i>ce</i> qu'on y trouve. Rendre cette ouverture
    /// commune, par réflexe d'uniformité, casserait le niveau.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class Chest : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference _interactAction;

        [Header("Aspect")]
        [Tooltip("La caisse, qui s'efface une fois le coffre vidé.")]
        [SerializeField] private Renderer _lid;

        [Header("UI")]
        [SerializeField] private GameObject _promptUI;

        [Tooltip("Ce qui montre la trouvaille au-dessus du couvercle, à l'ouverture.")]
        [SerializeField] private UI.LootPopup _popup;

        [Tooltip("Les symboles des trouvailles, dans l'ordre de PowerUpKind.")]
        [SerializeField] private Sprite[] _lootIcons = new Sprite[6];

        private PlayerPowerUps _playerInRange;
        private bool _isOpened;

        /// <summary>Émis à l'ouverture, avec ce qui en est sorti.</summary>
        public event Action<Chest, PowerUpKind> Opened;

        public bool IsOpened => _isOpened;

        private void OnEnable()
        {
            if (_interactAction != null)
            {
                _interactAction.action.Enable();
                _interactAction.action.performed += OnInteractPerformed;
            }
        }

        private void OnDisable()
        {
            if (_interactAction != null)
            {
                _interactAction.action.performed -= OnInteractPerformed;
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            PlayerPowerUps player = other.GetComponentInParent<PlayerPowerUps>();

            // Seul l'avatar de cette machine ouvre les coffres qu'elle affiche. Sans ce garde, le
            // passage d'un coéquipier posait l'invite sur l'écran de tout le monde, et la touche
            // d'interaction — qui est locale — vidait un coffre au profit de celui qui passait.
            if (player == null || _isOpened || !IsLocal(player))
            {
                return;
            }

            _playerInRange = player;
            ShowPrompt(true);
        }

        /// <summary>
        /// Vrai pour l'avatar piloté sur cette machine. Un avatar sans déplacement n'est pas un
        /// avatar réseau — scène ouverte seule dans l'éditeur, test — et compte pour local.
        /// </summary>
        private static bool IsLocal(PlayerPowerUps player)
        {
            PlayerMovement movement = player.GetComponent<PlayerMovement>();
            return movement == null || movement.IsLocalPlayer;
        }

        private void OnTriggerExit(Collider other)
        {
            PlayerPowerUps player = other.GetComponentInParent<PlayerPowerUps>();

            if (player != null && player == _playerInRange)
            {
                _playerInRange = null;
                ShowPrompt(false);
            }
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            if (_isOpened || _playerInRange == null)
            {
                return;
            }

            _isOpened = true;
            ShowPrompt(false);

            // Le hasard du moteur, et non la suite de la partie : ce tirage n'a pas à être le même
            // chez les deux joueurs, et l'y faire puiser décalerait au contraire la suite commune
            // d'un coffre ouvert — un dédale où l'on ouvre le même nombre de coffres au même moment
            // n'existe pas. Voir l'exception écrite en tête de ce fichier.
            PowerUpKind found = (PowerUpKind)UnityEngine.Random.Range(0, Enum.GetValues(typeof(PowerUpKind)).Length);
            _playerInRange.Collect(found);
            ShowLoot(found);
            Consume();

            Opened?.Invoke(this, found);
        }

        /// <summary>
        /// Retire le coffre de la salle une fois vidé : la caisse disparaît et l'approche ne
        /// déclenche plus rien. Seul le panneau de la trouvaille reste, le temps de se lire.
        ///
        /// Il ne disparaît que pour celui qui l'a ouvert, et c'est la règle du dédale : chacun fait
        /// sa propre récolte, sur son propre écran. Deux coéquipiers qui passent par le même couloir
        /// y trouvent chacun leur coffre, et ne se volent rien — s'ils devaient se partager dix
        /// coffres, le dédale se jouerait à courir plus vite que les siens plutôt qu'à s'y orienter,
        /// et le premier à s'égarer perdrait deux fois.
        /// </summary>
        private void Consume()
        {
            if (_lid != null)
            {
                _lid.gameObject.SetActive(false);
            }

            // La zone d'approche s'éteint plutôt que l'objet entier : le panneau de la trouvaille
            // est un enfant de ce coffre, et l'éteindre l'emporterait avant qu'on ait pu le lire.
            Collider reach = GetComponent<Collider>();

            if (reach != null)
            {
                reach.enabled = false;
            }
        }

        /// <summary>
        /// Fait sortir la trouvaille du coffre : son symbole et son nom, au-dessus du couvercle.
        /// </summary>
        private void ShowLoot(PowerUpKind found)
        {
            if (_popup == null)
            {
                return;
            }

            int index = (int)found;
            Sprite icon = _lootIcons != null && index >= 0 && index < _lootIcons.Length ? _lootIcons[index] : null;

            _popup.Show(icon, PowerUpVisuals.ColorOf(found), PlayerPowerUps.NameOf(found));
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
