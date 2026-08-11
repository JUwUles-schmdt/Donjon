using Donjon.Gameplay.Combat;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Le composant par lequel une créature a le droit de renoncer, et surtout ce qui se passe
    /// quand elle ne l'a pas.
    ///
    /// La décision elle-même est vérifiée dans <see cref="MoraleTests"/>. Ce qui se vérifie ici est
    /// ce que le composant ajoute : des chiffres réglables au montage, et une tolérance à sa propre
    /// absence — car c'est cette absence qui est le cas le plus courant du jeu. Sept créatures sur
    /// onze ne portent pas de moral, et toutes interrogent pourtant la même méthode.
    /// </summary>
    public class EnemyMoraleTests
    {
        private GameObject _go;
        private EnemyMorale _morale;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Créature");
            _morale = _go.AddComponent<EnemyMorale>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        /// <summary>
        /// La garde que toutes les conduites appellent. Une créature sans moral — le géant du
        /// dédale, le spectre, la tache du ménage — passe par la même ligne que les autres et se
        /// bat comme avant : c'est ce qui permet d'ajouter le droit de rompre à une créature sans
        /// toucher à la conduite qu'elle partage avec trois autres.
        /// </summary>
        [Test]
        public void SansMoral_LaCreatureNeFuitJamais()
        {
            Assert.IsFalse(EnemyMorale.Flees(null));
        }

        [Test]
        public void AvecMoral_LaGardeSuitLEtatDuComposant()
        {
            Assert.IsFalse(EnemyMorale.Flees(_morale));

            _morale.Step(0.1f, 0.05f);

            Assert.IsTrue(EnemyMorale.Flees(_morale));
        }

        [Test]
        public void EnPleineForme_ElleNeRompPas()
        {
            Assert.IsFalse(_morale.Step(0.1f, 1f));
            Assert.IsFalse(_morale.IsFleeing);
        }

        [Test]
        public void LeRappel_LaRameneAuCombat()
        {
            _morale.Step(0.1f, 0.05f);
            Assert.IsTrue(_morale.IsFleeing);

            _morale.Rally();

            Assert.IsFalse(_morale.IsFleeing);
        }

        /// <summary>
        /// Les réglages par défaut du composant doivent tenir debout tout seuls : une créature à qui
        /// le montage ne dirait rien de plus doit courir plus vite qu'elle ne marche, et se donner
        /// une distance de sûreté qui ne soit pas nulle. Sans cela, poser le composant sur une
        /// créature nouvelle donnerait une fuite immobile, c'est-à-dire une créature qui offre son
        /// dos sans bouger.
        /// </summary>
        [Test]
        public void LesReglagesParDefaut_DonnentUneFuiteQuiSeVoit()
        {
            Assert.Greater(_morale.FleeSpeedFactor, 1f);
            Assert.Greater(_morale.SafeDistance, 0f);
        }
    }
}
