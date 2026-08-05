using UnityEngine;

namespace Donjon.Core.Levels
{
    /// <summary>
    /// Décrit un niveau jouable. Ajouter un niveau au jeu se fait en créant un asset de ce type
    /// et en le déclarant dans le <see cref="LevelCatalog"/>, sans toucher au code de la boucle.
    /// </summary>
    [CreateAssetMenu(fileName = "LevelDefinition", menuName = "Donjon/Level Definition")]
    public class LevelDefinition : ScriptableObject
    {
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;

        [Tooltip("Ce que le niveau demande, en une phrase.")]
        [SerializeField, TextArea] private string _description;
        [SerializeField] private Difficulty _difficulty;
        [SerializeField] private string _sceneName;

        /// <summary>Identifiant stable, indépendant du nom affiché et du nom de scène.</summary>
        public string Id => _id;

        public string DisplayName => _displayName;

        /// <summary>
        /// Ce que le niveau demande, en une phrase. Le tableau de quêtes n'annonçait qu'un nom et
        /// un gain : on choisissait un niveau sans savoir ce qu'on allait y faire, ce qui rendait
        /// le choix de l'arme impossible à préparer et la difficulté impossible à juger.
        /// </summary>
        public string Description => _description;

        public Difficulty Difficulty => _difficulty;

        /// <summary>Nom de la scène à charger, telle que déclarée dans les Build Settings.</summary>
        public string SceneName => _sceneName;

        /// <summary>
        /// Renseigne la définition par code. Utilisé par le générateur de montage et par les tests,
        /// car les champs sérialisés ne sont pas accessibles autrement hors de l'inspecteur.
        /// </summary>
        public void Configure(string id, string displayName, Difficulty difficulty, string sceneName, string description = "")
        {
            _id = id;
            _displayName = displayName;
            _difficulty = difficulty;
            _sceneName = sceneName;
            _description = description;
        }
    }
}
