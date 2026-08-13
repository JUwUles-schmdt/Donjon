using System.Collections.Generic;
using UnityEngine;

namespace Donjon.Core.Art
{
    /// <summary>
    /// Le pont entre le jeu et des modèles venus d'ailleurs.
    ///
    /// Tout ce qui se voit est bâti en primitives par les fabriques, et c'est ce qui rend le montage
    /// reproductible : une scène se refait d'un coup de menu. Un modèle importé, lui, ne se refait
    /// pas — il est sur le disque, il a un GUID, et une liaison faite à la main dessus est
    /// exactement ce que le dépôt interdit de perdre. D'où ce catalogue : <b>le seul asset que les
    /// fabriques renseignent sans jamais l'écraser</b>. Elles y ajoutent les rôles qu'elles
    /// connaissent, retirent ceux qui n'existent plus et ne portent rien, et laissent tout le reste.
    ///
    /// Ce qu'un modèle remplace est <b>la forme, jamais le corps</b> : la primitive garde sa taille,
    /// son collisionneur et ses composants, et perd seulement son apparence. C'est ce qui permet
    /// d'habiller un rat sans rejouer l'équilibrage de la cave, et de retirer le modèle sans que
    /// rien ne casse.
    /// </summary>
    [CreateAssetMenu(fileName = "ArtCatalog", menuName = "Donjon/Art Catalog")]
    public class ArtCatalog : ScriptableObject
    {
        [Tooltip("Un rôle par ligne. Les lignes sont tenues par le montage ; les modèles sont à toi.")]
        [SerializeField] private List<ArtEntry> _entries = new List<ArtEntry>();

        public IReadOnlyList<ArtEntry> Entries => _entries;

        /// <summary>
        /// L'entrée d'un rôle, si le catalogue en porte une. Une entrée sans modèle rend vrai tout
        /// de même : c'est à l'appelant de constater qu'il n'y a rien à poser, parce qu'une entrée
        /// vide peut tout de même porter des corrections déjà réglées.
        /// </summary>
        public bool TryGet(string role, out ArtEntry entry)
        {
            entry = null;

            if (string.IsNullOrEmpty(role))
            {
                return false;
            }

            foreach (ArtEntry candidate in _entries)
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
        /// Refait la liste des rôles sans toucher aux modèles déjà posés.
        ///
        /// Trois sorts possibles pour une ligne : un rôle connu du montage la garde telle quelle ;
        /// un rôle nouveau en gagne une, éteinte ; un rôle disparu perd la sienne — mais seulement
        /// si elle ne porte rien. Une ligne orpheline qui porte un modèle ou un réglage est
        /// conservée et signalée : mieux vaut une ligne inutile qu'une liaison perdue.
        /// </summary>
        public IReadOnlyList<string> Refresh(IEnumerable<string> roles)
        {
            List<ArtEntry> refreshed = new List<ArtEntry>();
            List<string> orphans = new List<string>();
            HashSet<string> wanted = new HashSet<string>();

            foreach (string role in roles)
            {
                if (string.IsNullOrEmpty(role) || !wanted.Add(role))
                {
                    continue;
                }

                ArtEntry entry = new ArtEntry(role);

                if (TryGet(role, out ArtEntry existing))
                {
                    entry.Adopt(existing);
                }

                refreshed.Add(entry);
            }

            foreach (ArtEntry entry in _entries)
            {
                if (entry == null || wanted.Contains(entry.Role))
                {
                    continue;
                }

                if (entry.IsConfigured)
                {
                    refreshed.Add(entry);
                    orphans.Add(entry.Role);
                }
            }

            _entries = refreshed;
            return orphans;
        }

        /// <summary>Renseigne le catalogue par code. Utilisé par les tests.</summary>
        public void Configure(IEnumerable<ArtEntry> entries)
        {
            _entries = new List<ArtEntry>(entries);
        }

        /// <summary>
        /// Vérifie que le catalogue est lisible : un rôle par ligne, jamais deux fois le même,
        /// jamais vide. Rend la liste complète des défauts plutôt que le premier.
        /// </summary>
        public IReadOnlyList<string> Validate()
        {
            List<string> errors = new List<string>();
            HashSet<string> seen = new HashSet<string>();

            foreach (ArtEntry entry in _entries)
            {
                if (entry == null)
                {
                    errors.Add("Le catalogue d'art contient une ligne non renseignée.");
                    continue;
                }

                if (string.IsNullOrEmpty(entry.Role))
                {
                    errors.Add("Une ligne du catalogue d'art n'a pas de rôle.");
                    continue;
                }

                if (!seen.Add(entry.Role))
                {
                    errors.Add($"Le rôle {entry.Role} est déclaré plus d'une fois dans le catalogue d'art.");
                }
            }

            return errors;
        }
    }
}
