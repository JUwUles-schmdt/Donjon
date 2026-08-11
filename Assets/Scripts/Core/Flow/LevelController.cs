using System;
using Donjon.Core.Levels;
using Donjon.Core.Net;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Core.Flow
{
    /// <summary>
    /// Le contrat commun à tout niveau, quel qu'en soit le thème. Un niveau reçoit son démarrage
    /// et signale son issue, une seule fois. Il ne connaît ni l'argent, ni le barème, ni le hub :
    /// c'est ce qui permet d'en ajouter un sans toucher à une seule règle de la boucle.
    /// </summary>
    public abstract class LevelController : MonoBehaviour
    {
        private bool _isFinished;
        private bool _isRunning;

        /// <summary>Émis à l'issue du niveau, exactement une fois.</summary>
        public event Action<LevelController, LevelOutcome> Finished;

        public LevelDefinition Definition { get; private set; }

        public bool IsRunning => _isRunning;

        public bool IsFinished => _isFinished;

        protected virtual void OnEnable()
        {
            // Tout niveau échoue quand l'équipe entière est à terre : le brancher ici évite que
            // chacun des quatre thèmes ait à le recoder, et à l'oublier.
            PlayerHealth.AllPlayersDowned += OnAllPlayersDowned;
        }

        protected virtual void OnDisable()
        {
            PlayerHealth.AllPlayersDowned -= OnAllPlayersDowned;
        }

        protected virtual void Start()
        {
            // Le niveau se présente à la boucle dès que sa scène est prête : aucun des quatre
            // thèmes n'a donc à savoir comment il est démarré ni comment il rend la main.
            GameFlowController.Instance?.RegisterLevelController(this);
        }

        /// <summary>Démarre le niveau. Appelé par la boucle quand la scène est prête et l'équipe présente.</summary>
        public void BeginLevel(LevelDefinition definition)
        {
            if (_isRunning || _isFinished)
            {
                return;
            }

            Definition = definition;
            _isRunning = true;
            OnLevelStarted();
        }

        /// <summary>Ce que le niveau met en place à son démarrage : objectif, ennemis, minuteur.</summary>
        protected abstract void OnLevelStarted();

        /// <summary>Ce que le niveau démonte à son issue. Facultatif.</summary>
        protected virtual void OnLevelFinished(LevelOutcome outcome)
        {
        }

        protected void ReportSuccess() => Complete(LevelOutcome.Reussite);

        protected void ReportFailure() => Complete(LevelOutcome.Echec);

        private void Complete(LevelOutcome outcome)
        {
            // Un niveau qui signale deux fois son issue n'en déclenche qu'une : sans ce garde,
            // une double condition de fin verserait deux fois la récompense.
            if (_isFinished)
            {
                return;
            }

            _isFinished = true;
            _isRunning = false;
            OnLevelFinished(outcome);
            Finished?.Invoke(this, outcome);
        }

        private void OnAllPlayersDowned()
        {
            if (!_isRunning)
            {
                return;
            }

            // La mise à terre se décide encore chacun de son côté : chaque machine ne connaît que
            // les barres de vie qu'elle simule, et un client se croit donc seul en jeu dès que son
            // avatar tombe. Sans cette garde il conclurait à l'échec de toute l'équipe pendant que
            // l'hôte, lui, voit encore quelqu'un debout — deux parties qui finissent différemment.
            // C'est l'hôte qui prononce, et son issue redescend par le canal.
            if (!NetworkAuthority.IsHost)
            {
                return;
            }

            ReportFailure();
        }
    }
}
