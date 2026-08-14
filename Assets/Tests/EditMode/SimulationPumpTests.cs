using Donjon.Core.Net;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Le régime hors ligne et le recensement des conduites, sans ouvrir de partie.
    ///
    /// Ce que ces tests ne couvrent pas, et ne peuvent pas couvrir ici : le régime en ligne. Il
    /// dépend d'un <c>NetworkRunner</c> réellement démarré, que l'éditeur seul peut fournir — les
    /// tests EditMode n'entrent pas en mode Lecture, et <c>Update</c>/<c>FixedUpdateNetwork</c> n'y
    /// sont donc jamais appelés par le moteur. C'est pour cela que <see cref="SimulationPump.Tick"/>
    /// est public : c'est le seul geste qu'un test peut demander à sa place, et c'est exactement ce
    /// que ces deux méthodes font chacune de leur côté une fois qu'elles ont choisi leur delta.
    /// </summary>
    public class SimulationPumpTests
    {
        private GameObject _go;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Pompe");
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void UnTick_JoueChaqueConduiteRecenseeUneSeuleFoisAvecLeMemeDelta()
        {
            FakeBrain premiere = _go.AddComponent<FakeBrain>();
            FakeBrain seconde = _go.AddComponent<FakeBrain>();
            SimulationPump pump = _go.AddComponent<SimulationPump>();

            // Unity n'appelle pas Awake sur un composant ajouté en EditMode : l'éveil se demande.
            pump.Recense();

            pump.Tick(0.2f);

            Assert.AreEqual(1, premiere.CallCount);
            Assert.AreEqual(1, seconde.CallCount);
            Assert.AreEqual(0.2f, premiere.LastDelta, 0.0001f);
            Assert.AreEqual(0.2f, seconde.LastDelta, 0.0001f);
        }

        [Test]
        public void DeuxPas_JouentDeuxFoisEtRienDePlus()
        {
            FakeBrain brain = _go.AddComponent<FakeBrain>();
            SimulationPump pump = _go.AddComponent<SimulationPump>();
            pump.Recense();

            pump.Tick(0.1f);
            pump.Tick(0.1f);

            Assert.AreEqual(2, brain.CallCount);
        }

        /// <summary>
        /// Les conduites sont recensées à l'éveil, pas à chaque pas : une conduite posée après coup
        /// n'est jouée par aucun tick suivant, tant que la pompe n'a pas été réveillée de nouveau.
        /// Sans cette règle, chaque créature d'une vague paierait un <c>GetComponents</c> par image.
        /// </summary>
        [Test]
        public void UneConduitePoseeApresLEveilDeLaPompe_NEstJamaisJouee()
        {
            SimulationPump pump = _go.AddComponent<SimulationPump>();

            // L'éveil a lieu ici, et c'est tout l'objet de l'épreuve : la conduite posée après ne
            // doit jamais être jouée.
            pump.Recense();

            FakeBrain tardive = _go.AddComponent<FakeBrain>();

            pump.Tick(0.5f);

            Assert.AreEqual(0, tardive.CallCount);
        }

        /// <summary>
        /// Une pompe sans aucune conduite ne fait rien et ne casse rien : c'est le cas d'un objet du
        /// réseau qui n'en porte aucune, comme le boulet de canon.
        /// </summary>
        [Test]
        public void SansAucuneConduite_LeTickNeFaitRien()
        {
            SimulationPump pump = _go.AddComponent<SimulationPump>();

            Assert.DoesNotThrow(() => pump.Tick(0.1f));
        }

        /// <summary>
        /// Précondition du régime hors ligne que <c>Update</c> vérifie avant d'appeler
        /// <see cref="SimulationPump.Tick"/> : sans simulateur démarré — le cas de tout test EditMode,
        /// qui n'a ni lanceur réseau ni partie en cours — <see cref="NetworkAuthority.IsOffline"/>
        /// est vrai, exactement comme une scène de niveau ouverte seule dans l'éditeur.
        /// </summary>
        [Test]
        public void SansLanceurReseau_NetworkAuthorityEstHorsLigne()
        {
            Assert.IsTrue(NetworkAuthority.IsOffline);
        }

        /// <summary>Une conduite de test qui ne fait que compter ses appels, sans bouger quoi que ce soit.</summary>
        private class FakeBrain : MonoBehaviour, ISimulatedBrain
        {
            public int CallCount { get; private set; }

            public float LastDelta { get; private set; }

            public void Simulate(float delta)
            {
                CallCount++;
                LastDelta = delta;
            }
        }
    }
}
