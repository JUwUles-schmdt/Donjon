using Donjon.Core.Ai;
using NUnit.Framework;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Le moral d'une créature : quand elle rompt, quand elle revient, et quand elle ne part plus.
    ///
    /// Ces règles se lisent ici parce qu'elles ne se lisent nulle part ailleurs. Une fuite mal
    /// réglée ne se voit pas dans l'éditeur : elle donne une créature qui fait l'aller-retour au
    /// bord du champ de vision, ou qu'on ne rattrape jamais, et il faut jouer plusieurs minutes
    /// pour s'en apercevoir — et deux fois plus pour savoir lequel des quatre chiffres était en
    /// cause.
    /// </summary>
    public class MoraleTests
    {
        /// <summary>Le pas de simulation des tests : dix par seconde, de quoi lire les délais.</summary>
        private const float Pas = 0.1f;

        [Test]
        public void EnPleineForme_ElleNeRompJamais()
        {
            Morale morale = Ordinaire();

            for (int i = 0; i < 200; i++)
            {
                Assert.IsFalse(morale.Step(Pas, 1f));
            }
        }

        [Test]
        public void SousLeSeuil_ElleRompt()
        {
            Morale morale = Ordinaire();

            Assert.IsTrue(morale.Step(Pas, 0.1f));
            Assert.IsTrue(morale.IsFleeing);
        }

        /// <summary>
        /// Au seuil exact, elle rompt : le seuil est celui à partir duquel on cède, pas celui
        /// au-delà duquel on tient encore.
        /// </summary>
        [Test]
        public void AuSeuilExact_ElleRompt()
        {
            Morale morale = new Morale(0.3f, 2f, 4f, 2);

            Assert.IsTrue(morale.Step(Pas, 0.3f));
        }

        /// <summary>
        /// Une créature dont les points de vie viennent de tomber à zéro ne fuit pas : elle est
        /// déjà partie. Le cas se présente vraiment — l'image où sa vie atteint zéro et où sa chute
        /// n'a pas encore été jouée.
        /// </summary>
        [Test]
        public void AbattueDansLeMemePas_ElleNeRompPas()
        {
            Morale morale = Ordinaire();

            Assert.IsFalse(morale.Step(Pas, 0f));
            Assert.IsFalse(morale.IsFleeing);
        }

        [Test]
        public void LaFuite_DureLeTempsConvenuPuisSArrete()
        {
            Morale morale = new Morale(0.3f, 2f, 4f, 2);
            morale.Step(Pas, 0.1f);

            Avancer(morale, 1.5f, 0.1f);
            Assert.IsTrue(morale.IsFleeing, "elle revient avant la fin de son délai");

            Avancer(morale, 1f, 0.1f);
            Assert.IsFalse(morale.IsFleeing, "elle ne revient jamais");
        }

        /// <summary>
        /// La règle qui empêche l'aller-retour. Rien ne soigne un ennemi dans ce jeu : revenue,
        /// elle est toujours sous son seuil, et sans ce délai elle repartirait au pas suivant —
        /// indéfiniment, à la lisière du champ de vision.
        /// </summary>
        [Test]
        public void RevenueSousLeSeuil_ElleNeRepartPasAussitot()
        {
            Morale morale = new Morale(0.3f, 2f, 4f, 3);
            morale.Step(Pas, 0.1f);
            Avancer(morale, 2.5f, 0.1f);

            Assert.IsFalse(morale.IsFleeing);

            // Trois secondes de plus, toujours à bout, et elle tient : son délai de regroupement
            // en dure quatre.
            Avancer(morale, 3f, 0.1f);
            Assert.IsFalse(morale.IsFleeing);
        }

        [Test]
        public void UneFoisLeDelaiPasse_ElleRepart()
        {
            Morale morale = new Morale(0.3f, 2f, 4f, 3);
            morale.Step(Pas, 0.1f);
            Avancer(morale, 2.5f, 0.1f);

            // Le délai de regroupement court depuis son retour, pas depuis son départ.
            Avancer(morale, 3.6f, 0.1f);

            Assert.IsTrue(morale.IsFleeing);
        }

        /// <summary>
        /// La règle qui empêche de gagner un combat en attendant : la dernière fois, elle reste.
        /// Sans elle, il suffirait de maintenir une créature sous son seuil pour la voir courir
        /// jusqu'à la fin du niveau sans jamais avoir à l'abattre.
        /// </summary>
        [Test]
        public void SesRupturesEpuisees_ElleResteEtSeBat()
        {
            Morale morale = new Morale(0.3f, 1f, 1f, 2);

            // Première rupture, puis retour.
            Assert.IsTrue(morale.Step(Pas, 0.1f));
            Avancer(morale, 1.2f, 0.1f);
            Assert.IsFalse(morale.IsFleeing);
            Assert.AreEqual(1, morale.BreaksLeft);

            // Seconde, dès que le délai de regroupement est passé, puis retour.
            Avancer(morale, 1f, 0.1f);
            Assert.IsTrue(morale.IsFleeing);
            Avancer(morale, 1f, 0.1f);
            Assert.IsFalse(morale.IsFleeing);
            Assert.AreEqual(0, morale.BreaksLeft);

            // Trente secondes sous le seuil, et elle ne bouge plus de là.
            Avancer(morale, 30f, 0.1f);
            Assert.IsFalse(morale.IsFleeing);
        }

        /// <summary>
        /// Le rappel forcé — une créature acculée, ou déjà assez loin. Il vaut la fin d'une fuite,
        /// délai de regroupement compris : sans cela, une bête coincée dans un cul-de-sac
        /// repartirait fuir au pas suivant, contre le même mur.
        /// </summary>
        [Test]
        public void RappelForce_TermineLaFuiteEtOuvreLeDelaiDeRegroupement()
        {
            Morale morale = new Morale(0.3f, 10f, 4f, 3);
            morale.Step(Pas, 0.1f);

            morale.Rally();

            Assert.IsFalse(morale.IsFleeing);

            Avancer(morale, 3f, 0.1f);
            Assert.IsFalse(morale.IsFleeing, "elle repart avant d'avoir tenu son délai");

            Avancer(morale, 2f, 0.1f);
            Assert.IsTrue(morale.IsFleeing);
        }

        [Test]
        public void UnRappelSansFuiteEnCours_NeConsommeRien()
        {
            Morale morale = new Morale(0.3f, 2f, 4f, 2);

            morale.Rally();
            morale.Rally();

            Assert.AreEqual(2, morale.BreaksLeft);
            Assert.IsTrue(morale.Step(Pas, 0.1f));
        }

        /// <summary>Une créature qui ne s'autorise aucune rupture se bat comme avant ce chantier.</summary>
        [Test]
        public void SansAucuneRuptureAutorisee_ElleNeFuitJamais()
        {
            Morale morale = new Morale(0.5f, 3f, 3f, 0);

            Avancer(morale, 10f, 0.05f);

            Assert.IsFalse(morale.IsFleeing);
        }

        /// <summary>Un pas nul ou négatif n'avance pas le temps et ne casse rien.</summary>
        [Test]
        public void UnPasNegatif_NeRemonteJamaisLeTemps()
        {
            Morale morale = new Morale(0.3f, 1f, 1f, 1);
            morale.Step(0.5f, 0.1f);

            morale.Step(-100f, 0.1f);

            Assert.IsTrue(morale.IsFleeing);
        }

        /// <summary>Rompt sous trente pour cent, fuit deux secondes, en tient six, et deux fois.</summary>
        private static Morale Ordinaire()
        {
            return new Morale(0.3f, 2f, 6f, 2);
        }

        /// <summary>Joue une durée, pas de simulation après pas de simulation, sans jamais soigner.</summary>
        private static void Avancer(Morale morale, float seconds, float healthFraction)
        {
            int steps = (int)(seconds / Pas);

            for (int i = 0; i < steps; i++)
            {
                morale.Step(Pas, healthFraction);
            }
        }
    }
}
