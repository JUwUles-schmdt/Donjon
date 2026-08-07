using Donjon.Core.Net;
using NUnit.Framework;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Le hasard de la partie ne tient sa promesse qu'à une condition : la même graine donne
    /// exactement la même succession de tirages, et deux graines différentes n'en donnent pas deux
    /// qui se ressemblent.
    ///
    /// C'est ce qui remplace la réplication du dédale, des vagues et des salles : ce qui est
    /// reproduit à l'identique n'a pas à voyager.
    /// </summary>
    public class SessionRandomTests
    {
        [Test]
        public void Meme_graine_meme_suite_de_tirages()
        {
            SessionRandom left = new SessionRandom(12345);
            SessionRandom right = new SessionRandom(12345);

            for (int i = 0; i < 200; i++)
            {
                Assert.AreEqual(left.Next(97), right.Next(97), $"Tirage entier {i}.");
                Assert.AreEqual(left.NextFloat(), right.NextFloat(), $"Tirage flottant {i}.");
                Assert.AreEqual(left.Range(-5, 5), right.Range(-5, 5), $"Tirage borné {i}.");
            }
        }

        [Test]
        public void Deux_graines_donnent_deux_suites()
        {
            SessionRandom left = new SessionRandom(1);
            SessionRandom right = new SessionRandom(2);

            int differences = 0;

            for (int i = 0; i < 100; i++)
            {
                if (left.Next(1000) != right.Next(1000))
                {
                    differences++;
                }
            }

            Assert.Greater(differences, 80, "Deux parties distinctes doivent tirer autre chose.");
        }

        [Test]
        public void Les_tirages_restent_dans_leurs_bornes()
        {
            SessionRandom random = new SessionRandom(7);

            for (int i = 0; i < 1000; i++)
            {
                int value = random.Next(5);
                Assert.GreaterOrEqual(value, 0);
                Assert.Less(value, 5);

                float unit = random.NextFloat();
                Assert.GreaterOrEqual(unit, 0f);
                Assert.Less(unit, 1f);

                int ranged = random.Range(3, 9);
                Assert.GreaterOrEqual(ranged, 3);
                Assert.Less(ranged, 9);
            }
        }

        /// <summary>
        /// La suite d'un niveau descend de la graine de partie : deux machines qui ont reçu la même
        /// graine et lancé le même niveau au même rang obtiennent la même succession.
        /// </summary>
        [Test]
        public void La_suite_d_un_niveau_est_la_meme_sur_deux_machines()
        {
            SessionRandom.UseSeed(4242);
            SessionRandom.BeginLevel("vault");
            int[] first = Draw(12);

            SessionRandom.UseSeed(4242);
            SessionRandom.BeginLevel("vault");
            int[] second = Draw(12);

            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void Deux_niveaux_de_la_meme_partie_ne_tirent_pas_pareil()
        {
            SessionRandom.UseSeed(4242);
            SessionRandom.BeginLevel("vault");
            int[] vault = Draw(12);

            SessionRandom.UseSeed(4242);
            SessionRandom.BeginLevel("chess");
            int[] chess = Draw(12);

            CollectionAssert.AreNotEqual(vault, chess);
        }

        /// <summary>
        /// Un niveau rejoué ne rejoue pas le même tirage : sans quoi retrouver la chasse aux rats
        /// une seconde fois donnerait deux fois la même vague, aux mêmes places.
        /// </summary>
        [Test]
        public void Un_niveau_rejoue_tire_autre_chose()
        {
            SessionRandom.UseSeed(4242);

            SessionRandom.BeginLevel("hunt");
            int[] first = Draw(12);

            SessionRandom.BeginLevel("hunt");
            int[] second = Draw(12);

            CollectionAssert.AreNotEqual(first, second);
        }

        [Test]
        public void Deux_parties_ne_partagent_pas_la_suite_d_un_niveau()
        {
            SessionRandom.UseSeed(1);
            SessionRandom.BeginLevel("hunt");
            int[] first = Draw(12);

            SessionRandom.UseSeed(2);
            SessionRandom.BeginLevel("hunt");
            int[] second = Draw(12);

            CollectionAssert.AreNotEqual(first, second);
        }

        [Test]
        public void Une_suite_de_niveau_existe_sans_partie_ouverte()
        {
            Assert.IsNotNull(SessionRandom.Level, "Une scène ouverte seule doit pouvoir tirer au sort.");
        }

        private static int[] Draw(int count)
        {
            int[] values = new int[count];

            for (int i = 0; i < count; i++)
            {
                values[i] = SessionRandom.Level.Next(1000);
            }

            return values;
        }
    }
}
