using System.Collections.Generic;
using UnityEngine;

namespace Donjon.Core.Audio
{
    /// <summary>
    /// Le pont entre le jeu et des sons venus d'ailleurs — le même contrat que
    /// <see cref="Donjon.Core.Art.ArtCatalog"/>, parce que le montage sait déjà le tenir.
    ///
    /// Un clip posé à la main sur un rôle est une liaison que rien ne sait refaire : c'est donc
    /// <b>le seul asset audio que le montage renseigne sans jamais l'écraser</b>. Il ajoute les
    /// rôles qu'il connaît, retire ceux qui n'existent plus et ne portent rien, et laisse tout le
    /// reste. Un rôle sans clip n'est pas une erreur : c'est l'état de départ de tout le catalogue,
    /// et il doit rester silencieux — jamais journalisé, jamais signalé comme un défaut.
    /// </summary>
    [CreateAssetMenu(fileName = "SoundCatalog", menuName = "Donjon/Sound Catalog")]
    public class SoundCatalog : ScriptableObject
    {
        [Tooltip("Un rôle par ligne. Les lignes sont tenues par le montage ; les clips sont à toi.")]
        [SerializeField] private List<SoundEntry> _entries = new List<SoundEntry>();

        public IReadOnlyList<SoundEntry> Entries => _entries;

        /// <summary>
        /// L'entrée d'un rôle, si le catalogue en porte une. Rend vrai même sans clip : c'est à
        /// l'appelant de constater qu'il n'y a rien à jouer.
        /// </summary>
        public bool TryGet(string role, out SoundEntry entry)
        {
            entry = null;

            if (string.IsNullOrEmpty(role))
            {
                return false;
            }

            foreach (SoundEntry candidate in _entries)
            {
                if (candidate != null && candidate.Role == role)
                {
                    entry = candidate;
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Refait la liste des rôles sans toucher aux clips déjà posés.
        ///
        /// Trois sorts possibles pour une ligne : un rôle connu la garde telle quelle ; un rôle
        /// nouveau en gagne une, vide, avec la famille par défaut de <see cref="SoundRoles"/> ; un
        /// rôle disparu perd la sienne — sauf s'il porte des clips, auquel cas il est conservé et
        /// signalé comme orphelin plutôt que perdu en silence.
        /// </summary>
        public IReadOnlyList<string> Refresh(IEnumerable<string> roles)
        {
            List<SoundEntry> refreshed = new List<SoundEntry>();
            List<string> orphans = new List<string>();
            HashSet<string> wanted = new HashSet<string>();

            foreach (string role in roles)
            {
                if (string.IsNullOrEmpty(role) || !wanted.Add(role))
                {
                    continue;
                }

                SoundEntry entry = new SoundEntry(role, SoundRoles.DefaultFamily(role));

                if (TryGet(role, out SoundEntry existing))
                {
                    entry.Adopt(existing);
                }

                refreshed.Add(entry);
            }

            foreach (SoundEntry entry in _entries)
            {
                if (entry == null || wanted.Contains(entry.Role))
                {
                    continue;
                }

                if (!entry.IsSilent)
                {
                    refreshed.Add(entry);
                    orphans.Add(entry.Role);
                }
            }

            _entries = refreshed;
            return orphans;
        }

        /// <summary>Renseigne le catalogue par code. Utilisé par les tests.</summary>
        public void Configure(IEnumerable<SoundEntry> entries)
        {
            _entries = new List<SoundEntry>(entries);
        }

        /// <summary>
        /// Vérifie que le catalogue est lisible : un rôle par ligne, jamais deux fois le même,
        /// jamais vide. Rend la liste complète des défauts plutôt que le premier.
        /// </summary>
        public IReadOnlyList<string> Validate()
        {
            List<string> errors = new List<string>();
            HashSet<string> seen = new HashSet<string>();

            foreach (SoundEntry entry in _entries)
            {
                if (entry == null)
                {
                    errors.Add("Le catalogue de sons contient une ligne non renseignée.");
                    continue;
                }

                if (string.IsNullOrEmpty(entry.Role))
                {
                    errors.Add("Une ligne du catalogue de sons n'a pas de rôle.");
                    continue;
                }

                if (!seen.Add(entry.Role))
                {
                    errors.Add($"Le rôle {entry.Role} est déclaré plus d'une fois dans le catalogue de sons.");
                }
            }

            return errors;
        }
    }
}
