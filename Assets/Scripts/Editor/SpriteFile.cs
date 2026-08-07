using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Donjon.Editor
{
    /// <summary>
    /// Écrit une figure dessinée par code sous forme de sprite, et la rend prête à être posée dans
    /// une interface.
    ///
    /// Le réglage d'import est la raison d'être de ce passage obligé : un PNG arrive par défaut en
    /// texture ordinaire, et affecté tel quel à une <see cref="UnityEngine.UI.Image"/> il ne s'y
    /// écrit tout simplement pas — sans erreur, sans image, sans rien qui dise pourquoi.
    ///
    /// Un fichier déjà présent n'est jamais redessiné : les PNG sont versionnés, et les regénérer à
    /// chaque montage produirait un binaire différent à chaque fois pour un résultat identique.
    /// </summary>
    public static class SpriteFile
    {
        public static Sprite Ensure(string path, Func<Texture2D> render)
        {
            if (!File.Exists(path))
            {
                EditorFolders.Ensure(Path.GetDirectoryName(path).Replace('\\', '/'));
                File.WriteAllBytes(path, render().EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }

            ConfigureAsSprite(path);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);

            if (sprite == null)
            {
                Debug.LogError($"Montage : le sprite {path} n'a pas pu être chargé, la figure restera invisible.");
            }

            return sprite;
        }

        private static void ConfigureAsSprite(string path)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;

            if (importer == null || importer.textureType == TextureImporterType.Sprite)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }
    }
}
