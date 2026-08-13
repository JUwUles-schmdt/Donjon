namespace Donjon.Core.Levels
{
    /// <summary>
    /// Les mesures d'une traversée. Séparées du tirage pour que celui-ci reste une fonction de sa
    /// graine et de rien d'autre — c'est ce qui le rend éprouvable.
    /// </summary>
    public readonly struct PirateRouteSettings
    {
        public PirateRouteSettings(
            float routeLength,
            float minAlong,
            float finishSpread,
            int skiffCount,
            float nearestSkiff,
            float lateralSpread,
            float crowding)
        {
            RouteLength = routeLength;
            MinAlong = minAlong;
            FinishSpread = finishSpread;
            SkiffCount = skiffCount;
            NearestSkiff = nearestSkiff;
            LateralSpread = lateralSpread;
            Crowding = crowding;
        }

        /// <summary>La longueur de la mer, du départ au fond de carte.</summary>
        public float RouteLength { get; }

        /// <summary>La part de route en deçà de laquelle l'arrivée ne se tire jamais.</summary>
        public float MinAlong { get; }

        /// <summary>De combien l'arrivée peut s'écarter du milieu, de part et d'autre.</summary>
        public float FinishSpread { get; }

        /// <summary>Combien de chaloupes la mer porte.</summary>
        public int SkiffCount { get; }

        /// <summary>La distance en deçà de laquelle aucune chaloupe ne se sème : on ne saute pas
        /// sur une équipe qui vient de larguer les amarres.</summary>
        public float NearestSkiff { get; }

        /// <summary>De combien une chaloupe s'écarte de la ligne de route.</summary>
        public float LateralSpread { get; }

        /// <summary>
        /// À quel point les chaloupes se massent près de l'arrivée. Un vaut « réparties
        /// également » ; au-delà, la mer se peuple à mesure qu'on approche.
        /// </summary>
        public float Crowding { get; }

        /// <summary>Les mesures de la traversée telle qu'elle est montée aujourd'hui.</summary>
        public static PirateRouteSettings Default => new PirateRouteSettings(
            routeLength: 900f,
            minAlong: 0.65f,
            finishSpread: 120f,
            skiffCount: 6,
            nearestSkiff: 140f,
            lateralSpread: 45f,
            crowding: 2.2f);
    }
}
