using System;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Editor
{
    /// <summary>
    /// Dessine les six trouvailles du dédale : un symbole par coffre possible.
    ///
    /// Une figure et pas seulement une couleur, parce que ces six-là se lisent d'un coup d'œil au
    /// milieu d'une fuite : un bouclier, deux chevrons, une lame, une croix, une onde, une flèche.
    /// Six pastilles de couleurs différentes auraient demandé de se souvenir laquelle est laquelle,
    /// ce qui est exactement l'effort qu'un panneau d'inventaire doit éviter.
    ///
    /// Les symboles sont peints en blanc, l'opacité portant la forme : c'est l'interface qui les
    /// teinte ensuite, et qui les éteint en gris quand la trouvaille n'a pas encore été ramassée.
    /// </summary>
    public static class PowerUpIconBuilder
    {
        private const int Resolution = 128;

        public static Sprite Build(PowerUpKind kind)
        {
            Func<Vector2, float> shape = ShapeOf(kind);
            return SpriteFile.Ensure($"{CrosshairSpriteBuilder.SpritesFolder}/PowerUp{kind}.png", () => Render(shape));
        }

        /// <summary>
        /// Les six symboles, dans l'ordre de leur énumération. C'est cet ordre qui fait la liaison :
        /// ce qui les affiche en jeu ne connaît qu'un numéro de trouvaille, et va chercher le
        /// symbole à la même place dans le tableau.
        /// </summary>
        public static UnityEngine.Object[] BuildAll()
        {
            PowerUpKind[] kinds = (PowerUpKind[])Enum.GetValues(typeof(PowerUpKind));
            UnityEngine.Object[] icons = new UnityEngine.Object[kinds.Length];

            for (int i = 0; i < kinds.Length; i++)
            {
                icons[i] = Build(kinds[i]);
            }

            return icons;
        }

        /// <summary>
        /// La couleur d'une trouvaille, celle de son symbole comme de sa case. Elle vient du jeu et
        /// non de la palette du montage : le butin qui sort d'un coffre est peint en cours de
        /// partie, et les deux doivent être de la même couleur.
        /// </summary>
        public static Color ColorOf(PowerUpKind kind)
        {
            return PowerUpVisuals.ColorOf(kind);
        }

        /// <summary>
        /// La figure de chaque trouvaille, décrite par sa distance signée : négative dedans,
        /// positive dehors. Décrire une forme par sa distance plutôt que par ses pixels est ce qui
        /// permet d'adoucir ses bords sans les connaître — il suffit de regarder de combien on est
        /// à côté — et de composer les figures entre elles par de simples minimums.
        /// </summary>
        private static Func<Vector2, float> ShapeOf(PowerUpKind kind)
        {
            switch (kind)
            {
                // Un écu : un carré dont le bas est rogné par un grand cercle, ce qui lui donne sa
                // pointe arrondie sans avoir à décrire une seule courbe.
                case PowerUpKind.Vigueur:
                    return p => Intersect(
                        Box(p, new Vector2(0f, 0.05f), new Vector2(0.55f, 0.62f)),
                        Disc(p, new Vector2(0f, 0.62f), 1.18f));

                // Deux chevrons, comme sur une touche d'avance rapide.
                case PowerUpKind.Celerite:
                    return p => Union(Chevron(p, -0.30f), Chevron(p, 0.42f));

                // Une lame en diagonale, avec sa garde en bas.
                case PowerUpKind.Tranchoir:
                    return p => Union(
                        RotatedBox(p, new Vector2(0.12f, 0.12f), new Vector2(0.62f, 0.10f), 45f),
                        RotatedBox(p, new Vector2(-0.34f, -0.34f), new Vector2(0.07f, 0.24f), 45f));

                // La croix du soin.
                case PowerUpKind.Panacee:
                    return p => Union(
                        Box(p, Vector2.zero, new Vector2(0.18f, 0.62f)),
                        Box(p, Vector2.zero, new Vector2(0.62f, 0.18f)));

                // Une onde qui part d'un point.
                case PowerUpKind.Souffle:
                    return p => Union(Ring(p, 0.66f, 0.10f), Disc(p, Vector2.zero, 0.17f));

                // Une flèche vers l'avant.
                default:
                    return p => Union(
                        Box(p, new Vector2(0f, -0.28f), new Vector2(0.15f, 0.45f)),
                        Union(
                            RotatedBox(p, new Vector2(-0.23f, 0.42f), new Vector2(0.33f, 0.12f), 47f),
                            RotatedBox(p, new Vector2(0.23f, 0.42f), new Vector2(0.33f, 0.12f), -47f)));
            }
        }

        private static float Chevron(Vector2 p, float x)
        {
            return Union(
                RotatedBox(p, new Vector2(x - 0.10f, 0.21f), new Vector2(0.33f, 0.11f), -40f),
                RotatedBox(p, new Vector2(x - 0.10f, -0.21f), new Vector2(0.33f, 0.11f), 40f));
        }

        /// <summary>
        /// Peint la figure sur un carré dont les coordonnées vont de -1 à 1.
        ///
        /// Le bord est adouci sur la largeur d'un pixel, calculée à partir de la résolution : sans
        /// cela, une diagonale tracée pixel par pixel se voit crénelée dès qu'elle est affichée à
        /// une autre taille que la sienne — et une icône d'inventaire l'est toujours.
        /// </summary>
        private static Texture2D Render(Func<Vector2, float> shape)
        {
            Texture2D texture = new Texture2D(Resolution, Resolution, TextureFormat.RGBA32, false);
            float pixel = 2f / Resolution;

            for (int y = 0; y < Resolution; y++)
            {
                for (int x = 0; x < Resolution; x++)
                {
                    Vector2 point = new Vector2(
                        (x + 0.5f) * pixel - 1f,
                        (y + 0.5f) * pixel - 1f);

                    float coverage = Mathf.Clamp01(0.5f - shape(point) / pixel);
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, coverage));
                }
            }

            texture.Apply();
            return texture;
        }

        private static float Disc(Vector2 point, Vector2 center, float radius)
        {
            return (point - center).magnitude - radius;
        }

        private static float Ring(Vector2 point, float radius, float thickness)
        {
            return Mathf.Abs(point.magnitude - radius) - thickness;
        }

        private static float Box(Vector2 point, Vector2 center, Vector2 half)
        {
            Vector2 gap = new Vector2(
                Mathf.Abs(point.x - center.x) - half.x,
                Mathf.Abs(point.y - center.y) - half.y);

            return Vector2.Max(gap, Vector2.zero).magnitude + Mathf.Min(Mathf.Max(gap.x, gap.y), 0f);
        }

        /// <summary>
        /// Un rectangle penché. Le point est ramené dans le repère du rectangle plutôt que le
        /// rectangle tourné : une rotation de la figure n'aurait pas de sens, une figure n'étant ici
        /// qu'une fonction qu'on interroge point par point.
        /// </summary>
        private static float RotatedBox(Vector2 point, Vector2 center, Vector2 half, float degrees)
        {
            float angle = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(angle);
            float sin = Mathf.Sin(angle);
            Vector2 delta = point - center;

            return Box(new Vector2(delta.x * cos + delta.y * sin, -delta.x * sin + delta.y * cos), Vector2.zero, half);
        }

        private static float Union(float first, float second)
        {
            return Mathf.Min(first, second);
        }

        private static float Intersect(float first, float second)
        {
            return Mathf.Max(first, second);
        }
    }
}
