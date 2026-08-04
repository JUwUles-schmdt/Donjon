using System.IO;
using UnityEditor;

namespace Donjon.Editor
{
    /// <summary>
    /// Crée les dossiers d'assets manquants. Regroupé ici parce que les quatre constructeurs du
    /// montage en ont besoin : une copie par constructeur finirait par diverger.
    /// </summary>
    public static class EditorFolders
    {
        /// <summary>
        /// Crée le dossier et tous ses parents manquants. Un dossier déjà présent est laissé tel
        /// quel, ce qui rend l'appel sûr à chaque relance du montage.
        /// </summary>
        public static void Ensure(string folder)
        {
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder))
            {
                return;
            }

            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            string leaf = Path.GetFileName(folder);

            if (string.IsNullOrEmpty(parent) || string.IsNullOrEmpty(leaf))
            {
                return;
            }

            Ensure(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
