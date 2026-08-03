using System.Collections.Generic;
using UnityEngine;

namespace Donjon.Core.Economy
{
    /// <summary>
    /// Toutes les pistes d'amélioration du jeu : celle de l'armure et une par type d'arme.
    /// Le shop se construit à partir de cette liste, si bien qu'ajouter un type d'arme y ajoute
    /// sa ligne sans toucher à l'interface.
    /// </summary>
    [CreateAssetMenu(fileName = "UpgradeCatalog", menuName = "Donjon/Upgrade Catalog")]
    public class UpgradeCatalog : ScriptableObject
    {
        [SerializeField] private List<UpgradeTrack> _tracks = new List<UpgradeTrack>();

        public IReadOnlyList<UpgradeTrack> Tracks => _tracks;

        /// <summary>
        /// Rend la piste de la clé demandée. Une clé absente rend false : c'est le cas d'une
        /// sauvegarde qui porte une piste retirée depuis, et il ne doit pas faire tomber le jeu.
        /// </summary>
        public bool TryGetTrack(UpgradeKey key, out UpgradeTrack track)
        {
            foreach (UpgradeTrack candidate in _tracks)
            {
                if (candidate != null && candidate.Key == key)
                {
                    track = candidate;
                    return true;
                }
            }

            track = null;
            return false;
        }

        /// <summary>
        /// Vérifie que chaque piste est bien formée et qu'aucune clé n'est déclarée deux fois.
        /// Rend la liste complète des défauts plutôt que le premier, pour corriger l'asset en une passe.
        /// </summary>
        public IReadOnlyList<string> Validate()
        {
            List<string> errors = new List<string>();
            HashSet<string> seenKeys = new HashSet<string>();

            foreach (UpgradeTrack track in _tracks)
            {
                if (track == null)
                {
                    errors.Add("Le catalogue contient une piste non renseignée.");
                    continue;
                }

                if (!seenKeys.Add(track.Key.Id))
                {
                    errors.Add($"La piste {track.Key} est déclarée plus d'une fois.");
                }

                if (!track.TryValidate(out string error))
                {
                    errors.Add(error);
                }
            }

            return errors;
        }

        /// <summary>
        /// Renseigne le catalogue par code. Utilisé par le générateur de montage et par les tests.
        /// </summary>
        public void Configure(IEnumerable<UpgradeTrack> tracks)
        {
            _tracks = new List<UpgradeTrack>(tracks);
        }
    }
}
