using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Donjon.Editor
{
    /// <summary>
    /// Habille l'interface de sprites importés, là où elle ne dessinait que des rectangles unis.
    ///
    /// Le pendant 2D d'<see cref="ArtDresser"/>, et bâti sur les mêmes principes — avec une
    /// différence qui simplifie tout : une image n'a ni collisionneur, ni volume, ni équilibrage.
    /// Un sprite mal choisi est laid, il ne rend rien injouable. Il n'y a donc pas de catalogue à
    /// allumer rôle par rôle : <b>la table ci-dessous est elle-même la liste de ce qu'on habille</b>,
    /// et rien qui n'y figure pas ne peut être pris. C'est la leçon des modèles, appliquée en amont :
    /// ce qui a cassé les niveaux n'était pas le fichier, c'était de balayer un dossier entier.
    ///
    /// <b>Le gris est voulu</b>. Le kit livre six teintes ; on ne prend que la grise, et la couleur
    /// continue de venir de l'<see cref="UnityEngine.UI.Image.color"/> que le montage écrit déjà.
    /// L'interface reste donc teintée par sa palette, et changer un ton ne demande pas de
    /// retélécharger un pack.
    ///
    /// <b>Les bordures sont la raison d'être de ce passage obligé</b>. Une image étirée sans
    /// découpe en neuf déforme ses coins : un bouton de 192 sur 64 tiré à 420 de large a des angles
    /// écrasés et un liseré qui bave. Unity ne peut découper que si l'import porte les bordures, et
    /// l'import ne les porte que si quelqu'un les écrit — c'est ici.
    /// </summary>
    public static class UiSkin
    {
        /// <summary>Où vit le kit, dans son propre dossier comme les modèles.</summary>
        public const string KitFolder = "Assets/Art/UI/Kit";

        // Les rôles de l'interface. Le rôle est le nom du fichier attendu sous KitFolder, sans
        // extension — c'est aussi ce que tools/fetch-assets.ps1 relit ici pour se refuser à copier
        // un fichier que personne n'irait chercher.
        public const string Panel = "Panel";
        public const string Button = "Button";
        public const string ButtonPressed = "ButtonPressed";
        public const string Field = "Field";

        /// <summary>
        /// Les bordures de découpe, en pixels, dans l'ordre où Unity les lit : gauche, bas, droite,
        /// haut. Relevées sur les fichiers du kit — les boutons y mesurent 192 sur 64 et les carrés
        /// 64 sur 64, avec un congé d'une quinzaine de pixels.
        ///
        /// Le bas est plus épais pour les boutons : le kit leur donne une tranche, qui est ce qui
        /// les fait paraître en relief. La découper avec le reste l'étirerait en un bandeau.
        /// </summary>
        private static readonly Dictionary<string, Vector4> s_borders = new Dictionary<string, Vector4>
        {
            { Panel, new Vector4(16f, 16f, 16f, 16f) },
            { Button, new Vector4(16f, 20f, 16f, 16f) },
            { ButtonPressed, new Vector4(16f, 16f, 16f, 16f) },
            { Field, new Vector4(16f, 16f, 16f, 16f) },
        };

        /// <summary>
        /// Le sprite d'un rôle, ou rien quand le kit n'a pas été récupéré. Rendre <c>null</c> est le
        /// cas ordinaire tant que <c>tools/fetch-assets.ps1</c> n'a pas tourné, et l'interface
        /// garde alors ses aplats — elle n'a jamais dépendu de ces fichiers pour fonctionner.
        /// </summary>
        public static Sprite Find(string role)
        {
            if (string.IsNullOrEmpty(role) || !s_borders.ContainsKey(role))
            {
                // Un rôle hors table est une faute de frappe, pas une extension : le dire, plutôt
                // que rendre un aplat et laisser chercher pourquoi ce panneau-là est resté nu.
                Debug.LogWarning($"{nameof(UiSkin)} : le rôle « {role} » n'est pas déclaré, l'élément gardera son aplat.");
                return null;
            }

            string path = $"{KitFolder}/{role}.png";

            if (!File.Exists(path))
            {
                return null;
            }

            Configure(path, s_borders[role]);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>
        /// Fait d'un PNG un sprite découpable, et n'y touche pas s'il l'est déjà.
        ///
        /// Le test avant écriture n'est pas une optimisation : <c>SaveAndReimport</c> réécrit le
        /// <c>.meta</c>, et le faire à chaque montage rendrait cinq fichiers modifiés à chaque tour
        /// sans qu'aucun pixel ait bougé.
        /// </summary>
        private static void Configure(string path, Vector4 border)
        {
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;

            if (importer == null)
            {
                return;
            }

            bool ready = importer.textureType == TextureImporterType.Sprite
                         && importer.spriteBorder == border
                         && importer.mipmapEnabled == false;

            if (ready)
            {
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spriteBorder = border;
            importer.alphaIsTransparency = true;

            // Une interface se regarde de face et à sa taille : les niveaux de détail ne feraient
            // que la rendre floue, et l'étalement des bords ferait baver les découpes l'une sur
            // l'autre.
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;

            importer.SaveAndReimport();
        }
    }
}
