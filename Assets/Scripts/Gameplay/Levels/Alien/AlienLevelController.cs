using Donjon.Core.Flow;
using Donjon.Core.Levels;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Alien
{
    /// <summary>
    /// Niveau du pool difficile : abattre un alien qui s'adapte aux dégâts qu'il subit.
    /// Il prouve qu'un niveau peut porter son propre état évolutif sans que la boucle le sache.
    /// L'échec par équipe entièrement à terre vient du contrat commun, pas d'ici.
    /// </summary>
    public class AlienLevelController : LevelController
    {
        [SerializeField] private AdaptiveAlien _alien;

        protected override void OnLevelStarted()
        {
            if (_alien == null)
            {
                Debug.LogWarning($"{nameof(AlienLevelController)} : aucun alien assigné.");
                ReportFailure();
                return;
            }

            _alien.Defeated += OnAlienDefeated;
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            if (_alien != null)
            {
                _alien.Defeated -= OnAlienDefeated;
            }
        }

        private void OnAlienDefeated(AdaptiveAlien alien)
        {
            ReportSuccess();
        }
    }
}
