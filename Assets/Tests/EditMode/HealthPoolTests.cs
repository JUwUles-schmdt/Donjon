using Donjon.Core.Combat;
using NUnit.Framework;

namespace Donjon.Tests.EditMode
{
    public class HealthPoolTests
    {
        [Test]
        public void UnePoolNeuve_EstAuMaximum()
        {
            HealthPool health = new HealthPool(120f);

            Assert.AreEqual(120f, health.Current);
            Assert.AreEqual(120f, health.Max);
            Assert.IsFalse(health.IsDepleted);
        }

        [Test]
        public void DesDegatsSuperieursALaVieRestante_LaissentLeTotalAZero()
        {
            HealthPool health = new HealthPool(100f);

            float applique = health.TakeDamage(9999f);

            Assert.AreEqual(100f, applique);
            Assert.AreEqual(0f, health.Current);
            Assert.IsTrue(health.IsDepleted);
        }

        [Test]
        public void UnSoinAuDelaDuMaximum_LaisseLaVieAuMaximum()
        {
            HealthPool health = new HealthPool(100f);
            health.TakeDamage(30f);

            float applique = health.Heal(9999f);

            Assert.AreEqual(30f, applique);
            Assert.AreEqual(100f, health.Current);
        }

        [Test]
        public void AugmenterLeMaximum_ConserveLaProportionEtNeSoignePas()
        {
            HealthPool health = new HealthPool(100f);
            health.TakeDamage(50f);

            health.SetMax(200f);

            Assert.AreEqual(200f, health.Max);
            Assert.AreEqual(100f, health.Current);
            Assert.AreEqual(0.5f, health.Ratio);
        }

        [Test]
        public void ReduireLeMaximum_ConserveAussiLaProportion()
        {
            HealthPool health = new HealthPool(200f);
            health.TakeDamage(50f);

            health.SetMax(100f);

            Assert.AreEqual(75f, health.Current);
        }

        [Test]
        public void LEpuisement_NEstAnnonceQuUneFois()
        {
            HealthPool health = new HealthPool(50f);
            int annonces = 0;
            health.Depleted += () => annonces++;

            health.TakeDamage(50f);
            health.TakeDamage(10f);
            health.TakeDamage(10f);

            Assert.AreEqual(1, annonces);
        }

        [Test]
        public void DesDegatsNulsOuNegatifs_NeChangentRien()
        {
            HealthPool health = new HealthPool(100f);
            int variations = 0;
            health.Changed += (current, max) => variations++;

            Assert.AreEqual(0f, health.TakeDamage(0f));
            Assert.AreEqual(0f, health.TakeDamage(-25f));

            Assert.AreEqual(100f, health.Current);
            Assert.AreEqual(0, variations);
        }

        [Test]
        public void Refill_RemetAuMaximum()
        {
            HealthPool health = new HealthPool(100f);
            health.TakeDamage(80f);

            health.Refill();

            Assert.AreEqual(100f, health.Current);
        }

        [Test]
        public void SetToRatio_RemetAUneFractionDuMaximum()
        {
            HealthPool health = new HealthPool(100f);
            health.TakeDamage(100f);

            health.SetToRatio(0.5f);

            Assert.AreEqual(50f, health.Current);
            Assert.IsFalse(health.IsDepleted);
        }
    }
}
