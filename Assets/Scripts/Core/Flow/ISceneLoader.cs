using System;

namespace Donjon.Core.Flow
{
    /// <summary>
    /// Le chargement de scène, derrière une abstraction. C'est ce qui permet de jouer la boucle
    /// complète en test sans qu'aucune scène existe, et donc de vérifier le versement des
    /// récompenses et l'autorité de l'hôte sans ouvrir l'éditeur.
    /// </summary>
    public interface ISceneLoader
    {
        /// <summary>Nom de la scène actuellement chargée par ce chargeur.</summary>
        string CurrentSceneName { get; }

        void LoadScene(string sceneName);

        /// <summary>Émis quand une scène a fini de charger, avec son nom.</summary>
        event Action<string> SceneLoaded;
    }
}
