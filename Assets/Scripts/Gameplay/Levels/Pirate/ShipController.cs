using Fusion;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Le bateau des joueurs : il avance, il tourne, il ne recule pas.
    ///
    /// L'absence de marche arrière n'est pas un oubli : un navire ne se manœuvre pas comme un
    /// personnage, et c'est ce qui oblige l'équipe à anticiper sa route plutôt qu'à corriger sa
    /// position au dernier moment.
    ///
    /// En partie, il n'avance que chez l'hôte, et sa position voyage par le NetworkTransform. C'est
    /// un objet du monde, pas un avatar : il ne pouvait pas rester simulé chacun dans son coin. Le
    /// pilote était le seul à le voir bouger, ses coéquipiers restaient sur une mer immobile et
    /// tombaient à l'eau à la première manœuvre, le pont qui les portait n'étant pas au même endroit
    /// chez eux.
    ///
    /// Il n'a pour cela ni état répliqué ni message à lui : ce qu'il lui faut du pilote — sa barre —
    /// arrive déjà chez l'hôte par le chemin ordinaire des intentions de jeu, et c'est le gouvernail
    /// qui le lui donne. Voir <see cref="ShipHelm"/>.
    /// </summary>
    public class ShipController : MonoBehaviour
    {
        [Header("Allure")]
        [SerializeField] private float _maxSpeed = 14f;

        [Tooltip("Vitesse gagnée ou perdue par seconde : c'est l'inertie du navire.")]
        [SerializeField] private float _acceleration = 5f;

        [SerializeField] private float _turnDegreesPerSecond = 30f;

        private NetworkObject _networkObject;
        private float _speed;
        private float _throttle;
        private float _steer;
        private bool _isBoarded;

        /// <summary>Le déplacement du bateau, dont le pont se sert pour emmener ses passagers.</summary>
        public Vector3 Velocity => transform.forward * _speed;

        public float SpeedRatio => _maxSpeed <= 0f ? 0f : _speed / _maxSpeed;

        /// <summary>Vrai tant qu'un assaillant se tient sur le pont.</summary>
        public bool IsBoarded => _isBoarded;

        /// <summary>
        /// Vrai là où ce navire doit être simulé : hors ligne partout, en partie chez l'hôte seul.
        /// Ailleurs, sa position arrive toute faite et rien ne doit la contredire.
        /// </summary>
        public bool HasAuthority
        {
            get
            {
                if (_networkObject == null || !_networkObject.IsValid)
                {
                    return true;
                }

                return _networkObject.HasStateAuthority;
            }
        }

        /// <summary>
        /// Reçoit la barre : la poussée en avant, la roue à gauche ou à droite. Une poussée
        /// négative est ignorée plutôt que rabattue sur zéro — c'est la même chose pour le navire,
        /// mais cela dit dans le code qu'il n'y a pas de marche arrière, et non qu'on l'a bornée.
        ///
        /// Sans effet là où le navire n'est qu'une copie : les contrôleurs de niveau tournent sur
        /// toutes les machines, et celui du convoi pousse sa charrette à chaque image.
        /// </summary>
        public void SetHelmInput(float throttle, float steer)
        {
            if (!HasAuthority)
            {
                return;
            }

            _throttle = Mathf.Clamp01(throttle);
            _steer = Mathf.Clamp(steer, -1f, 1f);
        }

        /// <summary>Lâche la barre : le navire garde son cap et perd son erre.</summary>
        public void ReleaseHelm()
        {
            SetHelmInput(0f, 0f);
        }

        /// <summary>
        /// Annonce qu'un assaillant a pris pied à bord, ou que le dernier est tombé.
        ///
        /// Un navire abordé n'avance plus. Sans cela, l'équipe n'avait aucune raison de se battre :
        /// la barre tenue, la route défilait, et les pirates montés à bord n'étaient qu'un décor
        /// qu'on pouvait ignorer jusqu'à l'arrivée. Repousser l'abordage devient la condition pour
        /// repartir, et non une corvée qu'on choisit de faire ou pas.
        /// </summary>
        public void SetBoarded(bool boarded)
        {
            if (!HasAuthority)
            {
                return;
            }

            _isBoarded = boarded;
        }

        private void Awake()
        {
            _networkObject = GetComponent<NetworkObject>();
        }

        private void Update()
        {
            if (!HasAuthority)
            {
                return;
            }

            // Abordé, il perd son erre comme si la barre était lâchée : l'inertie reste, ce qui
            // laisse au navire le temps de s'immobiliser plutôt que de se planter dans l'eau.
            float wanted = _isBoarded ? 0f : _maxSpeed * _throttle;
            _speed = Mathf.MoveTowards(_speed, wanted, _acceleration * Time.deltaTime);

            // La barre n'a de prise qu'en marche : un navire à l'arrêt qui pivoterait sur place
            // se piloterait comme un personnage, ce qu'il n'est pas.
            float turn = _steer * _turnDegreesPerSecond * SpeedRatio * Time.deltaTime;
            transform.Rotate(0f, turn, 0f);

            transform.position += transform.forward * (_speed * Time.deltaTime);
        }
    }
}
