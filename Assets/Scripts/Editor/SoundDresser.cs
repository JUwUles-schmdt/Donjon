using System.Collections.Generic;
using Donjon.Core.Audio;
using UnityEditor;
using UnityEngine;

namespace Donjon.Editor
{
    /// <summary>
    /// Résout les clips d'un rôle sonore, catalogue d'abord, puis convention de nom — le pendant
    /// d'<see cref="ArtDresser"/> côté son.
    ///
    /// La différence avec le modèle tient à ce que le son n'a rien à poser dans une scène : il n'y a
    /// pas d'objet à habiller, seulement un <see cref="SoundCatalog"/> à nourrir. C'est donc
    /// <see cref="CatalogBuilder.BuildSoundCatalog"/> qui appelle cette classe, une fois par rôle
    /// resté silencieux, plutôt qu'un geste rejoué à chaque lecture comme <c>ArtDresser.Dress</c>.
    /// </summary>
    public static class SoundDresser
    {
        /// <summary>Où poser un fichier pour qu'il soit pris sans rien régler : un fichier par rôle.</summary>
        public const string ClipsFolder = "Assets/Audio/Sfx";

        /// <summary>
        /// Les extensions cherchées sous <see cref="ClipsFolder"/>, dans l'ordre. Quatre formats
        /// plutôt qu'un seul : les packs de sons CC0 et CC-BY ne sortent pas tous dans le même.
        /// </summary>
        private static readonly string[] s_extensions = { ".ogg", ".wav", ".mp3", ".aiff" };

        /// <summary>
        /// Les clips d'un rôle : ceux déjà posés dans le catalogue s'il y en a, sinon ceux trouvés
        /// par convention de nom. Jamais les deux mêlés — un rôle dont Jules a réglé les clips à la
        /// main ne doit rien devoir à un fichier qui traînerait par ailleurs sous le même nom.
        /// </summary>
        public static IReadOnlyList<AudioClip> ResolveClips(SoundCatalog catalog, string role)
        {
            if (catalog != null && catalog.TryGet(role, out SoundEntry entry) && !entry.IsSilent)
            {
                return entry.Clips;
            }

            return FindByConvention(role);
        }

        /// <summary>
        /// Cherche <c>Assets/Audio/Sfx/&lt;Rôle&gt;</c>, puis ses variantes numérotées
        /// <c>&lt;Rôle&gt;1</c>, <c>&lt;Rôle&gt;2</c>… jusqu'à la première absente. Par chemin direct
        /// et non par recherche dans la base : cette question se pose une fois par rôle au montage,
        /// et une recherche coûterait sans rien apprendre de plus — même raison qu'
        /// <see cref="ArtDresser"/> pour ses modèles.
        /// </summary>
        public static IReadOnlyList<AudioClip> FindByConvention(string role)
        {
            List<AudioClip> clips = new List<AudioClip>();

            AudioClip plain = LoadFirstMatch(role);

            if (plain != null)
            {
                clips.Add(plain);
            }

            for (int variant = 1; ; variant++)
            {
                AudioClip found = LoadFirstMatch($"{role}{variant}");

                if (found == null)
                {
                    break;
                }

                clips.Add(found);
            }

            return clips;
        }

        private static AudioClip LoadFirstMatch(string name)
        {
            foreach (string extension in s_extensions)
            {
                AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>($"{ClipsFolder}/{name}{extension}");

                if (clip != null)
                {
                    return clip;
                }
            }

            return null;
        }
    }
}
