using System;
using System.Collections.Generic;
using Donjon.Core.Net;

namespace Donjon.Core.Levels
{
    /// <summary>
    /// Le tracé d'une traversée : où se trouve l'arrivée, et où sont semées les chaloupes.
    ///
    /// <b>Tiré une fois, en un seul appel, et rendu tout entier.</b> C'est la précaution qui compte :
    /// deux machines qui tireraient les mêmes valeurs dans un ordre différent obtiendraient deux
    /// mers différentes, et le niveau deviendrait infinissable pour l'une d'elles. En n'offrant
    /// qu'un point d'entrée, l'ordre des tirages n'est écrit qu'ici, et il est le même partout.
    ///
    /// <b>Le tracé se reproduit, il ne se transmet pas.</b> L'hôte tire une graine et l'envoie ;
    /// chacun rebâtit la même mer à partir des quatre octets. C'est la règle du dédale alien, pour
    /// la même raison — et le dépôt a déjà payé de la contourner : un client qui tire lui-même,
    /// avant que la graine de la partie lui soit parvenue, joue seul sur une autre carte.
    ///
    /// <b>Sans dépendance au moteur</b>, et ce n'est pas de la coquetterie : la partie qu'on veut
    /// pouvoir éprouver est justement celle-là, et une logique qui ne connaît pas
    /// <c>UnityEngine</c> s'exécute hors de l'éditeur, donc se vérifie vraiment.
    /// </summary>
    public sealed class PirateRoute
    {
        private PirateRoute(RoutePoint finish, IReadOnlyList<RoutePoint> skiffs)
        {
            Finish = finish;
            Skiffs = skiffs;
        }

        /// <summary>Où se gagne la traversée.</summary>
        public RoutePoint Finish { get; }

        /// <summary>Où sont semées les chaloupes, de la plus lointaine à la plus proche de l'arrivée.</summary>
        public IReadOnlyList<RoutePoint> Skiffs { get; }

        /// <summary>
        /// Tire un tracé. La graine est reçue et jamais tirée ici : voir la note de la classe.
        /// </summary>
        public static PirateRoute Draw(int seed, PirateRouteSettings settings)
        {
            SessionRandom random = new SessionRandom(seed);

            // L'arrivée d'abord, parce que tout le reste s'y rapporte. Jamais en deçà d'une bonne
            // part de la route : une arrivée tirée trop près ferait des traversées qui se gagnent
            // en droite ligne, et la brume comme les abordages n'auraient plus le temps de peser.
            float along = Lerp(settings.MinAlong, 1f, random.NextFloat());
            float side = (random.NextFloat() * 2f - 1f) * settings.FinishSpread;

            RoutePoint finish = new RoutePoint(side, settings.RouteLength * along);

            RoutePoint[] skiffs = new RoutePoint[Math.Max(0, settings.SkiffCount)];

            for (int i = 0; i < skiffs.Length; i++)
            {
                // Le biais est tout l'intérêt : une puissance inférieure à un pousse le tirage vers
                // le haut, donc les chaloupes vers l'arrivée. La mer se peuple à mesure qu'on
                // approche, et cette densité devient elle-même un renseignement — celui qu'on lit
                // sans avoir à délivrer personne, et qui confirme ce qu'un prisonnier a dit.
                float t = MathF.Pow(random.NextFloat(), 1f / Math.Max(1f, settings.Crowding));

                float z = Lerp(settings.NearestSkiff, finish.Z, t);
                float x = Lerp(0f, finish.X, t) + (random.NextFloat() * 2f - 1f) * settings.LateralSpread;

                skiffs[i] = new RoutePoint(x, z);
            }

            Array.Sort(skiffs, (a, b) => a.Z.CompareTo(b.Z));
            return new PirateRoute(finish, skiffs);
        }

        private static float Lerp(float from, float to, float amount) => from + ((to - from) * amount);
    }
}
