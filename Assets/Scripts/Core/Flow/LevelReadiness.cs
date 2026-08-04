using System.Collections.Generic;

namespace Donjon.Core.Flow
{
    /// <summary>
    /// Qui a fini de charger le niveau, et qui se fait attendre.
    ///
    /// En C# pur, sans scène ni réseau : la règle « on ne commence pas sans tout le monde » se
    /// vérifie ainsi en test, là où elle est difficile à reproduire à la main — il faudrait deux
    /// machines et un chargement plus lent que l'autre.
    /// </summary>
    public class LevelReadiness
    {
        private readonly HashSet<string> _ready = new HashSet<string>();

        /// <summary>La scène dont on attend le chargement, vide tant qu'aucune n'est en attente.</summary>
        public string SceneName { get; private set; } = string.Empty;

        public bool IsWaiting { get; private set; }

        public int ReadyCount => _ready.Count;

        /// <summary>Ouvre l'attente sur une scène et oublie les annonces de la précédente.</summary>
        public void BeginWait(string sceneName)
        {
            SceneName = sceneName ?? string.Empty;
            IsWaiting = true;
            _ready.Clear();
        }

        /// <summary>
        /// Enregistre qu'un joueur est prêt. Rend faux quand il l'avait déjà annoncé : une
        /// annonce répétée ne doit pas faire croire l'équipe au complet.
        /// </summary>
        public bool Report(string playerId)
        {
            return !string.IsNullOrEmpty(playerId) && IsWaiting && _ready.Add(playerId);
        }

        /// <summary>
        /// Vrai quand tout le monde a répondu. Un effectif nul ou négatif vaut « personne à
        /// attendre » : une partie sans session connue ne doit pas rester bloquée à l'entrée.
        /// </summary>
        public bool IsEveryoneReady(int expectedCount)
        {
            return expectedCount <= 0 || _ready.Count >= expectedCount;
        }

        /// <summary>Referme l'attente, le niveau ayant démarré ou été abandonné.</summary>
        public void Clear()
        {
            IsWaiting = false;
            SceneName = string.Empty;
            _ready.Clear();
        }
    }
}
