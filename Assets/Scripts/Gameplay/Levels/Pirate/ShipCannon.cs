using System.Collections.Generic;
using Donjon.Core.Net;
using Donjon.Gameplay.Player;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Le canon de poupe : s'en approcher et presser la touche d'interaction met un joueur derrière
    /// la culasse, où son regard pointe la volée et où sa touche d'attaque tire.
    ///
    /// C'est la réponse de l'équipe aux chaloupes. Sans lui, tout ce qui vient de la mer était à
    /// subir : on tenait la barre, on encaissait les bordées, et la seule décision du niveau était
    /// la route. Le canon fait de l'équipage deux postes plutôt qu'un — qui pilote ne tire pas — et
    /// c'est ce partage qui rend la traversée jouable à plusieurs.
    ///
    /// La visée est celle du regard, et non une roue à tourner. Le joueur voit déjà où il regarde,
    /// et lui demander d'orienter une pièce d'artillerie à part reviendrait à lui faire viser deux
    /// fois la même chose.
    ///
    /// Le poste est attribué et le coup part chez l'hôte, comme la barre : servant et détente
    /// arrivent chez lui par les intentions du joueur, boulet compris. Ce que le regard a de plus
    /// que le cap — l'inclinaison — y arrive avec elles ; c'est ce qui permet de pointer une pièce
    /// vers un vaisseau fantôme depuis n'importe quelle machine. La volée, elle, se voit tourner
    /// partout : sa pose est répliquée comme celle du navire qui la porte.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ShipCannon : MonoBehaviour
    {
        /// <summary>Le numéro de ce poste dans l'annonce. Voir <see cref="ShipHelm.StationNumber"/>.</summary>
        public const byte StationNumber = 1;

        /// <summary>Aucun servant. Aucun joueur ne porte un identifiant négatif.</summary>
        private const int NoPlayer = -1;

        [Header("Input Actions")]
        [SerializeField] private InputActionReference _interactAction;
        [SerializeField] private InputActionReference _fireAction;

        [Header("Pièce")]
        [Tooltip("La volée, qui pivote vers là où vise le servant.")]
        [SerializeField] private Transform _barrel;

        [Tooltip("La bouche, d'où part le boulet. Devant la volée, jamais dedans.")]
        [SerializeField] private Transform _muzzle;

        [Tooltip("Le boulet, né de l'hôte. C'est un prefab du réseau, plus un modèle de scène.")]
        [SerializeField] private GameObject _ballTemplate;

        [Header("Bateau")]
        [Tooltip("Le navire qui porte la pièce : c'est lui qui dit où le poste est arbitré.")]
        [SerializeField] private ShipController _ship;

        [Header("Tir")]
        [SerializeField] private float _damage = 30f;
        [SerializeField] private float _secondsBetweenShots = 1.6f;

        [Header("UI")]
        [SerializeField] private GameObject _promptUI;

        private readonly List<PlayerMovement> _inRange = new List<PlayerMovement>();

        /// <summary>La touche d'interaction de chacun au pas précédent, pour n'en lire que les appuis.</summary>
        private readonly Dictionary<PlayerMovement, bool> _wasHeld = new Dictionary<PlayerMovement, bool>();

        private PlayerMovement _gunner;
        private PlayerMovement _localInRange;
        private PlayerWeapon _gunnerWeapon;
        private float _nextShotTime;

        /// <summary>La détente au pas précédent : un coup part à l'appui, pas tant qu'on la tient.</summary>
        private bool _wasFiring;

        /// <summary>Le servant tel qu'annoncé, retenu pour le cas d'une annonce trop rapide.</summary>
        private int _announcedGunner = NoPlayer;

        /// <summary>Vrai quand un joueur tient la pièce.</summary>
        public bool IsManned => _gunner != null;

        /// <summary>
        /// L'avancement du rechargement, de 0 au moment du coup à 1 quand la pièce est de nouveau
        /// prête. Même forme que la cadence d'une arme, pour qu'un affichage puisse s'y brancher.
        /// </summary>
        public float CooldownProgress
        {
            get
            {
                if (_secondsBetweenShots <= 0f)
                {
                    return 1f;
                }

                return Mathf.Clamp01(1f - (_nextShotTime - Time.time) / _secondsBetweenShots);
            }
        }

        /// <summary>Vrai là où le poste est arbitré : hors ligne partout, en partie chez l'hôte seul.</summary>
        private bool HasAuthority => _ship == null || _ship.HasAuthority;

        private void OnEnable()
        {
            _interactAction?.action.Enable();
            _fireAction?.action.Enable();
            NetMessageRelay.Listen(NetMessageKind.EtatNiveau, OnLevelStateReceived);
        }

        private void OnDisable()
        {
            NetMessageRelay.Forget(NetMessageKind.EtatNiveau, OnLevelStateReceived);

            // La pièce est lâchée avant tout le reste : un niveau qui se termine pendant qu'un
            // joueur sert le canon le laisserait sinon paralysé et désarmé dans le hub.
            Release();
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

            if (_gunner == null && _announcedGunner != NoPlayer && player.NetworkPlayerId == _announcedGunner)
            {
                Man(player);
            }

            if (player.IsLocalPlayer)
            {
                _localInRange = player;
                ShowPrompt(_gunner == null);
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

            // S'éloigner de la pièce, c'est la lâcher : sans cela, un joueur tombé à la mer
            // continuerait de canonner depuis l'eau.
            if (_gunner == player && HasAuthority)
            {
                Release();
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
            // La volée ne suit le regard que servie, et que là où l'on décide : lâchée, elle garde
            // son dernier pointage plutôt que de tourner toute seule au gré de qui passe devant.
            // Ailleurs, elle arrive tournée — sa pose voyage avec celle du navire.
            if (!HasAuthority)
            {
                return;
            }

            ReleaseIfGunnerIsGone();
            TakeOrRelease();

            if (_gunner == null)
            {
                _wasFiring = false;
                return;
            }

            if (_barrel != null)
            {
                _barrel.rotation = Quaternion.LookRotation(AimDirection());
            }

            bool firing = IsFiring(_gunner);
            bool started = firing && !_wasFiring;
            _wasFiring = firing;

            if (started)
            {
                Fire();
            }
        }

        /// <summary>
        /// Reprend la pièce à qui ne peut plus la servir : celui qui est tombé, et celui dont
        /// l'avatar a quitté la partie. Un poste qui resterait tenu par une machine muette
        /// interdirait à toute l'équipe de riposter jusqu'à la fin de la traversée.
        /// </summary>
        private void ReleaseIfGunnerIsGone()
        {
            if (_gunner == null)
            {
                return;
            }

            PlayerHealth health = _gunner.GetComponent<PlayerHealth>();

            if (_gunner.isActiveAndEnabled && (health == null || !health.IsDowned))
            {
                return;
            }

            _inRange.Remove(_gunner);
            Release();
            AnnounceStation();
        }

        /// <summary>
        /// Donne la pièce à qui vient d'appuyer, ou la reprend à qui appuie de nouveau. L'appui est
        /// lu sur son changement : une touche tenue prendrait et lâcherait le poste à chaque image.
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

                if (_gunner == player)
                {
                    Release();
                    ShowPrompt(_localInRange != null);
                    AnnounceStation();
                    return;
                }

                if (_gunner == null)
                {
                    Man(player);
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

        /// <summary>La détente, par le même chemin que la touche d'interaction.</summary>
        private bool IsFiring(PlayerMovement player)
        {
            if (player.AttackHeld)
            {
                return true;
            }

            return player.IsLocalPlayer && _fireAction != null && _fireAction.action.IsPressed();
        }

        /// <summary>
        /// Lâche le boulet. Il naît de l'hôte, hors de toute hiérarchie : rattaché au navire, il
        /// aurait hérité de son échelle et aurait voyagé avec sa coque au lieu de la quitter.
        /// </summary>
        private void Fire()
        {
            if (Time.time < _nextShotTime || _ballTemplate == null || _muzzle == null)
            {
                return;
            }

            _nextShotTime = Time.time + _secondsBetweenShots;

            GameObject ball = NetSpawner.Spawn(_ballTemplate, _muzzle.position, _muzzle.rotation);

            if (ball == null)
            {
                return;
            }

            ball.name = "CannonBall";

            // La coque qui porte la pièce est écartée du contact : le boulet part de son bordé.
            Transform hull = _ship != null ? _ship.transform : transform.root;
            ball.GetComponent<CannonBall>()?.Launch(AimDirection(), _gunner.gameObject, _damage, true, hull);
        }

        private void Man(PlayerMovement player)
        {
            _gunner = player;
            _gunner.SetControlLocked(true);

            // Son arme est bridée le temps du service, sur toutes les machines : c'est la même
            // touche qui tire, et sans cela chaque boulet s'accompagnerait d'un coup dans le vide.
            _gunnerWeapon = _gunner.GetComponent<PlayerWeapon>();
            _gunnerWeapon?.SetAttackLocked(true);

            ShowPrompt(false);
        }

        private void Release()
        {
            if (_gunner != null)
            {
                _gunner.SetControlLocked(false);
                _gunner = null;
            }

            _gunnerWeapon?.SetAttackLocked(false);
            _gunnerWeapon = null;
            _wasFiring = false;
        }

        /// <summary>
        /// Là où vise le servant : son regard, inclinaison comprise. Il arrive chez celui qui décide
        /// avec ses intentions, ce qui vaut pour un servant assis à l'autre bout du fil comme pour
        /// celui qui est devant cet écran.
        /// </summary>
        private Vector3 AimDirection()
        {
            if (_gunner != null)
            {
                return _gunner.LookDirection;
            }

            return _muzzle != null ? _muzzle.forward : transform.forward;
        }

        /// <summary>Dit qui sert la pièce, ou que plus personne ne la sert.</summary>
        private void AnnounceStation()
        {
            int gunner = _gunner == null ? NoPlayer : _gunner.NetworkPlayerId;
            _announcedGunner = gunner;

            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)LevelStateAspect.PosteTenu);
            writer.WriteByte(StationNumber);
            writer.WriteShort((short)Mathf.Clamp(gunner, short.MinValue, short.MaxValue));
            NetMessageRelay.Announce(NetMessageKind.EtatNiveau, 0u, writer);
        }

        private void OnLevelStateReceived(NetMessage message)
        {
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
            int gunner = reader.ReadShort();

            if (!reader.IsIntact || station != StationNumber)
            {
                return;
            }

            _announcedGunner = gunner;
            ApplyStation(gunner);
        }

        /// <summary>
        /// Applique la décision de l'hôte. Rejouable depuis n'importe quel état : un servant reçu
        /// deux fois, ou reçu alors qu'un autre servait, ne doit rien casser.
        /// </summary>
        private void ApplyStation(int gunner)
        {
            if (_gunner != null && _gunner.NetworkPlayerId != gunner)
            {
                Release();
            }

            if (gunner == NoPlayer)
            {
                Release();
                ShowPrompt(_localInRange != null);
                return;
            }

            if (_gunner != null)
            {
                return;
            }

            for (int i = 0; i < _inRange.Count; i++)
            {
                if (_inRange[i] != null && _inRange[i].NetworkPlayerId == gunner)
                {
                    Man(_inRange[i]);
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
