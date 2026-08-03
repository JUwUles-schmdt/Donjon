using Donjon.Core.Combat;
using Donjon.Core.Economy;
using Donjon.Gameplay.Levels.Alien;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    public class AdaptiveAlienTests
    {
        private GameObject _go;
        private AdaptiveAlien _alien;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Alien");
            _alien = _go.AddComponent<AdaptiveAlien>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void LePremierCoup_PasseSansAucuneResistance()
        {
            float avant = _alien.Health.Current;

            Frapper(50f);

            Assert.AreEqual(avant - 50f, _alien.Health.Current, 0.01f);
        }

        [Test]
        public void MartelerAvecUnSeulType_DevientDeMoinsEnMoinsEfficace()
        {
            float avantPremier = _alien.Health.Current;
            Frapper(50f);
            float premierCoup = avantPremier - _alien.Health.Current;

            for (int i = 0; i < 4; i++)
            {
                Frapper(50f);
            }

            float avantDernier = _alien.Health.Current;
            Frapper(50f);
            float dernierCoup = avantDernier - _alien.Health.Current;

            Assert.Less(dernierCoup, premierCoup);
        }

        [Test]
        public void LaResistance_MonteAvecLesCoupsEncaisses()
        {
            Assert.AreEqual(0f, _alien.GetResistance(WeaponType.Epee));

            Frapper(10f);
            float apresUnCoup = _alien.GetResistance(WeaponType.Epee);

            Frapper(10f);

            Assert.Greater(apresUnCoup, 0f);
            Assert.Greater(_alien.GetResistance(WeaponType.Epee), apresUnCoup);
        }

        [Test]
        public void LaResistance_NeDepassePasSonPlafond()
        {
            for (int i = 0; i < 200; i++)
            {
                Frapper(1f);
            }

            Assert.LessOrEqual(_alien.GetResistance(WeaponType.Epee), 0.95f);
        }

        [Test]
        public void UnAlienAbattu_EstAnnonceUneSeuleFois()
        {
            int annonces = 0;
            _alien.Defeated += _ => annonces++;

            Frapper(10000f);
            Frapper(10000f);

            Assert.AreEqual(1, annonces);
            Assert.IsFalse(_alien.IsAlive);
        }

        private void Frapper(float degats)
        {
            // Sans auteur identifiable, le coup est attribué à l'épée : c'est le comportement
            // par défaut, et il suffit à observer l'adaptation.
            _alien.TakeDamage(new DamageInfo(degats, null, true));
        }
    }
}
