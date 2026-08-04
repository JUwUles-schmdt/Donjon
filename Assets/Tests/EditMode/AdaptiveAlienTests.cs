using Donjon.Core.Combat;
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
            Assert.AreEqual(0f, _alien.GetResistance(DamageType.Tranchant));

            Frapper(10f);
            float apresUnCoup = _alien.GetResistance(DamageType.Tranchant);

            Frapper(10f);

            Assert.Greater(apresUnCoup, 0f);
            Assert.Greater(_alien.GetResistance(DamageType.Tranchant), apresUnCoup);
        }

        [Test]
        public void LaResistance_NeDepassePasSonPlafond()
        {
            // Largement de quoi saturer l'adaptation, quel que soit le pas configuré.
            for (int i = 0; i < 500; i++)
            {
                Frapper(1f);
            }

            Assert.AreEqual(_alien.MaxResistance, _alien.GetResistance(DamageType.Tranchant), 0.001f);
        }

        /// <summary>
        /// La règle du niveau tient dans ce test : s'endurcir contre une nature de coup ne protège
        /// de rien contre les deux autres. Sans cela, marteler d'une seule main resterait la
        /// meilleure façon de jouer et l'alien n'aurait aucun intérêt.
        /// </summary>
        [Test]
        public void SEndurcirContreUneNature_NeProtegePasDesAutres()
        {
            for (int i = 0; i < 10; i++)
            {
                Frapper(10f, DamageType.Tranchant);
            }

            Assert.Greater(_alien.GetResistance(DamageType.Tranchant), 0f);
            Assert.AreEqual(0f, _alien.GetResistance(DamageType.Percant));
            Assert.AreEqual(0f, _alien.GetResistance(DamageType.Contondant));

            float avant = _alien.Health.Current;
            Frapper(10f, DamageType.Percant);

            // Le premier coup d'une nature encore inconnue passe en entier.
            Assert.AreEqual(avant - 10f, _alien.Health.Current, 0.01f);
        }

        [Test]
        public void LaDerniereNatureEncaissee_EstCelleQueLAthMontre()
        {
            Frapper(10f, DamageType.Contondant);

            Assert.AreEqual(DamageType.Contondant, _alien.LastDamageType);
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

        /// <summary>
        /// Porte un coup. La nature est tranchante par défaut : la plupart de ces tests observent
        /// l'adaptation elle-même, à laquelle la nature choisie ne change rien tant qu'elle ne
        /// varie pas d'un coup à l'autre.
        /// </summary>
        private void Frapper(float degats, DamageType nature = DamageType.Tranchant)
        {
            _alien.TakeDamage(new DamageInfo(degats, null, true, nature));
        }
    }
}
