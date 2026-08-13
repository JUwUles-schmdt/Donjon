namespace Donjon.Core.Levels
{
    /// <summary>
    /// Un point de la mer : un écart latéral et une distance parcourue.
    ///
    /// Deux flottants plutôt qu'un <c>Vector3</c>, et c'est délibéré. La hauteur ne veut rien dire
    /// sur une mer — tout y flotte à la même altitude, que le montage décide. Et surtout, un type à
    /// nous n'attache pas cette logique au moteur : c'est ce qui permet de l'exécuter hors de
    /// l'éditeur, donc de l'éprouver au lieu de la relire.
    /// </summary>
    public readonly struct RoutePoint
    {
        public RoutePoint(float x, float z)
        {
            X = x;
            Z = z;
        }

        /// <summary>L'écart au milieu de la route. Négatif à bâbord.</summary>
        public float X { get; }

        /// <summary>La distance depuis le point de départ.</summary>
        public float Z { get; }

        public override string ToString() => $"({X:F1} ; {Z:F1})";
    }
}
