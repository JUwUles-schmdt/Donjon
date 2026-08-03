using System;
using UnityEngine.SceneManagement;

namespace Donjon.Core.Flow
{
    /// <summary>
    /// Le chargement de scène réel, adossé au gestionnaire de scènes d'Unity.
    /// Toute scène chargée ici doit être déclarée dans les Build Settings.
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

            SceneManager.LoadScene(sceneName);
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
