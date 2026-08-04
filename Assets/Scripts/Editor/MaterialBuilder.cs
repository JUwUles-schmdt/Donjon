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

        /// <summary>
        /// Peint un objet, en créant le matériau du rôle demandé s'il n'existe pas encore.
        /// Sans <see cref="Renderer"/>, l'objet est laissé tel quel : les volumes de détection
        /// et les points d'ancrage n'ont rien à montrer.
        /// </summary>
        public static void Paint(GameObject go, string role, Color color)
        {
            if (go == null)
            {
                return;
            }

            Renderer renderer = go.GetComponent<Renderer>();

            if (renderer == null)
            {
                return;
            }

            renderer.sharedMaterial = Get(role, color);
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

            material.SetColor(BaseColorProperty, color);
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
