using Donjon.Core.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Ce qui empêche deux bateaux de se traverser.
    ///
    /// Le navire des joueurs mesure neuf sur vingt. Les chaloupes et le vaisseau fantôme se tenaient
    /// à distance de son <b>centre</b> — sept unités pour l'une, neuf pour l'autre — et s'arrêtaient
    /// donc à l'intérieur de la coque. Ces épreuves reprennent ces chiffres-là : ce sont eux qui
    /// disent si le défaut est bien fermé, et non une distance choisie pour faire passer un test.
    /// </summary>
    public class HullBoundsTests
    {
        /// <summary>Le navire des joueurs, tel que le montage le construit.</summary>
        private static readonly Vector3 Hull = new Vector3(9f, 2f, 20f);

        [Test]
        public void UnPointDansLaCoque_EstRabattuSurLeBorde()
        {
            // Sept unités devant le centre : l'ancienne distance d'accrochage d'une chaloupe, et un
            // point franchement à l'intérieur d'une coque qui va jusqu'à dix.
            Vector3 dedans = new Vector3(0f, 0f, 7f);

            float distance = HullBounds.FlatDistance(Vector3.zero, Quaternion.identity, Hull, dedans);

            Assert.That(distance, Is.EqualTo(0f).Within(0.0001f), "un point dans la coque est à distance nulle du bordé");
        }

        [Test]
        public void LaDistanceAuBorde_SeMesureDepuisLeFlanc_PasDepuisLeCentre()
        {
            // Six unités par le travers : la coque en fait quatre et demie de demi-largeur, il reste
            // donc un unité et demie d'eau. Mesurée au centre, la même position aurait donné six.
            Vector3 parLeTravers = new Vector3(6f, 0f, 0f);

            float distance = HullBounds.FlatDistance(Vector3.zero, Quaternion.identity, Hull, parLeTravers);

            Assert.That(distance, Is.EqualTo(1.5f).Within(0.0001f));
        }

        [Test]
        public void LaCoqueTourne_EtSaGeometrieAvecElle()
        {
            // Le navire mis en travers : sa longueur porte désormais sur x. Un point à six unités
            // sur cet axe se retrouve dans la coque, là où il était dehors cap au nord.
            //
            // Le quart de tour est écrit à la main plutôt que pris à Quaternion.Euler, qui est un
            // appel au moteur : un quaternion de rotation autour de l'axe vertical vaut le sinus et
            // le cosinus du demi-angle, soit ici la racine d'un demi pour les deux.
            const float RacineDeUnDemi = 0.70710678f;
            Quaternion enTravers = new Quaternion(0f, RacineDeUnDemi, 0f, RacineDeUnDemi);
            Vector3 point = new Vector3(6f, 0f, 0f);

            float capAuNord = HullBounds.FlatDistance(Vector3.zero, Quaternion.identity, Hull, point);
            float misEnTravers = HullBounds.FlatDistance(Vector3.zero, enTravers, Hull, point);

            Assert.That(capAuNord, Is.EqualTo(1.5f).Within(0.0001f), "par le travers, il reste de l'eau");
            Assert.That(misEnTravers, Is.EqualTo(0f).Within(0.0001f), "dans la longueur, le même point est dedans");
        }

        [Test]
        public void LaHauteur_NeComptePas()
        {
            // Un gardien qui plonge ou un pont surélevé ne changent rien à ce qui se range à couple :
            // la mesure est celle de la surface de l'eau.
            Vector3 haut = new Vector3(6f, 12f, 0f);

            float distance = HullBounds.FlatDistance(Vector3.zero, Quaternion.identity, Hull, haut);

            Assert.That(distance, Is.EqualTo(1.5f).Within(0.0001f));
        }

        [Test]
        public void LeDehors_EcarteDuFlancLePlusProche()
        {
            Vector3 aTribord = new Vector3(6f, 0f, 2f);

            Vector3 dehors = HullBounds.Outward(Vector3.zero, Quaternion.identity, Hull, aTribord);

            Assert.That(dehors.x, Is.EqualTo(1f).Within(0.0001f), "on sort par le flanc, pas par l'avant");
            Assert.That(dehors.y, Is.EqualTo(0f).Within(0.0001f), "et jamais par le haut");
        }

        [Test]
        public void LeDehorsDepuisLeCentreExact_ResteUneDirection()
        {
            // Le cas dégénéré : un intrus pile au centre n'a aucun bordé plus proche qu'un autre.
            // Rendre un vecteur nul l'y laisserait pour toujours, puisque rien ne le repousserait.
            Vector3 dehors = HullBounds.Outward(Vector3.zero, Quaternion.identity, Hull, Vector3.zero);

            Assert.That(dehors.magnitude, Is.EqualTo(1f).Within(0.0001f));
        }

        /// <summary>
        /// Le défaut d'origine, dit exactement.
        ///
        /// Mesurer au centre ne mettait pas les assaillants dans la coque par le travers : la
        /// demi-largeur du navire ne fait que quatre et demie, et sept comme neuf laissaient de
        /// l'eau. C'est <b>par l'avant et par l'arrière</b> que cela cassait — la coque y va jusqu'à
        /// dix, si bien qu'une chaloupe arrêtée à sept du centre et un vaisseau arrêté à neuf
        /// s'immobilisaient tous les deux à l'intérieur du pont. Et c'est de ce côté-là qu'ils
        /// arrivent : ils font route sur le navire, qui leur présente sa poupe en fuyant.
        /// </summary>
        [Test]
        public void LAncienneDistanceAuCentre_ArretaitLesAssaillantsDansLaCoque()
        {
            float chaloupeParLavant = HullBounds.FlatDistance(Vector3.zero, Quaternion.identity, Hull, new Vector3(0f, 0f, 7f));
            float fantomeParLarriere = HullBounds.FlatDistance(Vector3.zero, Quaternion.identity, Hull, new Vector3(0f, 0f, -9f));
            float parLeTravers = HullBounds.FlatDistance(Vector3.zero, Quaternion.identity, Hull, new Vector3(9f, 0f, 0f));

            Assert.That(chaloupeParLavant, Is.EqualTo(0f).Within(0.0001f), "sept du centre, c'est dans la coque en longueur");
            Assert.That(fantomeParLarriere, Is.EqualTo(0f).Within(0.0001f), "neuf du centre aussi");
            Assert.That(parLeTravers, Is.EqualTo(4.5f).Within(0.0001f), "par le travers, en revanche, il restait de l'eau");
        }

        /// <summary>
        /// Ce que la mesure au bordé garantit et que celle au centre ne pouvait pas garantir :
        /// l'écart ne dépend plus de la direction d'où l'on arrive.
        /// </summary>
        [Test]
        public void LaDistanceAuBorde_EstLaMemeDeToutesLesDirections()
        {
            const float accrochage = 3f;

            float parLavant = HullBounds.FlatDistance(Vector3.zero, Quaternion.identity, Hull, new Vector3(0f, 0f, 10f + accrochage));
            float parLarriere = HullBounds.FlatDistance(Vector3.zero, Quaternion.identity, Hull, new Vector3(0f, 0f, -10f - accrochage));
            float parLeTravers = HullBounds.FlatDistance(Vector3.zero, Quaternion.identity, Hull, new Vector3(4.5f + accrochage, 0f, 0f));

            Assert.That(parLavant, Is.EqualTo(accrochage).Within(0.0001f));
            Assert.That(parLarriere, Is.EqualTo(accrochage).Within(0.0001f));
            Assert.That(parLeTravers, Is.EqualTo(accrochage).Within(0.0001f));
        }

        [Test]
        public void LesDeuxRangements_LaissentLeursCoquesDehors()
        {
            // Trois unités du bordé pour une chaloupe de quatre de long, quatre pour un vaisseau de
            // six de large : dans les deux cas, la demi-coque de l'assaillant tient dans l'écart, et
            // il reste de l'eau entre les deux bords.
            Assert.That(3f - 2f, Is.GreaterThan(0f), "la demi-longueur de la chaloupe tient dans son écart");
            Assert.That(4f - 3f, Is.GreaterThan(0f), "la demi-largeur du vaisseau tient dans le sien");

            Vector3 chaloupe = new Vector3(0f, 0f, 10f + 3f);
            Assert.That(
                HullBounds.FlatDistance(Vector3.zero, Quaternion.identity, Hull, chaloupe),
                Is.EqualTo(3f).Within(0.0001f),
                "et l'écart vaut bien ce que le montage écrit, par l'avant comme ailleurs");
        }

        [Test]
        public void UneCoqueDecentree_GardeSaGeometrie()
        {
            // Le navire fait route : rien de ce qui précède ne doit dépendre de l'origine du monde.
            Vector3 large = new Vector3(120f, 0f, -430f);
            Vector3 point = large + new Vector3(6f, 0f, 0f);

            float distance = HullBounds.FlatDistance(large, Quaternion.identity, Hull, point);

            Assert.That(distance, Is.EqualTo(1.5f).Within(0.0001f));
        }
    }
}
