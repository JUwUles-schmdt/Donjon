using Donjon.Gameplay.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// L'ennemi propre au niveau Pirate : une chaloupe qui canonne le bateau des joueurs à
    /// intervalle régulier tant qu'il est à portée.
    ///
    /// Elle vise avant de tirer, et se tourne vers sa cible pendant qu'elle vise. C'est la seule
    /// chose qui rende son tir jouable : la coque encaisse pour toute l'équipe, et personne ne peut
    /// se garder de ce qu'il n'a pas vu venir. Voir une chaloupe pivoter au loin, c'est savoir qu'il
    /// reste une seconde pour mettre de la distance ou lui passer devant.
    /// </summary>
    public class CannonSkiff : MonoBehaviour
    {
        /// <summary>Ce que la chaloupe est en train de faire.</summary>
        public enum Action
        {
            Veille,
            Vise,
            Tir,
            Recharge
        }

        [SerializeField] private PirateLevelController _level;
        [SerializeField] private Transform _target;

        [Header("Tir")]
        [SerializeField] private float _damagePerShot = 8f;
        [SerializeField] private float _secondsBetweenShots = 3f;
        [SerializeField] private float _range = 25f;

        [Header("Visée")]
        [Tooltip("Temps passé à viser, canon tourné vers la cible, avant que le coup ne parte.")]
        [SerializeField] private float _aimSeconds = 0.8f;

        [Tooltip("Vitesse à laquelle la chaloupe se tourne vers sa cible pendant qu'elle vise.")]
        [SerializeField] private float _turnSpeed = 120f;

        /// <summary>Temps pendant lequel la chaloupe reste rouge après son tir, le temps qu'on le voie partir.</summary>
        private const float ShotSeconds = 0.25f;

        private EnemyTelegraph _telegraph;
        private Action _action = Action.Veille;
        private float _actionEndsAt;
        private float _nextShotTime;

        /// <summary>Ce que fait la chaloupe, dans le détail.</summary>
        public Action CurrentAction => _action;

        /// <summary>Ce qu'elle fait, dit dans les termes communs à tous les ennemis.</summary>
        public EnemyStance Stance
        {
            get
            {
                switch (_action)
                {
                    case Action.Vise:
                        return EnemyStance.Annonce;

                    case Action.Tir:
                        return EnemyStance.Coup;

                    case Action.Recharge:
                        return EnemyStance.Repos;

                    default:
                        return EnemyStance.Veille;
                }
            }
        }

        private void Awake()
        {
            _telegraph = GetComponent<EnemyTelegraph>();
        }

        private void Update()
        {
            if (_level == null || !_level.IsRunning || _target == null)
            {
                // Hors course, la chaloupe ne vise plus : garder son annonce affichée pendant que
                // rien ne se passe apprendrait à ne plus la croire.
                _action = Action.Veille;
                _telegraph?.SetStance(Stance);
                return;
            }

            switch (_action)
            {
                case Action.Veille:
                    Guetter();
                    break;

                case Action.Vise:
                    Viser();
                    break;

                case Action.Tir:
                    if (Time.time >= _actionEndsAt)
                    {
                        Begin(Action.Recharge, RechargeSeconds());
                    }

                    break;

                case Action.Recharge:
                    if (Time.time >= _actionEndsAt)
                    {
                        _action = Action.Veille;
                    }

                    break;
            }

            _telegraph?.SetStance(Stance);
        }

        /// <summary>Guette le bateau, et met en joue dès qu'il entre à portée.</summary>
        private void Guetter()
        {
            if (Time.time < _nextShotTime || !IsTargetInRange())
            {
                return;
            }

            Begin(Action.Vise, _aimSeconds);
        }

        /// <summary>
        /// Tourne vers sa cible le temps de la visée, puis tire. La portée est réévaluée au moment
        /// du coup : un bateau qui a pris le large pendant qu'on le visait ne doit rien encaisser,
        /// sans quoi accélérer ne servirait à rien.
        /// </summary>
        private void Viser()
        {
            Vector3 direction = _target.position - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.RotateTowards(
                    transform.rotation,
                    Quaternion.LookRotation(direction),
                    _turnSpeed * Time.deltaTime);
            }

            if (Time.time < _actionEndsAt)
            {
                return;
            }

            _nextShotTime = Time.time + _secondsBetweenShots;

            if (IsTargetInRange())
            {
                _level.DamageHull(_damagePerShot);
            }

            Begin(Action.Tir, ShotSeconds);
        }

        /// <summary>Ce qu'il reste à attendre avant le prochain tir, une fois le coup parti.</summary>
        private float RechargeSeconds()
        {
            return Mathf.Max(0f, _nextShotTime - Time.time);
        }

        private bool IsTargetInRange()
        {
            return Vector3.Distance(transform.position, _target.position) <= _range;
        }

        private void Begin(Action action, float duration)
        {
            _action = action;
            _actionEndsAt = Time.time + duration;
        }
    }
}
