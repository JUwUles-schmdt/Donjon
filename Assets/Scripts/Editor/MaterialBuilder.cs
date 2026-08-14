using UnityEditor;
using UnityEngine;

namespace Donjon.Editor
{
    /// <summary>
    /// Les couleurs du jeu, sous forme de matériaux d'assets.
    ///
    /// Un matériau par rôle et non par objet : les six murs d'une salle partagent le même, si bien
    /// qu'en changer la teinte les repeint tous. C'est aussi ce qui évite de laisser dans la scène
    /// autant de matériaux que de cubes, qu'aucun rendu ne saurait regrouper.
    /// </summary>
    public static class MaterialBuilder
    {
        public const string MaterialsFolder = "Assets/Art/Materials";

        // URP ne lit pas _Color, hérité du rendu intégré : une couleur écrite là ne se voit
        // nulle part, et l'objet reste du gris par défaut sans qu'aucune erreur soit signalée.
        private const string BaseColorProperty = "_BaseColor";
        private const string ShaderName = "Universal Render Pipeline/Lit";
        private const string UnlitShaderName = "Universal Render Pipeline/Unlit";
        private const string TriplanarShaderName = "Donjon/Triplanaire";

        private const string BaseMapProperty = "_BaseMap";
        private const string ScaleProperty = "_MetresParMotif";
        private const string AnchorProperty = "_AncreSurObjet";

        /// <summary>
        /// Le verdict sur le shader de matière, rendu une fois. <see cref="ShaderUtil.ShaderHasError"/>
        /// recompile pour répondre, et la question se pose deux cent cinquante fois par montage.
        /// </summary>
        private static bool s_triplanarChecked;
        private static bool s_triplanarUsable;

        /// <summary>
        /// Peint un objet, en créant le matériau du rôle demandé s'il n'existe pas encore.
        /// Sans <see cref="Renderer"/>, l'objet est laissé tel quel : les volumes de détection
        /// et les points d'ancrage n'ont rien à montrer.
        ///
        /// C'est aussi, et pour la même raison, le seul endroit du montage où un modèle importé
        /// vient remplacer une primitive : tout ce qui se voit passe ici avec le nom de son rôle en
        /// main. Voir <see cref="ArtDresser"/> — sans modèle prévu, rien ne change.
        ///
        /// Rend vrai quand un modèle a effectivement pris la place. Presque tous les appelants
        /// l'ignorent, et c'est bien ainsi ; il ne sert qu'à ceux qui complètent une primitive de
        /// morceaux dont un modèle rend le port inutile — les cornes du minotaure, qu'un démon
        /// habillé porterait alors en double, aux tempes et en cubes.
        /// </summary>
        public static bool Paint(GameObject go, string role, Color color)
        {
            if (go == null)
            {
                return false;
            }

            Renderer renderer = go.GetComponent<Renderer>();

            if (renderer == null)
            {
                return false;
            }

            // Le matériau est écrit même quand un modèle va prendre la place : la palette reste
            // complète, c'est elle qui tient la liste des rôles habillables, et retirer le modèle
            // doit rendre le jeu exactement tel qu'il était.
            renderer.sharedMaterial = Get(role, color);
            return ArtDresser.Dress(go, role);
        }

        /// <summary>
        /// Rend un matériau translucide et sans éclairage, celui des effets : traînée de lame,
        /// onde de choc. Créé au besoin et remis à sa couleur de référence.
        ///
        /// Sans éclairage à dessein : un effet doit garder la même intensité dans une cave et en
        /// plein soleil, sans quoi la traînée d'un coup d'épée disparaîtrait précisément là où
        /// l'on voit le moins bien.
        ///
        /// La transparence d'URP ne s'obtient pas en baissant l'alpha : il faut basculer le mode de
        /// surface, les facteurs de mélange, l'écriture de profondeur et la file de rendu. Un
        /// matériau à qui l'on n'aurait donné qu'un alpha resterait parfaitement opaque.
        /// </summary>
        public static Material GetTransparent(string role, Color color)
        {
            EditorFolders.Ensure(MaterialsFolder);
            string path = $"{MaterialsFolder}/{role}.mat";

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                Shader shader = Shader.Find(UnlitShaderName);

                if (shader == null)
                {
                    Debug.LogError($"MaterialBuilder : shader {UnlitShaderName} introuvable, {role} n'aura aucun effet.");
                    return null;
                }

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);
                AssetDatabase.SaveAssets();
            }

