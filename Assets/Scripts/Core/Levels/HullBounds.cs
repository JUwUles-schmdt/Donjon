using UnityEngine;

namespace Donjon.Core.Levels
{
    /// <summary>
    /// La géométrie d'une coque : où elle s'arrête, et de quel côté on en sort.
    ///
    /// Elle vit ici, en logique pure, et non dans le composant du navire. Ce qu'elle calcule est ce
    /// qui empêche deux bateaux de se traverser, et c'était jusqu'ici une distance de centre à
    /// centre — sept unités sur une coque qui en fait vingt de long, c'est-à-dire une chaloupe qui
    /// s'arrête au milieu du pont. Un défaut de cette sorte ne se voit qu'en jouant tant que le
    /// calcul reste enfermé dans un <c>MonoBehaviour</c> ; sorti, il s'éprouve sans ouvrir l'éditeur.
    ///
    /// Une coque est le cube même du navire : ses demi-côtés valent un demi dans son repère, quelle
    /// que soit son échelle, et le rabattement s'y fait donc en trois bornages. Rien n'est demandé à
    /// la physique — ces manœuvres sont jouées au pas de simulation, et une requête de collision y
    /// donnerait un résultat qui dépend de l'ordre des images.
    /// </summary>
    public static class HullBounds
    {
        /// <summary>
        /// Le point de la coque le plus proche d'un point du monde, pris à la ligne de flottaison.
        /// </summary>
        public static Vector3 ClosestPoint(Vector3 center, Quaternion rotation, Vector3 scale, Vector3 world)
        {
            Vector3 local = Conjugate(rotation) * (world - center);

            local.x = Clamp(local.x, Half(scale.x));
            local.y = 0f;
            local.z = Clamp(local.z, Half(scale.z));

            return center + rotation * local;
        }

        /// <summary>
        /// La distance au bordé, au ras de l'eau. Nulle pour qui est dedans — c'est la distance à la
        /// coque, pas une mesure signée : ce qui manœuvre autour n'a jamais à y entrer.
        /// </summary>
        public static float FlatDistance(Vector3 center, Quaternion rotation, Vector3 scale, Vector3 world)
        {
            Vector3 delta = world - ClosestPoint(center, rotation, scale, world);
            delta.y = 0f;
            return delta.magnitude;
        }

        /// <summary>
        /// La direction qui écarte du bordé, au ras de l'eau.
        ///
        /// Elle sert à repousser ce que le navire est venu chercher en virant : une chaloupe rangée
        /// à couple ne recule pas d'elle-même, et une manœuvre de barre suffisait à la faire entrer
        /// dans la coque par le travers.
        ///
        /// Le repli vaut d'être dit. Sur le bordé, ou dedans, il n'y a plus de dehors à lire sur
        /// place : c'est l'écart au centre qui donne le bord par lequel sortir, et à défaut le
        /// travers du navire — un axe quelconque valant mieux qu'un vecteur nul, qui laisserait
        /// l'intrus dans la coque pour toujours.
        /// </summary>
        public static Vector3 Outward(Vector3 center, Quaternion rotation, Vector3 scale, Vector3 world)
        {
            Vector3 outward = world - ClosestPoint(center, rotation, scale, world);
            outward.y = 0f;

            if (outward.sqrMagnitude > 0.0001f)
            {
                return outward.normalized;
            }

            outward = world - center;
            outward.y = 0f;

            return outward.sqrMagnitude > 0.0001f ? outward.normalized : rotation * Vector3.right;
        }

        /// <summary>
        /// La rotation inverse, écrite à la main plutôt que prise à <c>Quaternion.Inverse</c>.
        ///
        /// Ce n'est pas une optimisation : <c>Inverse</c> est un appel au moteur, et un appel au
        /// moteur rend ce fichier injouable hors de l'éditeur — c'est-à-dire intestable, ce qui est
        /// exactement ce que <c>Core/</c> existe pour éviter. Le conjugué donne le même résultat sur
        /// une rotation de <c>Transform</c>, qui est toujours unitaire, et ne demande que quatre
        /// signes.
        /// </summary>
        private static Quaternion Conjugate(Quaternion rotation)
        {
            return new Quaternion(-rotation.x, -rotation.y, -rotation.z, rotation.w);
        }

        /// <summary>
        /// Le demi-côté d'une échelle. Pris en valeur absolue : une échelle négative retourne le
        /// maillage sans rien changer à la place qu'il occupe, et un demi-côté négatif ferait de
        /// tout bornage son contraire.
        /// </summary>
        private static float Half(float scale)
        {
            return Mathf.Abs(scale) * 0.5f;
        }

        private static float Clamp(float value, float half)
        {
            return Mathf.Clamp(value, -half, half);
        }
    }
}
