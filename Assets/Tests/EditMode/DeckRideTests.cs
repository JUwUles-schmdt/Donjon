using Donjon.Core.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Ce qu'un plancher mobile fait à ceux qui se trouvent dessus, et à ceux qu'il rattrape.
    ///
    /// Ces épreuves reprennent les chiffres du montage, et non des chiffres choisis pour passer : le
    /// navire fait neuf sur deux sur vingt, son pont est un volume d'un demi-côté centré une unité
    /// locale au-dessus, la charrette fait six sur un et demi sur dix. C'est à ces dimensions-là que
    /// le défaut se produit, et c'est donc sur elles qu'il faut l'éprouver.
    ///
    /// Le défaut en question a coûté trois corrections successives sans jamais être mesuré ailleurs
    /// que sur l'écran de celui qui le testait — deux d'entre elles ont été annoncées comme faites
    /// alors qu'elles ne réglaient rien.
    /// </summary>
    public class DeckRideTests
    {
        /// <summary>Le navire des joueurs, tel que le montage le construit.</summary>
        private static readonly Vector3 Hull = new Vector3(9f, 2f, 20f);

        /// <summary>La charrette du convoi, qui porte le même composant de pont.</summary>
        private static readonly Vector3 Cart = new Vector3(6f, 1.5f, 10f);

        /// <summary>Le volume du pont, en coordonnées locales du navire.</summary>
        private static readonly Vector3 DeckCenter = new Vector3(0f, 1f, 0f);

        private static readonly Vector3 DeckSize = new Vector3(1f, 1.5f, 1f);

        /// <summary>Le corps d'un joueur : un rayon d'un demi, deux mètres de haut.</summary>
        private const float BodyRadius = 0.5f;

        private const float BodyHalfHeight = 1f;

        /// <summary>
        /// La hauteur du centre du navire dans la scène. Le pont affleure à une unité et demie,
        /// c'est-à-dire au sommet de la coque.
        /// </summary>
        private const float ShipY = 0.5f;

        // ----- Qui se tient à bord -----

        [Test]
        public void UnJoueurDeboutSurLePont_EstAbord()
        {
            // Là où l'équipe apparaît : quatre unités en arrière du centre, le corps posé sur un pont
            // qui affleure à un et demi.
            Vector3 surLePont = new Vector3(0f, 2.5f, -4f);

            bool abord = DeckRide.Contains(
                new Vector3(0f, ShipY, 0f), Quaternion.identity, Hull, DeckCenter, DeckSize, surLePont);

            Assert.That(abord, Is.True);
        }

        [Test]
        public void UnJoueurAuDelaDeLEtrave_NEstPasAbord()
        {
            // Douze unités devant le centre : la coque n'en fait que dix de demi-longueur.
            Vector3 devant = new Vector3(0f, 2.5f, 12f);

            bool abord = DeckRide.Contains(
                new Vector3(0f, ShipY, 0f), Quaternion.identity, Hull, DeckCenter, DeckSize, devant);

            Assert.That(abord, Is.False);
        }

        [Test]
        public void LeVolumeDuPont_TourneAvecLeNavire()
        {
            // Neuf unités par le travers : hors du pont tant que le navire regarde le nord — sa
            // demi-largeur est de quatre et demie — et dessus dès qu'il a viré d'un quart de tour,
            // sa demi-longueur étant de dix. C'est la différence entre un volume porté par le navire
            // et une boîte alignée sur le monde.
            Vector3 parLeTravers = new Vector3(9f, 2.5f, 0f);
            Vector3 position = new Vector3(0f, ShipY, 0f);

            Assert.That(
                DeckRide.Contains(position, Quaternion.identity, Hull, DeckCenter, DeckSize, parLeTravers),
                Is.False,
                "cap au nord, ce point est à neuf unités par le travers, donc à l'eau");

            Assert.That(
                DeckRide.Contains(position, Quaternion.Euler(0f, 90f, 0f), Hull, DeckCenter, DeckSize, parLeTravers),
                Is.True,
                "le navire ayant viré, le même point est sur sa longueur, donc à bord");
        }

        [Test]
        public void UnJoueurQuiSaute_QuitteLeVolumeDuPont()
        {
            // Le volume monte à trois quarts d'unité locale au-dessus de son centre, soit une unité
            // et demie en hauteur réelle : quatre unités du monde. Un sauteur passe par-dessus.
            Vector3 enLAir = new Vector3(0f, 5f, -4f);

            bool abord = DeckRide.Contains(
                new Vector3(0f, ShipY, 0f), Quaternion.identity, Hull, DeckCenter, DeckSize, enLAir);

            Assert.That(abord, Is.False);
        }

        // ----- Où le pont les emmène -----

        [Test]
        public void UnPassagerImmobile_SuitLaRouteDuNavire()
        {
            Vector3 surLePont = new Vector3(0f, 2.5f, -4f);

            Vector3 emmene = DeckRide.Carry(
                Vector3.zero,
                Quaternion.identity,
                new Vector3(0f, 0f, 3f),
                Quaternion.identity,
                surLePont);

            Assert.That(emmene, Is.EqualTo(new Vector3(0f, 2.5f, -1f)).Using(Approx));
        }

        [Test]
        public void UnPassagerImmobile_DecritLArcDuVirage()
        {
            // C'est ce qu'une vitesse ne savait pas dire, et c'est pour cela que le transport se
            // dit maintenant en déplacement : le navire pivote sur place d'un quart de tour, et un
            // joueur planté à quatre unités en arrière doit se retrouver à quatre unités par le
            // travers. Emmené à la seule vitesse, il serait resté sur place pendant que le pont
            // tournait sous lui, jusqu'à sortir par le bordé.
            Vector3 surLePont = new Vector3(0f, 2.5f, -4f);

            Vector3 emmene = DeckRide.Carry(
                Vector3.zero,
                Quaternion.identity,
                Vector3.zero,
                Quaternion.Euler(0f, 90f, 0f),
                surLePont);

            Assert.That(emmene, Is.EqualTo(new Vector3(-4f, 2.5f, 0f)).Using(Approx));
        }

        [Test]
        public void UnNavireImmobile_NEmmenePersonneNullePart()
        {
            Vector3 surLePont = new Vector3(1f, 2.5f, -4f);

            Vector3 emmene = DeckRide.Carry(
                new Vector3(0f, ShipY, 0f),
                Quaternion.Euler(0f, 33f, 0f),
                new Vector3(0f, ShipY, 0f),
                Quaternion.Euler(0f, 33f, 0f),
                surLePont);

            Assert.That(emmene, Is.EqualTo(surLePont).Using(Approx));
        }

        // ----- Qui se fait pousser -----

        [Test]
        public void UnJoueurRattrapeParLEtrave_EstPousseDevant()
        {
            // Presque au ras de l'étrave, les pieds au sol : la coque va jusqu'à dix, il est à neuf
            // huit dixièmes. Sans poussée, le pas suivant du navire l'avale.
            Vector3 devant = new Vector3(0f, 1f, 9.8f);

            bool pousse = DeckRide.TryPushOut(
                new Vector3(0f, ShipY, 0f), Quaternion.identity, Hull, devant, BodyRadius, BodyHalfHeight,
                out Vector3 sorti);

            Assert.That(pousse, Is.True);
            Assert.That(sorti.z, Is.EqualTo(10.5f).Within(0.0001f), "au ras du bordé, rayon du corps compris");
            Assert.That(sorti.x, Is.EqualTo(0f).Within(0.0001f), "poussé devant, pas de côté");
        }

        [Test]
        public void UnJoueurPrisParLeTravers_EstPousseDeCote()
        {
            Vector3 surLeFlanc = new Vector3(4.2f, 1f, 0f);

            bool pousse = DeckRide.TryPushOut(
                new Vector3(0f, ShipY, 0f), Quaternion.identity, Hull, surLeFlanc, BodyRadius, BodyHalfHeight,
                out Vector3 sorti);

            Assert.That(pousse, Is.True);
            Assert.That(sorti.x, Is.EqualTo(5f).Within(0.0001f));
            Assert.That(sorti.z, Is.EqualTo(0f).Within(0.0001f), "poussé par le bord le plus proche");
        }

        [Test]
        public void UnJoueurEnfermeDansLaCoque_EnRessort()
        {
            // Le cas qu'on cherche à fermer : quelqu'un que le navire a déjà avalé. Il est plus près
            // du flanc que de l'étrave, il sort donc par le flanc.
            Vector3 dedans = new Vector3(1f, 1f, 4f);

            bool pousse = DeckRide.TryPushOut(
                new Vector3(0f, ShipY, 0f), Quaternion.identity, Hull, dedans, BodyRadius, BodyHalfHeight,
                out Vector3 sorti);

            Assert.That(pousse, Is.True);
            Assert.That(sorti.x, Is.EqualTo(5f).Within(0.0001f));
        }

        [Test]
        public void UnJoueurDeboutSurLePont_NEstPasPousse()
        {
            // La contrepartie indispensable : le passager affleure le sommet de la coque, et une
            // poussée l'éjecterait du bateau qu'il est censé prendre.
            Vector3 surLePont = new Vector3(0f, 2.5f, -4f);

            bool pousse = DeckRide.TryPushOut(
                new Vector3(0f, ShipY, 0f), Quaternion.identity, Hull, surLePont, BodyRadius, BodyHalfHeight,
                out _);

            Assert.That(pousse, Is.False);
        }

        [Test]
        public void UnJoueurAuLarge_NEstPasPousse()
        {
            Vector3 auLarge = new Vector3(0f, 1f, 14f);

            bool pousse = DeckRide.TryPushOut(
                new Vector3(0f, ShipY, 0f), Quaternion.identity, Hull, auLarge, BodyRadius, BodyHalfHeight,
                out _);

            Assert.That(pousse, Is.False);
        }

        [Test]
        public void LaPousseeTourne_AvecLaCoque()
        {
            // Le navire ayant viré d'un quart de tour, ce qui était devant est par le travers : le
            // même point doit sortir par un autre bord, et dans une autre direction.
            Vector3 devant = new Vector3(0f, 1f, 4.2f);

            bool pousse = DeckRide.TryPushOut(
                new Vector3(0f, ShipY, 0f), Quaternion.Euler(0f, 90f, 0f), Hull, devant, BodyRadius, BodyHalfHeight,
                out Vector3 sorti);

            Assert.That(pousse, Is.True);
            Assert.That(sorti.z, Is.EqualTo(5f).Within(0.0001f), "poussé par le flanc, qui regarde maintenant le nord");
        }

        [Test]
        public void LaCharretteDuConvoi_PousseAussi()
        {
            // Le convoi porte le même composant, et l'attelage est plus bas et plus court : le
            // défaut y est le même, et le calcul doit y répondre sans réglage particulier.
            Vector3 devant = new Vector3(0f, 1f, 4.8f);

            bool pousse = DeckRide.TryPushOut(
                new Vector3(0f, 0.5f, 0f), Quaternion.identity, Cart, devant, BodyRadius, BodyHalfHeight,
                out Vector3 sorti);

            Assert.That(pousse, Is.True);
            Assert.That(sorti.z, Is.EqualTo(5.5f).Within(0.0001f));
        }

        /// <summary>Comparaison de positions au dix-millième, la trigonométrie n'étant pas exacte.</summary>
        private static readonly System.Collections.Generic.IEqualityComparer<Vector3> Approx =
            new VectorComparer(0.0001f);

        private class VectorComparer : System.Collections.Generic.IEqualityComparer<Vector3>
        {
            private readonly float _tolerance;

            public VectorComparer(float tolerance)
            {
                _tolerance = tolerance;
            }

            public bool Equals(Vector3 left, Vector3 right)
            {
                return Mathf.Abs(left.x - right.x) <= _tolerance
                       && Mathf.Abs(left.y - right.y) <= _tolerance
                       && Mathf.Abs(left.z - right.z) <= _tolerance;
            }

            public int GetHashCode(Vector3 value)
            {
                return value.GetHashCode();
            }
        }
    }
}
