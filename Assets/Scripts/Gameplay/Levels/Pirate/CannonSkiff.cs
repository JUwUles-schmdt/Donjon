using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// L'ennemi propre au niveau Pirate : une chaloupe qui canonne le bateau des joueurs à
    /// intervalle régulier tant qu'il est à portée.
    /// </summary>
    public class CannonSkiff : MonoBehaviour
    {
        [SerializeField] private PirateLevelController _level;
        [SerializeField] private Transform _target;

        [Header("Tir")]
        [SerializeField] private float _damagePerShot = 8f;
        [SerializeField] private float _secondsBetweenShots = 3f;
        [SerializeField] private float _range = 25f;

        private float _nextShotTime;

        private void Update()
        {
            if (_level == null || !_level.IsRunning || _target == null)
            {
                return;
            }

            if (Time.time < _nextShotTime)
            {
                return;
            }

            if (Vector3.Distance(transform.position, _target.position) > _range)
            {
                return;
            }

            _nextShotTime = Time.time + _secondsBetweenShots;
            _level.DamageHull(_damagePerShot);
        }
    }
}