            material.SetFloat("_Surface", 1f);
            material.SetFloat("_Blend", 0f);
            material.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Off);
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.DisableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;

            material.SetColor(BaseColorProperty, color);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// Rend le matériau d'un rôle, créé au besoin et remis à sa couleur de référence.
        ///
        /// Rechargé depuis la base à chaque appel plutôt que gardé en mémoire : ouvrir une scène
        /// décharge les assets que plus rien ne retient, et un matériau transporté d'une scène à
        /// l'autre y serait écrit vide — le même piège que les catalogues.
        /// </summary>
        public static Material Get(string role, Color color)
        {
            EditorFolders.Ensure(MaterialsFolder);
            string path = $"{MaterialsFolder}/{role}.mat";

            Material material = AssetDatabase.LoadAssetAtPath<Material>(path);

            if (material == null)
            {
                Shader shader = Shader.Find(ShaderName);

                if (shader == null)
                {
                    Debug.LogError($"MaterialBuilder : shader {ShaderName} introuvable, {role} restera gris.");
                    return null;
                }

                material = new Material(shader);
                AssetDatabase.CreateAsset(material, path);

                // Écrit sur-le-champ : le montage enchaîne six scènes, et un matériau créé mais
                // pas encore sur le disque serait introuvable au rechargement de la scène
                // suivante — qui tenterait alors de le créer une seconde fois, au même chemin.
                AssetDatabase.SaveAssets();
            }

            Texturize(material, role);

            // Écrite après le choix du shader, et non avant : changer de shader ne reporte que les
            // propriétés qui existent des deux côtés, et une teinte posée d'abord serait perdue.
            material.SetColor(BaseColorProperty, color);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// Donne au matériau la matière de sa famille, ou le laisse en aplat.
        ///
        /// Les deux chemins sont écrits, et c'est voulu : un rôle qui perd sa famille, ou dont la
        /// texture disparaît du disque, retourne à l'aplat au montage suivant au lieu de garder un
        /// shader qui ne trouve plus rien. Le montage se rejoue, il ne s'ajoute pas.
        /// </summary>
        private static void Texturize(Material material, string role)
        {
            Shader triplanar = Triplanar();
            Texture2D texture = null;
            float metresParMotif = 2f;
            bool ancreSurObjet = false;

            if (triplanar != null && MaterialFamilies.TryGet(role, out string family, out metresParMotif, out ancreSurObjet))
            {
                // Rechargée à chaque appel comme tout le reste : ouvrir une scène décharge les
                // assets que plus rien ne retient, et une texture transportée d'une scène à
                // l'autre s'écrirait vide.
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{MaterialFamilies.TexturesFolder}/{family}.jpg");
            }

            if (texture == null)
            {
                Shader lit = Shader.Find(ShaderName);

                if (lit != null && material.shader != lit)
                {
                    material.shader = lit;
                }

                return;
            }

            if (material.shader != triplanar)
            {
                material.shader = triplanar;
            }

            material.SetTexture(BaseMapProperty, texture);
            material.SetFloat(ScaleProperty, metresParMotif);

            // Écrit dans les deux sens, comme le reste : un rôle qui cesserait de se déplacer doit
            // reprendre le plaquage du monde au montage suivant, et non garder celui d'avant.
            material.SetFloat(AnchorProperty, ancreSurObjet ? 1f : 0f);
        }

        /// <summary>
        /// Le shader de matière, ou rien s'il manque ou ne compile pas.
        ///
        /// <b>Ce contrôle est la raison pour laquelle ce shader peut être écrit sans éditeur.</b> Un
        /// shader fautif ne se signale pas : il rend le magenta, et le rendrait ici sur tout le
        /// décor d'un coup. <see cref="ShaderUtil.ShaderHasError"/> permet au montage de le
        /// constater et de retomber sur l'aplat d'avant, en le disant — le pire cas devient « pas de
        /// texture » au lieu de « plus de jeu ».
        ///
        /// Le verdict n'est rendu qu'une fois : corriger le shader demande donc de relancer
        /// l'éditeur, ce qui est de toute façon le cas pour tout ce qui touche à la compilation.
        /// </summary>
        private static Shader Triplanar()
        {
            Shader shader = Shader.Find(TriplanarShaderName);

            if (shader == null)
            {
                return null;
            }

            if (!s_triplanarChecked)
            {
                s_triplanarChecked = true;
                s_triplanarUsable = !ShaderUtil.ShaderHasError(shader);

                if (!s_triplanarUsable)
                {
                    Debug.LogError(
                        $"MaterialBuilder : {TriplanarShaderName} ne compile pas — le décor garde ses aplats. "
                        + "Sélectionne Assets/Art/Shaders/Triplanaire.shader pour lire la ligne fautive.");
                }
            }

            return s_triplanarUsable ? shader : null;
        }
    }
}
