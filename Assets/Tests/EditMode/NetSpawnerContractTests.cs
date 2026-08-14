using Donjon.Core.Net;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Le contrat de <see cref="NetSpawner"/>, pour la part qu'un test EditMode peut vérifier sans
    /// partie réellement démarrée : le régime hors ligne, et la distinction dont dépend le refus
    /// bruyant en partie.
    ///
    /// Ce que ces tests ne couvrent pas, et ne peuvent pas couvrir ici : le message que
    /// <see cref="NetSpawner.Spawn"/> écrit pour un modèle de scène employé en partie. Il ne part
    /// que derrière un <c>NetworkRunner</c> réellement démarré, qu'un test EditMode ne peut pas
    /// fournir sans ouvrir une vraie partie — c'est Jules qui le constate en jeu, à deux.
    /// </summary>
    public class NetSpawnerContractTests
    {
        private GameObject _sceneModel;
        private GameObject _spawned;

        [SetUp]
        public void SetUp()
        {
            _sceneModel = new GameObject("ModeleDeScene");
        }

        [TearDown]
        public void TearDown()
        {
            if (_spawned != null)
            {
                Object.DestroyImmediate(_spawned);
            }

            if (_sceneModel != null)
            {
                Object.DestroyImmediate(_sceneModel);
            }
        }

        [Test]
        public void HorsLigne_UnModeleSansIdentiteReseau_SeRecopieSansAvertissement()
        {
            _spawned = NetSpawner.Spawn(_sceneModel, Vector3.zero, Quaternion.identity);

            Assert.IsNotNull(_spawned);
            Assert.AreNotSame(_sceneModel, _spawned);
            LogAssert.NoUnexpectedReceived();
        }

        [Test]
        public void HorsLigne_LaPositionEtLaRotationDemandeesSontAppliquees()
        {
            Vector3 position = new Vector3(3f, 1f, -4f);
            Quaternion rotation = Quaternion.Euler(0f, 90f, 0f);

            _spawned = NetSpawner.Spawn(_sceneModel, position, rotation);

            Assert.AreEqual(position, _spawned.transform.position);

            // Une égalité stricte de composantes compare deux arrondis différents du même angle :
            // Instantiate fait transiter la rotation par une matrice avant de la redonner sous
            // forme de quaternion, ce qui suffit à changer le dernier bit d'une composante sans
            // rien changer à l'angle qu'elle porte. Quaternion.Angle mesure l'écart réel plutôt que
            // les bits, et c'est lui que ce contrat doit tenir.
            Assert.Less(Quaternion.Angle(rotation, _spawned.transform.rotation), 0.01f);
        }

        /// <summary>
        /// Un modèle nul est un bug d'appelant, l'une des causes plausibles d'un niveau qui ne
        /// peuple rien — voir la phase 3. Il ne lève rien, mais il ne reste plus silencieux non plus.
        /// </summary>
        [Test]
        public void UnPrefabNul_NeLeveRienMaisSePlaintNommement()
        {
            GameObject result = null;
            LogAssert.Expect(LogType.Error, new System.Text.RegularExpressions.Regex("^NetSpawner : appelé avec un modèle nul"));
            Assert.DoesNotThrow(() => result = NetSpawner.Spawn(null, Vector3.zero, Quaternion.identity));
            Assert.IsNull(result);
        }

        /// <summary>
        /// La distinction dont dépend le refus bruyant en partie : un objet de scène rapporte
        /// toujours une scène valide — instancié comme posé à la main — là où un prefab chargé
        /// depuis le disque n'en rapporte aucune. C'est sur cette différence, et elle seule, que
        /// <see cref="NetSpawner.Spawn"/> distingue un prefab déclaré d'un modèle resté en scène.
        /// </summary>
        [Test]
        public void UnObjetDeScene_RapporteUneSceneValide()
        {
            Assert.IsTrue(_sceneModel.scene.IsValid());
        }

        [Test]
        public void UneCopieInstancieeHorsLigne_RapporteAussiUneSceneValide()
        {
            _spawned = NetSpawner.Spawn(_sceneModel, Vector3.zero, Quaternion.identity);

            Assert.IsTrue(_spawned.scene.IsValid());
        }
    }
}
