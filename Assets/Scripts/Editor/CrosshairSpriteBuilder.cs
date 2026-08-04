using System.IO;
using UnityEditor;
using UnityEngine;

namespace Donjon.Editor
{
    /// <summary>
    /// Dessine les formes de l'ATH et les enregistre comme sprites : le viseur, et le carré plein
    /// dont sont faites les jauges.
    ///
    /// Générées plutôt qu'importées : ce sont des figures géométriques que du code décrit en
    /// quelques lignes, là où un fichier image serait un binaire opaque de plus dans le dépôt,
    /// impossible à relire et à ajuster. Le montage reste ainsi reproductible de bout en bout.
    /// </summary>
    public static class CrosshairSpriteBuilder
    {
        public const string SpritesFolder = "Assets/Art/UI";

        private const string RingPath = SpritesFolder + "/CrosshairRing.png";
        private const string DotPath = SpritesFolder + "/CrosshairDot.png";
        private const string BarPath = SpritesFolder + "/Bar.png";
        private const int Resolution = 128;

        /// <summary>
        /// Le carré plein des jauges.
        ///
        /// Indispensable, et pas seulement décoratif : une <see cref="UnityEngine.UI.Image"/> sans
        /// sprite dessine un rectangle plein et ignore son <c>fillAmount</c>. Une barre de vie
        /// montée sans lui reste éternellement pleine, sans qu'aucune erreur ne le signale.
        /// </summary>
        public static Sprite BuildBar()
        {
            return Build(BarPath, (_, _) => 1f);
        }

        /// <summary>L'anneau, que le viseur remplit en arc pour montrer le rechargement.</summary>
        public static Sprite BuildRing()
        {
            return Build(RingPath, DrawRing);
        }

        /// <summary>Le point central, qui marque la visée elle-même.</summary>
        public static Sprite BuildDot()
        {
            return Build(DotPath, DrawDot);
        }

        private static Sprite Build(string path, System.Func<float, float, float> coverage)
        {
            if (!File.Exists(path))
            {
                EditorFolders.Ensure(SpritesFolder);
                File.WriteAllBytes(path, Render(coverage).EncodeToPNG());
                AssetDatabase.ImportAsset(path);
            }

            ConfigureAsSprite(path);
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);

            if (sprite == null)
            {
                Debug.LogError($"Montage : le sprite {path} n'a pas pu être chargé, le viseur restera invisible.");
            }

            return sprite;
        }

        /// <summary>
        /// Peint la figure en blanc, l'opacité portant la forme : le viseur la teinte ensuite selon
        /// que l'arme est prête ou non, ce qu'une image déjà colorée interdirait.
        /// </summary>
        private static Texture2D Render(System.Func<float, float, float> coverage)
        {
            Texture2D texture = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false);
            float center = (Resolution - 1) * 0.5f;

            for (int y = 0; y < Resolution; y++)
            {
                for (int x = 0; x < Resolution; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, coverage(distance, center)));
                }
            }

            texture.Apply();
            return texture;
        }

        /// <summary>
        /// Un anneau aux bords adoucis sur un pixel. Sans cet adoucissement, un cercle tracé pixel
        /// par pixel se voit crénelé dès qu'il est affiché à une autre taille que la sienne.
        /// </summary>
        private static float DrawRing(float distance, float center)
        {
            const float Thickness = 5f;
            float radius = center * 0.82f;
            float edge = Mathf.Abs(distance - radius);
            return Mathf.Clamp01((Thickness - edge) / 1.5f);
        }

        private static float DrawDot(float distance, float center)
        {
            float radius = center * 0.16f;
            return Mathf.Clamp01((radius - distance) / 1.5f);
        }

        /// <summary>
        /// Règle l'import. Un PNG arrive par défaut en texture ordinaire : affecté à une
        /// <see cref="UnityEngine.UI.Image"/> tel quel, il ne s'y écrit tout simplement pas.
        /// </summary>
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
