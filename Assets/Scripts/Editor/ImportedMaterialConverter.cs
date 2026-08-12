using System.Text;
using UnityEditor;
using UnityEngine;

namespace Donjon.Editor
{
    /// <summary>
    /// Rebat en URP les matériaux qu'un modèle importé apporte avec lui.
    ///
    /// Un FBX ou un glTF arrive presque toujours habillé de matériaux du rendu intégré, que le
    /// pack a produits pour un autre projet. En URP, leur nuanceur n'existe pas : le modèle sort
    /// en <b>rose de matériau manquant</b>, et — plus grave, parce que c'est silencieux — la teinte
    /// d'annonce des coups n'a plus où s'écrire. Tout ce qui teinte dans ce jeu écrit
    /// <c>_BaseColor</c>, propriété qu'un matériau du rendu intégré n'a pas ; un modèle non converti
    /// est donc un ennemi qui ne rougit plus avant de frapper.
    ///
    /// La conversion se fait <b>au montage et non à la main</b>. L'éditeur sait le faire
    /// (<c>Edit &gt; Rendering &gt; Materials &gt; Convert Selected</c>), mais c'est un geste à
    /// refaire à chaque pack importé et qui se perd dès qu'on l'oublie : exactement ce que ce dépôt
    /// a décidé de ne jamais laisser au clic. Branché ici, cela vaut aussi pour tout ce qui entrera
    /// plus tard, sans que personne ait à y penser.
    ///
    /// <b>Les matériaux convertis sont des assets</b>, jamais des matériaux de mémoire. Le montage
    /// ouvre les scènes l'une après l'autre, et ouvrir une scène décharge ce que plus rien ne
    /// retient : un matériau créé à la volée deviendrait une référence morte au niveau suivant, et
    /// l'on retrouverait le rose qu'on croyait avoir chassé.
    /// </summary>
    public static class ImportedMaterialConverter
    {
        /// <summary>
        /// Où sont écrits les matériaux convertis. Hors de
        /// <see cref="MaterialBuilder.MaterialsFolder"/> à dessein : la liste des rôles d'art se
        /// relève sur les <c>.mat</c> de ce dossier, et y déposer les matériaux d'un pack
        /// inventerait autant de rôles que le pack a de matières.
        /// </summary>
        public const string ConvertedFolder = "Assets/Art/Converted";

        private const string ShaderName = "Universal Render Pipeline/Lit";
        private const string BaseColorProperty = "_BaseColor";
        private const string BaseMapProperty = "_BaseMap";
        private const string LegacyColorProperty = "_Color";
        private const string LegacyMapProperty = "_MainTex";

        /// <summary>
        /// Rebat les matériaux de tout ce que ce modèle affiche. Sans effet sur ce qui est déjà en
        /// URP, ce qui est le cas des modèles convertis à un montage précédent.
        /// </summary>
        public static void Convert(GameObject instance)
        {
            if (instance == null)
            {
                return;
            }

            foreach (Renderer renderer in instance.GetComponentsInChildren<Renderer>(true))
            {
                Material[] materials = renderer.sharedMaterials;
                bool changed = false;

                for (int i = 0; i < materials.Length; i++)
                {
                    Material rebuilt = Rebuild(materials[i]);

                    if (rebuilt != materials[i])
                    {
                        materials[i] = rebuilt;
                        changed = true;
                    }
                }

                if (changed)
                {
                    renderer.sharedMaterials = materials;
                }
            }
        }

        /// <summary>
        /// Le matériau URP qui correspond à celui-ci, écrit une fois pour toutes. Rend le matériau
        /// d'origine quand il n'y a rien à faire ou rien à faire de bon : un modèle mal habillé
        /// vaut toujours mieux qu'un montage interrompu.
        /// </summary>
        private static Material Rebuild(Material source)
        {
            if (source == null || IsUniversal(source))
            {
                return source;
            }

            string path = $"{ConvertedFolder}/{Key(source)}.mat";

            // Relu depuis la base à chaque appel plutôt que gardé en mémoire : voir le propos de la
            // classe sur les scènes ouvertes l'une après l'autre.
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (existing != null)
            {
                return existing;
            }

            Shader shader = Shader.Find(ShaderName);

            if (shader == null)
            {
                Debug.LogWarning($"{nameof(ImportedMaterialConverter)} : le nuanceur « {ShaderName} » est introuvable, {source.name} reste tel quel.");
                return source;
            }

            var converted = new Material(shader) { name = source.name };

            CarryColor(source, converted);
            CarryAlbedo(source, converted);

            EditorFolders.Ensure(ConvertedFolder);
            AssetDatabase.CreateAsset(converted, path);
            return converted;
        }

        /// <summary>
        /// Un matériau est déjà bon quand il porte <c>_BaseColor</c>. Reconnu par cette propriété et
        /// non par le nom de son nuanceur : c'est précisément d'elle que le jeu a besoin, et la
        /// poser comme critère fait passer sans bruit les nuanceurs graphiques et les variantes que
        /// les importeurs produisent eux-mêmes, dont on ne saurait pas dresser la liste.
        /// </summary>
        private static bool IsUniversal(Material material)
        {
            return material.shader != null && material.HasProperty(BaseColorProperty);
        }

        /// <summary>La teinte du pack, reprise telle quelle. Un matériau sans couleur garde le blanc.</summary>
        private static void CarryColor(Material source, Material converted)
        {
            if (source.HasProperty(LegacyColorProperty))
            {
                converted.SetColor(BaseColorProperty, source.GetColor(LegacyColorProperty));
            }
        }

        /// <summary>
        /// La texture d'albédo, avec son cadrage. Les kits libres travaillent presque tous à
        /// l'atlas — une seule image pour tout un pack —, si bien que la perdre rend un modèle d'une
        /// seule couleur, sans que rien ne le signale.
        /// </summary>
        private static void CarryAlbedo(Material source, Material converted)
        {
            if (!source.HasProperty(LegacyMapProperty))
            {
                return;
            }

            Texture albedo = source.GetTexture(LegacyMapProperty);

            if (albedo == null)
            {
                return;
            }

            converted.SetTexture(BaseMapProperty, albedo);
            converted.SetTextureScale(BaseMapProperty, source.GetTextureScale(LegacyMapProperty));
            converted.SetTextureOffset(BaseMapProperty, source.GetTextureOffset(LegacyMapProperty));
        }

        /// <summary>
        /// Le nom du fichier converti : celui du matériau, suivi du début du GUID de l'asset d'où il
        /// vient. Deux packs nomment volontiers « Material » ou « colormap » leur matière
        /// principale ; sans cette marque, le second écraserait le premier et un mur porterait la
        /// peau d'un rat.
        /// </summary>
        private static string Key(Material source)
        {
            string guid = AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(source));
            string stamp = string.IsNullOrEmpty(guid) ? "sansorigine" : guid.Substring(0, 8);
            return $"{Sanitize(source.name)}_{stamp}";
        }

        /// <summary>Un nom de matériau peut porter ce qu'un nom de fichier ne supporte pas.</summary>
        private static string Sanitize(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return "SansNom";
            }

            var builder = new StringBuilder(name.Length);

            foreach (char letter in name)
            {
                builder.Append(char.IsLetterOrDigit(letter) || letter == '_' || letter == '-' ? letter : '_');
            }

            return builder.ToString();
        }
    }
}
