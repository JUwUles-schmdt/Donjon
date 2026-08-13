using Donjon.Core.Economy;
using Donjon.Gameplay.Player;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Donjon.Editor
{
    /// <summary>
    /// Monte les trois armes qu'on voit dans la main de l'avatar, en primitives assemblées.
    ///
    /// Trois silhouettes nettes plutôt que trois modèles détaillés : ce qui compte est de
    /// reconnaître d'un coup d'œil ce qu'on porte — une lame fine et longue, une lame large à
    /// garde droite, une masse au bout d'un manche court. Le reste viendrait de modèles qu'on n'a pas.
    ///
    /// Les trois sont montées ensemble sous le même point d'ancrage et seule celle qui est portée
    /// reste allumée : changer d'arme à l'armurerie n'a alors rien à instancier, ce qui compte le
    /// jour où l'équipement passera par le réseau.
    /// </summary>
    public static class WeaponModelBuilder
    {
        /// <summary>Le cylindre primitif mesure deux unités de haut : sa longueur vaut deux fois son échelle.</summary>
        private const float CylinderScaleForLength = 0.5f;

        /// <summary>
        /// Monte les trois armes et le balai sous le point d'ancrage donné, puis habille chacune du
        /// modèle de son rôle si le catalogue en demande un.
        ///
        /// L'habillage porte sur <b>l'arme entière</b>, et c'est tout l'objet de ces quatre lignes.
        /// Les morceaux sont peints d'un rôle qui dit leur matière — <c>WeaponSteel</c>,
        /// <c>WeaponGrip</c> — et que les quatre armes se partagent ; un modèle branché là
        /// donnerait la même lame à l'épée, à la rapière et à la massue. Le rôle qui désigne une
        /// épée est <c>Epee</c>, et il ne se peint nulle part : il ne vaut que pour l'assemblage.
        ///
        /// Les primitives restent dessous, seulement éteintes. Sans modèle prévu, rien ne change ;
        /// avec, on retrouve le jeu d'avant en éteignant la ligne du catalogue.
        /// </summary>
        public static void BuildAll(Transform anchor)
        {
            Dress(BuildSword(anchor), WeaponType.Epee);
            Dress(BuildRapier(anchor), WeaponType.Rapiere);
            Dress(BuildMace(anchor), WeaponType.Massue);
            Dress(BuildBroom(anchor), WeaponType.Balai);
        }

        /// <summary>Habille une arme montée, si son rôle est allumé dans le catalogue d'art.</summary>
        private static void Dress(Transform root, WeaponType weaponType)
        {
            ArtDresser.DressAssembly(root.gameObject, weaponType.ToString());
        }

        /// <summary>
        /// L'épée : lame large, garde droite, pommeau lourd. C'est celle qui se tient en travers
        /// pendant une parade, d'où la garde marquée — c'est elle qu'on présente aux coups.
        /// </summary>
        private static Transform BuildSword(Transform anchor)
        {
            Transform root = CreateModel(anchor, WeaponType.Epee, new Vector3(-18f, -10f, 8f));

            Part(root, PrimitiveType.Sphere, "WeaponGuard", Palette.WeaponGuard,
                new Vector3(0f, 0f, -0.135f), Vector3.zero, new Vector3(0.055f, 0.055f, 0.055f));

            Part(root, PrimitiveType.Cylinder, "WeaponGrip", Palette.WeaponGrip,
                new Vector3(0f, 0f, -0.055f), s_lyingFlat, Rod(0.042f, 0.15f));

            Part(root, PrimitiveType.Cube, "WeaponGuard", Palette.WeaponGuard,
                new Vector3(0f, 0f, 0.035f), Vector3.zero, new Vector3(0.22f, 0.035f, 0.05f));

            Part(root, PrimitiveType.Cylinder, "WeaponSteel", Palette.WeaponSteel,
                new Vector3(0f, 0f, 0.345f), s_lyingFlat, new Vector3(0.05f, 0.31f, 0.017f));

            return root;
        }

        /// <summary>
        /// La rapière : tout en longueur, coquille arrondie, lame d'estoc. Sa silhouette annonce sa
        /// portée, la plus longue des trois, et sa fente droit devant.
        /// </summary>
        private static Transform BuildRapier(Transform anchor)
        {
            Transform root = CreateModel(anchor, WeaponType.Rapiere, new Vector3(-12f, -6f, 0f));

            Part(root, PrimitiveType.Sphere, "WeaponGuard", Palette.WeaponGuard,
                new Vector3(0f, 0f, -0.125f), Vector3.zero, new Vector3(0.045f, 0.045f, 0.045f));

            Part(root, PrimitiveType.Cylinder, "WeaponGrip", Palette.WeaponGrip,
                new Vector3(0f, 0f, -0.05f), s_lyingFlat, Rod(0.032f, 0.13f));

            Part(root, PrimitiveType.Sphere, "WeaponGuard", Palette.WeaponGuard,
                new Vector3(0f, 0f, 0.03f), Vector3.zero, new Vector3(0.11f, 0.11f, 0.07f));

            Part(root, PrimitiveType.Cylinder, "WeaponSteel", Palette.WeaponSteel,
                new Vector3(0f, 0f, 0.4f), s_lyingFlat, Rod(0.022f, 0.68f));

            return root;
        }

        /// <summary>
        /// La massue : manche court, tête cubique cloutée. Rien n'y est fin, ce qui se lit de loin
        /// et dit ce que fait son tour — écarter, et non trancher.
        /// </summary>
        private static Transform BuildMace(Transform anchor)
        {
            Transform root = CreateModel(anchor, WeaponType.Massue, new Vector3(-22f, -8f, 10f));

            Part(root, PrimitiveType.Sphere, "WeaponGuard", Palette.WeaponGuard,
                new Vector3(0f, 0f, -0.1f), Vector3.zero, new Vector3(0.06f, 0.06f, 0.06f));

            Part(root, PrimitiveType.Cylinder, "WeaponGrip", Palette.WeaponGrip,
                new Vector3(0f, 0f, 0.05f), s_lyingFlat, Rod(0.05f, 0.28f));

            Part(root, PrimitiveType.Cylinder, "WeaponGuard", Palette.WeaponGuard,
                new Vector3(0f, 0f, 0.2f), s_lyingFlat, Rod(0.085f, 0.04f));

            Part(root, PrimitiveType.Cube, "MaceHead", Palette.MaceHead,
                new Vector3(0f, 0f, 0.33f), Vector3.zero, new Vector3(0.17f, 0.17f, 0.22f));

            // Quatre clous autour de la tête, tournés d'un huitième de tour : c'est ce qui empêche
            // la massue de se lire comme une simple boîte au bout d'un bâton.
            for (int i = 0; i < 4; i++)
            {
                float angle = i * 90f * Mathf.Deg2Rad;

                Part(root, PrimitiveType.Cube, "MaceHead", Palette.MaceHead,
                    new Vector3(Mathf.Cos(angle) * 0.105f, Mathf.Sin(angle) * 0.105f, 0.33f),
                    new Vector3(0f, 0f, 45f),
                    new Vector3(0.07f, 0.07f, 0.14f));
            }

            return root;
        }

        /// <summary>
        /// Le balai : un long manche et une brosse au bout. Rien qui brille, rien qui coupe — on
        /// doit voir au premier coup d'œil que l'équipe a laissé ses armes à l'entrée.
        ///
        /// Il est plus incliné que les trois autres, brosse vers le sol : c'est ce qui dit qu'on
        /// balaie et non qu'on se bat, avant même d'avoir donné le premier coup.
        /// </summary>
        private static Transform BuildBroom(Transform anchor)
        {
            Transform root = CreateModel(anchor, WeaponType.Balai, new Vector3(-42f, -8f, 6f));

            Part(root, PrimitiveType.Cylinder, "BroomHandle", Palette.BroomHandle,
                new Vector3(0f, 0f, 0.28f), s_lyingFlat, Rod(0.038f, 0.9f));

            Part(root, PrimitiveType.Cube, "BroomBristles", Palette.BroomBristles,
                new Vector3(0f, 0f, 0.78f), Vector3.zero, new Vector3(0.3f, 0.07f, 0.16f));

            return root;
        }

        /// <summary>
        /// Crée la racine d'un modèle d'arme, inclinée comme une arme qu'on tient : pointée droit
        /// devant, elle ressemblerait à une lance posée sur l'objectif plutôt qu'à une arme au poing.
        /// </summary>
        private static Transform CreateModel(Transform anchor, WeaponType weaponType, Vector3 tilt)
        {
            GameObject model = new GameObject(weaponType.ToString());
            model.transform.SetParent(anchor, false);
            model.transform.localEulerAngles = tilt;

            WeaponModel component = model.AddComponent<WeaponModel>();
            EditorSerialization.SetEnum(component, "_weaponType", (int)weaponType);

            return model.transform;
        }

        /// <summary>
        /// Pose une forme dans le modèle. Le collisionneur de la primitive est retiré : une arme qui
        /// heurterait le décor pousserait son porteur à travers les murs, et les coups qu'elle porte
        /// passent de toute façon par la sphère de détection de <see cref="Donjon.Gameplay.Player.PlayerWeapon"/>.
        /// </summary>
        private static void Part(
            Transform parent,
            PrimitiveType primitive,
            string role,
            Color color,
            Vector3 localPosition,
            Vector3 localRotation,
            Vector3 localScale)
        {
            GameObject part = GameObject.CreatePrimitive(primitive);
            part.name = role;

            Collider collider = part.GetComponent<Collider>();

            if (collider != null)
            {
                Object.DestroyImmediate(collider);
            }

            part.transform.SetParent(parent, false);
            part.transform.localPosition = localPosition;
            part.transform.localEulerAngles = localRotation;
            part.transform.localScale = localScale;

            MaterialBuilder.Paint(part, role, color);
        }

        /// <summary>
        /// Couche un cylindre le long de l'axe du modèle : dressé, il pointerait vers le ciel là où
        /// une lame doit pointer vers l'avant.
        /// </summary>
        private static readonly Vector3 s_lyingFlat = new Vector3(90f, 0f, 0f);

        /// <summary>Échelle d'un cylindre couché, d'après le diamètre et la longueur voulus.</summary>
        private static Vector3 Rod(float diameter, float length)
        {
            return new Vector3(diameter, length * CylinderScaleForLength, diameter);
        }
    }
}
