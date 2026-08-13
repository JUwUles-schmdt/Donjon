using System;
using Donjon.Core.Levels;
using NUnit.Framework;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Le tracé d'une traversée. Ces tests portent tous sur la même question — deux machines
    /// voient-elles la même mer ? — parce que c'est la seule dont la réponse rende le niveau
    /// injouable si elle est non.
    /// </summary>
    public class PirateRouteTests
    {
        private static PirateRouteSettings Mesures => PirateRouteSettings.Default;

        [Test]
        public void UneGraine_DonneLaMemeMerDesDeuxCotes()
        {
            // La règle de tout le niveau : le tracé se reproduit, il ne se transmet pas. L'hôte et
            // le client tirent chacun de leur côté, à partir des quatre octets de la graine.
            PirateRoute hote = PirateRoute.Draw(4242, Mesures);
            PirateRoute client = PirateRoute.Draw(4242, Mesures);

            Assert.AreEqual(hote.Finish.X, client.Finish.X);
            Assert.AreEqual(hote.Finish.Z, client.Finish.Z);
            Assert.AreEqual(hote.Skiffs.Count, client.Skiffs.Count);

            for (int i = 0; i < hote.Skiffs.Count; i++)
            {
                Assert.AreEqual(hote.Skiffs[i].X, client.Skiffs[i].X, $"chaloupe {i}, écart latéral");
                Assert.AreEqual(hote.Skiffs[i].Z, client.Skiffs[i].Z, $"chaloupe {i}, distance");
            }
        }

        [Test]
        public void DeuxGraines_DonnentDeuxMers()
        {
            PirateRoute une = PirateRoute.Draw(11, Mesures);
            PirateRoute autre = PirateRoute.Draw(12, Mesures);

            Assert.IsTrue(
                une.Finish.X != autre.Finish.X || une.Finish.Z != autre.Finish.Z,
                "deux parties de suite poseraient l'arrivée au même endroit");
        }

        [Test]
        public void LArrivee_ResteUneTraversee()
        {
            // Une arrivée tirée trop près se gagnerait en droite ligne, et ni la brume ni les
            // abordages n'auraient le temps de peser.
            float minimum = Mesures.RouteLength * Mesures.MinAlong;

            for (int graine = 0; graine < 500; graine++)
            {
                PirateRoute route = PirateRoute.Draw(graine, Mesures);

                Assert.GreaterOrEqual(route.Finish.Z, minimum - 0.01f, $"graine {graine}");
                Assert.LessOrEqual(route.Finish.Z, Mesures.RouteLength + 0.01f, $"graine {graine}");
                Assert.LessOrEqual(Math.Abs(route.Finish.X), Mesures.FinishSpread + 0.01f, $"graine {graine}");
            }
        }

        [Test]
        public void LesChaloupes_SeMassentVersLArrivee()
        {
            // C'est ce qui fait de la densité un renseignement : la mer se peuple à mesure qu'on
            // approche, et cela confirme sans mot ce qu'un prisonnier délivré a dit.
            int pres = 0;
            int loin = 0;

            for (int graine = 0; graine < 500; graine++)
            {
                PirateRoute route = PirateRoute.Draw(graine, Mesures);

                foreach (RoutePoint chaloupe in route.Skiffs)
                {
                    float part = (chaloupe.Z - Mesures.NearestSkiff) / (route.Finish.Z - Mesures.NearestSkiff);

                    if (part < 0.5f)
                    {
                        loin++;
                    }
                    else
                    {
                        pres++;
                    }
                }
            }

            Assert.Greater(pres, loin * 2, $"{pres} près contre {loin} loin — le massement ne se voit pas");
        }

        [Test]
        public void AucuneChaloupe_NeTombeSurLeDepartNiApresLArrivee()
        {
            for (int graine = 0; graine < 500; graine++)
            {
                PirateRoute route = PirateRoute.Draw(graine, Mesures);

                foreach (RoutePoint chaloupe in route.Skiffs)
                {
                    // On ne saute pas sur une équipe qui vient de larguer les amarres.
                    Assert.GreaterOrEqual(chaloupe.Z, Mesures.NearestSkiff - 0.01f, $"graine {graine}");
                    Assert.LessOrEqual(chaloupe.Z, route.Finish.Z + 0.01f, $"graine {graine}");
                }
            }
        }

        [Test]
        public void LesChaloupes_SontRenduesDeLaPlusLointaineALaPlusProche()
        {
            for (int graine = 0; graine < 200; graine++)
            {
                PirateRoute route = PirateRoute.Draw(graine, Mesures);

                for (int i = 1; i < route.Skiffs.Count; i++)
                {
                    Assert.GreaterOrEqual(route.Skiffs[i].Z, route.Skiffs[i - 1].Z, $"graine {graine}");
                }
            }
        }

        [Test]
        public void UnCompteDeChaloupesNul_NEstPasUneErreur()
        {
            PirateRouteSettings vide = new PirateRouteSettings(900f, 0.65f, 120f, 0, 140f, 45f, 2.2f);

            PirateRoute route = PirateRoute.Draw(7, vide);

            Assert.AreEqual(0, route.Skiffs.Count);
        }
    }
}
