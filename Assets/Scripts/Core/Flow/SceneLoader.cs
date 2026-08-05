using System;
using Donjon.Core.Net;
using Fusion;
using UnityEngine.SceneManagement;

namespace Donjon.Core.Flow
{
    /// <summary>
    /// Le chargement de scène réel, adossé au gestionnaire de scènes d'Unity — ou à celui du
    /// simulateur quand une partie est en cours.
    ///
    /// Hors ligne, une scène se charge chez soi et voilà. En partie, la charger chez soi seulement
    /// laisserait les autres sur l'écran précédent : c'est l'hôte qui emmène tout le monde, et son
    /// simulateur qui garantit que la scène est prête partout avant que quiconque n'y joue.
    ///
    /// Les deux chemins vivent dans la même classe et non dans deux implémentations : la boucle
    /// reçoit son chargeur une seule fois, au démarrage, bien avant qu'on sache si la partie sera
    /// en ligne. Lui en substituer un autre en cours de route demanderait de la reconfigurer.
    /// </summary>
    public class SceneLoader : ISceneLoader
    {
        private string _currentSceneName;

        public SceneLoader()
        {
            _currentSceneName = SceneManager.GetActiveScene().name;
            SceneManager.sceneLoaded += OnSceneLoaded;
        }

        public string CurrentSceneName => _currentSceneName;

        public event Action<string> SceneLoaded;

        public void LoadScene(string sceneName)
        {
            if (string.IsNullOrEmpty(sceneName))
            {
                return;
            }

            NetworkRunner runner = NetworkLauncher.Instance?.Runner;

            if (runner == null || !runner.IsRunning)
            {
                SceneManager.LoadScene(sceneName);
                return;
            }

            // En partie, seul l'hôte charge : un client qui chargerait de son côté se retrouverait
            // dans une copie parallèle du niveau, seul, pendant que les autres jouent le vrai.
            if (runner.IsServer)
            {
                runner.LoadScene(sceneName, new LoadSceneParameters(LoadSceneMode.Single), true);
            }
        }

        /// <summary>Détache l'abonnement au gestionnaire de scènes ; à appeler quand la boucle s'arrête.</summary>
        public void Dispose()
        {
            SceneManager.sceneLoaded -= OnSceneLoaded;
        }

        private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            _currentSceneName = scene.name;
            SceneLoaded?.Invoke(scene.name);
        }
    }
}
