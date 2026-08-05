using System.IO;
using UnityEngine;

namespace Donjon.Core.Save
{
    /// <summary>
    /// Les emplacements de sauvegarde : trois progressions distinctes sur la même machine, dont une
    /// seule est ouverte à la fois.
    ///
    /// Une partie de Donjon n'a pas de fin — on améliore, on repart, on améliore encore. Avec un
    /// fichier unique, recommencer à zéro imposait d'effacer ce qu'on avait, et deux personnes qui
    /// se prêtaient la machine se partageaient la même cagnotte. Trois emplacements résolvent les
    /// deux, et les effacer un par un rend le recommencement possible sans rien perdre d'autre.
    ///
    /// L'emplacement choisi vit dans les préférences locales, comme le pseudo : il appartient à la
    /// machine et non à la partie, et il doit être connu avant que la boucle ne démarre — c'est lui
    /// qui décide du fichier qu'elle ouvrira.
    /// </summary>
    public static class SaveSlots
    {
        /// <summary>Nombre d'emplacements. Trois : assez pour se partager la machine, assez peu pour choisir vite.</summary>
        public const int Count = 3;

        private const string PreferenceKey = "donjon.emplacement";
        private const string FilePattern = "donjon-progression-{0}.json";

        /// <summary>L'emplacement ouvert, de 1 à <see cref="Count"/>.</summary>
        public static int Active
        {
            get => Mathf.Clamp(PlayerPrefs.GetInt(PreferenceKey, 1), 1, Count);
            private set => PlayerPrefs.SetInt(PreferenceKey, Mathf.Clamp(value, 1, Count));
        }

        /// <summary>
        /// Ouvre un emplacement. Sans effet sur une partie en cours : la boucle lit son fichier au
        /// démarrage, et changer d'emplacement en jeu ne déplacerait pas ce qui a déjà été chargé.
        /// </summary>
        public static void Select(int slot)
        {
            Active = slot;
            PlayerPrefs.Save();
        }

        /// <summary>Le fichier d'un emplacement, qu'il existe ou non.</summary>
        public static string PathFor(int slot)
        {
            return Path.Combine(Application.persistentDataPath, string.Format(FilePattern, Mathf.Clamp(slot, 1, Count)));
        }

        /// <summary>De quoi lire et écrire un emplacement donné.</summary>
        public static SaveRepository Open(int slot)
        {
            return new SaveRepository(PathFor(slot));
        }

        /// <summary>De quoi lire et écrire l'emplacement ouvert. C'est ce qu'emploie la boucle.</summary>
        public static SaveRepository OpenActive()
        {
            return Open(Active);
        }

        public static bool Exists(int slot)
        {
            return File.Exists(PathFor(slot));
        }

        /// <summary>Efface un emplacement. Ce qu'il contenait est perdu, et c'est ce qu'on veut.</summary>
        public static void Delete(int slot)
        {
            Open(slot).Delete();
        }

        /// <summary>
        /// Ce qu'il y a dans un emplacement, en une ligne : la cagnotte et le nombre de paliers
        /// achetés. Deux chiffres suffisent à reconnaître sa partie — l'un dit ce qu'on a mis de
        /// côté, l'autre ce qu'on en a fait.
        /// </summary>
        public static string Describe(int slot)
        {
            if (!Open(slot).TryLoad(out SaveData data))
            {
                return "vide";
            }

            int tiers = 0;

            if (data.TrackTiers != null)
            {
                foreach (int tier in data.TrackTiers)
                {
                    tiers += tier;
                }
            }

            return $"{data.Balance} pièces · {tiers} palier{(tiers > 1 ? "s" : string.Empty)}";
        }
    }
}
