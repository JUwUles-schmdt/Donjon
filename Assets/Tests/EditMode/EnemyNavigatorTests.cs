using Donjon.Gameplay.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// La marche du bestiaire, dans le seul cas qu'un test EditMode puisse poser : le terrain
    /// libre.
    ///
    /// Ce qui ne se vérifie pas ici, et il faut le dire : le contournement d'un vrai mur et la
    /// poussée entre vraies créatures. Le premier demande des collisionneurs qu'aucun test hors
    /// mode Lecture ne peut faire rencontrer par une sonde, la seconde demande le recensement de
    /// <c>NetworkedEnemy</c>, lequel se remplit dans <c>OnEnable</c> — qu'Unity n'appelle pas hors
    /// mode Lecture. L'arithmétique des deux est vérifiée à part, dans <see cref="SteeringTests"/>,
    /// et c'est précisément pour cela qu'elle vit en C# pur.
    ///
    /// Restent les deux choses que ce fichier peut établir, et qui ne sont pas rien : qu'un pas
    /// libre va bien là où on le demande, et que la marche n'emporte pas la créature en hauteur.
    /// </summary>
    public class EnemyNavigatorTests
    {
        private GameObject _go;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Créature");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void EnTerrainLibre_LePasVaOuOnLeDemande()
        {
            bool avance = EnemyNavigator.Advance(_go.transform, Vector3.forward, 4f, 0.5f, 0.5f);

            Assert.IsTrue(avance);
            Assert.AreEqual(2f, _go.transform.position.z, 0.0001f);
            Assert.AreEqual(0f, _go.transform.position.x, 0.0001f);
        }

        /// <summary>
        /// Une direction est plate, mais un sol ne l'est pas toujours : sans ce garde, une créature
        /// à qui l'on demanderait d'avancer vers une cible plus haute qu'elle décollerait d'un pas
        /// de simulation à l'autre.
        /// </summary>
        [Test]
        public void UneDemandeInclinee_NeFaitPasDecollerLaCreature()
        {
            _go.transform.position = new Vector3(0f, 1.3f, 0f);

            EnemyNavigator.Advance(_go.transform, new Vector3(0f, 10f, 1f), 4f, 0.5f, 0.5f);

            Assert.AreEqual(1.3f, _go.transform.position.y, 0.0001f);
            Assert.Greater(_go.transform.position.z, 0f);
        }

        [Test]
        public void SansDirection_LaCreatureNeBougePas()
        {
            bool avance = EnemyNavigator.Advance(_go.transform, Vector3.zero, 4f, 0.5f, 0.5f);

            Assert.IsFalse(avance);
            Assert.AreEqual(Vector3.zero, _go.transform.position);
        }

        [Test]
        public void SansCreature_RienNEstChoisi()
        {
            Assert.AreEqual(Vector3.zero, EnemyNavigator.Choose(null, Vector3.forward, 1f, 0.5f));
            Assert.IsFalse(EnemyNavigator.Advance(null, Vector3.forward, 4f, 0.5f, 0.5f));
        }

        /// <summary>
        /// Le côté et le biais d'une créature ne changent pas d'un pas au suivant : ils la
        /// définissent. Une préférence qui se retirerait à chaque image donnerait une bête qui
        /// hésite devant chaque pilier au lieu de le contourner.
        /// </summary>
        [Test]
        public void LesPreferencesDUneCreature_NeChangentPasDUnPasAlAutre()
        {
            bool cote = EnemyNavigator.PrefersRight(_go.transform);
            float biais = EnemyNavigator.FlankBias(_go.transform);

            Assert.AreEqual(cote, EnemyNavigator.PrefersRight(_go.transform));
            Assert.AreEqual(biais, EnemyNavigator.FlankBias(_go.transform), 0.0001f);
        }

        [Test]
        public void LeBiaisDApproche_ResteDansLesBornes()
        {
            float biais = EnemyNavigator.FlankBias(_go.transform);

            Assert.GreaterOrEqual(biais, -1f);
            Assert.LessOrEqual(biais, 1f);
            Assert.AreNotEqual(0f, biais, "un biais nul rendrait l'approche parfaitement droite");
        }
    }
}
