using Donjon.Core.Levels;
using Donjon.Core.Session;
using NUnit.Framework;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Le relevé d'une traversée, celui que le bilan montre au moment de quitter.
    ///
    /// Il compte peu de choses, mais il les compte devant quatre écrans qui doivent lire le même
    /// chiffre : il est inscrit sur le seul chemin que l'hôte et les clients empruntent tous les
    /// deux. Ce que ces épreuves tiennent, c'est qu'il ne compte ni deux fois ni à moitié.
    /// </summary>
    public class SessionTallyTests
    {
        private SessionTally _tally;

        [SetUp]
        public void SetUp()
        {
            _tally = new SessionTally();
        }

        [Test]
        public void UnReleveNeuf_EstVide()
        {
            Assert.That(_tally.IsEmpty, Is.True);
            Assert.That(_tally.LevelsPlayed, Is.EqualTo(0));
            Assert.That(_tally.GoldEarned, Is.EqualTo(0));
        }

        [Test]
        public void UneReussite_CompteEtVerse()
        {
            _tally.Record(LevelOutcome.Reussite, 150);

            Assert.That(_tally.LevelsWon, Is.EqualTo(1));
            Assert.That(_tally.LevelsLost, Is.EqualTo(0));
            Assert.That(_tally.LevelsPlayed, Is.EqualTo(1));
            Assert.That(_tally.GoldEarned, Is.EqualTo(150));
            Assert.That(_tally.IsEmpty, Is.False);
        }

        [Test]
        public void UnEchec_CompteSansRienVerser()
        {
            // Le montant est passé quoi qu'il arrive par la boucle, qui ne trie pas : c'est au
            // relevé de savoir qu'un échec ne rapporte rien. Un appelant qui se tromperait de
            // montant fausserait sinon un bilan que rien ne viendrait corriger.
            _tally.Record(LevelOutcome.Echec, 150);

            Assert.That(_tally.LevelsLost, Is.EqualTo(1));
            Assert.That(_tally.GoldEarned, Is.EqualTo(0));
        }

        [Test]
        public void UneRecompenseNegative_NeRetirePasDOr()
        {
            _tally.Record(LevelOutcome.Reussite, -80);

            Assert.That(_tally.GoldEarned, Is.EqualTo(0), "un bilan ne se creuse pas");
            Assert.That(_tally.LevelsWon, Is.EqualTo(1), "le niveau reste tenu");
        }

        [Test]
        public void LOrSAccumule_SurToutesLesReussites()
        {
            _tally.Record(LevelOutcome.Reussite, 100);
            _tally.Record(LevelOutcome.Echec, 999);
            _tally.Record(LevelOutcome.Reussite, 350);

            Assert.That(_tally.GoldEarned, Is.EqualTo(450));
            Assert.That(_tally.LevelsPlayed, Is.EqualTo(3));
        }

        [Test]
        public void LaMeilleureSerie_RetientSonSommet()
        {
            _tally.Record(LevelOutcome.Reussite, 10);
            _tally.Record(LevelOutcome.Reussite, 10);
            _tally.Record(LevelOutcome.Reussite, 10);
            _tally.Record(LevelOutcome.Echec, 0);
            _tally.Record(LevelOutcome.Reussite, 10);

            Assert.That(_tally.BestStreak, Is.EqualTo(3), "la série rompue reste le sommet");
            Assert.That(_tally.CurrentStreak, Is.EqualTo(1), "celle en cours a repris à un");
        }

        [Test]
        public void UnEchec_RompLaSerieEnCours()
        {
            _tally.Record(LevelOutcome.Reussite, 10);
            _tally.Record(LevelOutcome.Reussite, 10);
            _tally.Record(LevelOutcome.Echec, 0);

            Assert.That(_tally.CurrentStreak, Is.EqualTo(0));
            Assert.That(_tally.BestStreak, Is.EqualTo(2));
        }

        [Test]
        public void UneSerieQuiDepasseLAncienne_LaRemplace()
        {
            _tally.Record(LevelOutcome.Reussite, 10);
            _tally.Record(LevelOutcome.Reussite, 10);
            _tally.Record(LevelOutcome.Echec, 0);
            _tally.Record(LevelOutcome.Reussite, 10);
            _tally.Record(LevelOutcome.Reussite, 10);
            _tally.Record(LevelOutcome.Reussite, 10);

            Assert.That(_tally.BestStreak, Is.EqualTo(3));
        }

        [Test]
        public void ClorreLaPartie_RemetToutAZero()
        {
            // C'est ce que fait EndRun. La boucle survit au retour au menu principal : sans cet
            // effacement, une deuxième traversée s'annoncerait avec les niveaux de la première.
            _tally.Record(LevelOutcome.Reussite, 500);
            _tally.Record(LevelOutcome.Reussite, 500);
            _tally.Reset();

            Assert.That(_tally.IsEmpty, Is.True);
            Assert.That(_tally.GoldEarned, Is.EqualTo(0));
            Assert.That(_tally.BestStreak, Is.EqualTo(0));
            Assert.That(_tally.CurrentStreak, Is.EqualTo(0));
        }

        [Test]
        public void UnAbandon_NeCompteNiReussiteNiEchec()
        {
            // Un niveau qu'on quitte par le menu n'a pas eu lieu : la boucle ne prononce aucune
            // issue, et rien n'est donc inscrit. Le relevé doit rester tel qu'il était.
            _tally.Record(LevelOutcome.Reussite, 100);

            Assert.That(_tally.LevelsPlayed, Is.EqualTo(1), "seul le niveau mené à son terme compte");
        }
    }
}
