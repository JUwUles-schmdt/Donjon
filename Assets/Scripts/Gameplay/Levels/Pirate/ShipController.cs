using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Le bateau des joueurs : il avance, il tourne, il ne recule pas.
    ///
    /// L'absence de marche arrière n'est pas un oubli : un navire ne se manœuvre pas comme un
    /// personnage, et c'est ce qui oblige l'équipe à anticiper sa route plutôt qu'à corriger sa
    /// position au dernier moment.
    /// </summary>
    public class ShipController : MonoBehaviour
    {
        [Header("Allure")]
        [SerializeField] private float _maxSpeed = 14f;

        [Tooltip("Vitesse gagnée ou perdue par seconde : c'est l'inertie du navire.")]
        [SerializeField] private float _acceleration = 5f;

        [SerializeField] private float _turnDegreesPerSecond = 30f;

        private float _speed;
        private float _throttle;
        private float _steer;

        /// <summary>Le déplacement du bateau, dont le pont se sert pour emmener ses passagers.</summary>
        public Vector3 Velocity => transform.forward * _speed;

        public float SpeedRatio => _maxSpeed <= 0f ? 0f : _speed / _maxSpeed;

        /// <summary>
        /// Reçoit la barre : la poussée en avant, la roue à gauche ou à droite. Une poussée
        /// négative est ignorée plutôt que rabattue sur zéro — c'est la même chose pour le navire,
        /// mais cela dit dans le code qu'il n'y a pas de marche arrière, et non qu'on l'a bornée.
        /// </summary>
        public void SetHelmInput(float throttle, float steer)
        {
            _throttle = Mathf.Clamp01(throttle);
            _steer = Mathf.Clamp(steer, -1f, 1f);
        }

        /// <summary>Lâche la barre : le navire garde son cap et perd son erre.</summary>
        public void ReleaseHelm()
        {
            _throttle = 0f;
            _steer = 0f;
        }

        private void Update()
        {
            _speed = Mathf.MoveTowards(_speed, _maxSpeed * _throttle, _acceleration * Time.deltaTime);

            // La barre n'a de prise qu'en marche : un navire à l'arrêt qui pivoterait sur place
            // se piloterait comme un personnage, ce qu'il n'est pas.
            float turn = _steer * _turnDegreesPerSecond * SpeedRatio * Time.deltaTime;
            transform.Rotate(0f, turn, 0f);

            transform.position += transform.forward * (_speed * Time.deltaTime);
        }
    }
}
