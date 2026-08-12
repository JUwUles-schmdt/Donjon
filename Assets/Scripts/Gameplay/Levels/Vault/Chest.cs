using System;
using Donjon.Core.Audio;
using Donjon.Gameplay.Audio;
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
    /// <b>Ouvrir et ramasser sont deux gestes.</b> Le premier appui lève le couvercle et montre ce
    /// qu'il y avait ; le second seulement le met dans la main. Un coffre qui donnait tout d'un coup
    /// ne laissait rien à décider : on courait dessus sans jamais regarder ce qui en sortait, et la
    /// trouvaille arrivait déjà acquise au moment où l'on apprenait ce que c'était. Séparés, les
    /// deux gestes rendent le contenu lisible avant d'être pris — et l'on peut laisser là ce dont on
    /// ne veut pas, ce qui n'a de sens que si l'on a eu le temps de le voir.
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

        [Header("Invites")]
        [Tooltip("Ce qui s'affiche une fois le couvercle levé, pour proposer de prendre.")]
        [SerializeField] private GameObject _takePromptUI;

        private PlayerPowerUps _playerInRange;
        private bool _isOpened;
        private bool _isTaken;

        /// <summary>Ce que ce coffre a montré et qui attend d'être pris.</summary>
        private PowerUpKind _contents;

        /// <summary>Émis quand la trouvaille est ramassée, avec ce qui a été pris.</summary>
        public event Action<Chest, PowerUpKind> Opened;

        /// <summary>Vrai dès que le couvercle est levé, que la trouvaille ait été prise ou non.</summary>
        public bool IsOpened => _isOpened;

        /// <summary>Vrai une fois la trouvaille dans la main de celui qui l'a ouverte.</summary>
        public bool IsTaken => _isTaken;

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
            if (player == null || _isTaken || !IsLocal(player))
            {
                return;
            }

            _playerInRange = player;

            // Un coffre ouvert dont on est reparti sans rien prendre reproposera sa trouvaille au
            // passage suivant : le laisser muet reviendrait à la perdre pour avoir hésité.
            ShowPrompt(!_isOpened);
            ShowTakePrompt(_isOpened);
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
                ShowTakePrompt(false);
            }
        }

        private void OnInteractPerformed(InputAction.CallbackContext context)
        {
            if (_isTaken || _playerInRange == null)
            {
                return;
            }

            if (_isOpened)
            {
                Prendre();
                return;
            }

            Ouvrir();
        }

        /// <summary>
        /// Lève le couvercle et montre ce qu'il y avait, sans rien donner encore.
        ///
        /// Le tirage a lieu ici et non au ramassage : ce qu'on montre doit être ce qu'on prend, et
        /// tirer une seconde fois au moment de tendre la main ferait du panneau un mensonge.
        /// </summary>
        private void Ouvrir()
        {
            _isOpened = true;
            SoundDirector.Instance?.Play(SoundRoles.CoffreOuvert, transform.position);

            // Le hasard du moteur, et non la suite de la partie : ce tirage n'a pas à être le même
            // chez les deux joueurs, et l'y faire puiser décalerait au contraire la suite commune
            // d'un coffre ouvert — un dédale où l'on ouvre le même nombre de coffres au même moment
            // n'existe pas. Voir l'exception écrite en tête de ce fichier.
            _contents = (PowerUpKind)UnityEngine.Random.Range(0, Enum.GetValues(typeof(PowerUpKind)).Length);

            ShowLoot(_contents);

            if (_lid != null)
            {
                _lid.gameObject.SetActive(false);
            }

            // L'invite change de texte : c'est elle qui apprend au joueur que le geste n'est pas
            // fini. Sans ce second panneau, un coffre ouvert dont on n'a rien reçu se lirait comme
            // un coffre vide, et personne n'appuierait une seconde fois.
            ShowPrompt(false);
            ShowTakePrompt(true);
        }

        /// <summary>
        /// Met la trouvaille dans la main, et vide le coffre pour de bon.
        ///
        /// C'est ici, et seulement ici, que le coffre compte comme fait : celui qui lève un couvercle
        /// et s'en va n'a rien pris, et la salle ne doit pas le tenir pour servi.
        /// </summary>
        private void Prendre()
        {
            _isTaken = true;
            ShowTakePrompt(false);

            _playerInRange.Collect(_contents);
            Consume();

            Opened?.Invoke(this, _contents);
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

        private void ShowTakePrompt(bool visible)
        {
            if (_takePromptUI != null)
            {
                _takePromptUI.SetActive(visible);
            }
        }
    }
}
