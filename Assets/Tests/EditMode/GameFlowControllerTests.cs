using System.Collections.Generic;
using System.Reflection;
using System.Text.RegularExpressions;
using Donjon.Core.Economy;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Donjon.Tests.EditMode
{
    public class GameFlowControllerTests
    {
        private const string HubSceneName = "Hub";

        private readonly List<Object> _created = new List<Object>();
        private GameObject _host;
        private GameFlowController _flow;
        private FakeSceneLoader _loader;
        private LevelCatalog _levels;
        private UpgradeCatalog _upgrades;

        [SetUp]
        public void SetUp()
        {
            _loader = new FakeSceneLoader(HubSceneName);

            _levels = CreerCatalogueDeNiveaux();
            _upgrades = CreerCatalogueDAmeliorations();

            _host = new GameObject(nameof(GameFlowController));
            _flow = _host.AddComponent<GameFlowController>();

            // Le retour au hub est différé de cinq secondes en jeu, pour laisser lire l'issue
            // du niveau avant de couper au noir — délai bienvenu en partie, mais qu'aucun test
            // ici ne fait jamais courir : ces tests n'appellent jamais Update(), et la scène
            // resterait donc celle du niveau pour de bon. Ramené à zéro, comme le ferait un
            // niveau qui choisirait explicitement un retour immédiat.
            typeof(GameFlowController)
                .GetField("_returnDelaySeconds", BindingFlags.NonPublic | BindingFlags.Instance)
                .SetValue(_flow, 0f);
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_host);

            foreach (Object asset in _created)
            {
                Object.DestroyImmediate(asset);
            }

            _created.Clear();
        }

        [Test]
        public void LaBoucleComplete_SeJoueSansQuAucuneSceneExiste()
        {
            Configurer();

            Assert.AreEqual(3, _flow.CurrentOffer.Count);
            Assert.IsTrue(_flow.TryStartLevel(Difficulty.Facile));
            Assert.IsTrue(_flow.IsInLevel);

            _flow.HandleLevelOutcome(LevelOutcome.Reussite);

            Assert.IsFalse(_flow.IsInLevel);
            Assert.AreEqual(HubSceneName, _loader.CurrentSceneName);
        }

        [Test]
        public void UneDemandeDUnNonHote_NeChargeAucuneScene()
        {
            Configurer(estHote: false);
            string sceneAvant = _loader.CurrentSceneName;

            LogAssert.Expect(LogType.Warning, new Regex(".*seul l'hôte peut lancer un niveau.*"));
            Assert.IsFalse(_flow.TryStartLevel(Difficulty.Facile));

            Assert.IsFalse(_flow.IsInLevel);
            Assert.AreEqual(sceneAvant, _loader.CurrentSceneName);
            Assert.AreEqual(1, _loader.LoadCount);
        }

        [Test]
        public void ReussirUnNiveauFacile_Verse100()
        {
            Configurer();
            _flow.TryStartLevel(Difficulty.Facile);

            _flow.HandleLevelOutcome(LevelOutcome.Reussite);

            Assert.AreEqual(100, _flow.Progression.Wallet.Balance);
        }

        [Test]
        public void ReussirUnNiveauDifficile_Verse350()
        {
            Configurer();
            _flow.TryStartLevel(Difficulty.Difficile);

            _flow.HandleLevelOutcome(LevelOutcome.Reussite);

            Assert.AreEqual(350, _flow.Progression.Wallet.Balance);
        }

        [Test]
        public void EchouerUnNiveau_NeVerseRienEtNeRetirePasDePalier()
        {
            Configurer();
            _flow.Progression.TryGrantReward(500);
            _flow.Progression.TryPurchaseNextTier(UpgradeKey.Armor, out _);
            int soldeAvant = _flow.Progression.Wallet.Balance;
            int palierAvant = _flow.Progression.Upgrades.GetTier(UpgradeKey.Armor);

            _flow.TryStartLevel(Difficulty.Moyen);
            _flow.HandleLevelOutcome(LevelOutcome.Echec);

            Assert.AreEqual(soldeAvant, _flow.Progression.Wallet.Balance);
            Assert.AreEqual(palierAvant, _flow.Progression.Upgrades.GetTier(UpgradeKey.Armor));
        }

        [Test]
        public void ChaqueRetourAuHub_RetireUneNouvelleOffre()
        {
            Configurer();
            int offres = 0;
            _flow.OfferChanged += _ => offres++;

            _flow.TryStartLevel(Difficulty.Facile);
            _flow.HandleLevelOutcome(LevelOutcome.Reussite);
            _flow.TryStartLevel(Difficulty.Moyen);
            _flow.HandleLevelOutcome(LevelOutcome.Echec);

            Assert.AreEqual(2, offres);
        }

        [Test]
        public void ToutRetourAuHub_ChargeLaSceneDuHub()
        {
            Configurer();
            _flow.TryStartLevel(Difficulty.Moyen);
            Assert.AreEqual("pirate", _loader.CurrentSceneName);

            _flow.HandleLevelOutcome(LevelOutcome.Echec);

            Assert.AreEqual(HubSceneName, _loader.CurrentSceneName);
        }

        [Test]
        public void UnSecondLancementPendantUnNiveau_EstRefuse()
        {
            Configurer();
            _flow.TryStartLevel(Difficulty.Facile);

            LogAssert.Expect(LogType.Warning, new Regex(".*niveau est déjà en cours.*"));
            Assert.IsFalse(_flow.TryStartLevel(Difficulty.Difficile));
        }

        [Test]
        public void UnPoolSansProposition_RefuseLeLancement()
        {
            _levels.Configure(new[] { CreerNiveau("menage", Difficulty.Facile, "menage") });
            Configurer();

            LogAssert.Expect(LogType.Warning, new Regex(".*aucune proposition.*"));
            Assert.IsFalse(_flow.TryStartLevel(Difficulty.Difficile));
        }

        [Test]
        public void LIssueDUnNiveau_EstAnnonceeAvecLeMontantVerse()
        {
            Configurer();
            LevelOutcome issueRecue = LevelOutcome.Echec;
            int montantRecu = -1;
            _flow.LevelCompleted += (issue, montant) =>
            {
                issueRecue = issue;
                montantRecu = montant;
            };

            _flow.TryStartLevel(Difficulty.Difficile);
            _flow.HandleLevelOutcome(LevelOutcome.Reussite);

            Assert.AreEqual(LevelOutcome.Reussite, issueRecue);
            Assert.AreEqual(350, montantRecu);
        }

        [Test]
        public void UneIssueHorsNiveau_EstSansEffet()
        {
            Configurer();

            _flow.HandleLevelOutcome(LevelOutcome.Reussite);

            Assert.AreEqual(0, _flow.Progression.Wallet.Balance);
        }

        [Test]
        public void UnClientDansUnNiveau_NePrononcePasLIssueLuiMeme()
        {
            Configurer(estHote: false);
            EntrerDansUnNiveau("pirate");

            _flow.HandleLevelOutcome(LevelOutcome.Reussite);

            Assert.IsTrue(_flow.IsInLevel, "un client qui conclut de son côté finit le niveau avant l'hôte");
            Assert.AreEqual(0, _flow.Progression.Wallet.Balance);
        }

        [Test]
        public void UnClient_AdopteLIssueEtLeMontantAnnoncesParLHote()
        {
            Configurer(estHote: false);
            EntrerDansUnNiveau("pirate");
            int montantRecu = -1;
            _flow.LevelCompleted += (_, montant) => montantRecu = montant;

            _flow.AdoptOutcome(LevelOutcome.Reussite, 350);

            Assert.IsFalse(_flow.IsInLevel);
            Assert.AreEqual(LevelOutcome.Reussite, _flow.LastOutcome);
            Assert.AreEqual(350, montantRecu);

            // Le montant s'affiche, il ne se crédite pas : la cagnotte d'un client est le reflet de
            // celle de l'hôte, et une pièce comptée ici serait comptée deux fois.
            Assert.AreEqual(0, _flow.Progression.Wallet.Balance);
        }

        [Test]
        public void UnClient_NeTireAucuneOffreEtAdopteCelleDeLHote()
        {
            Configurer(estHote: false);

            Assert.IsNull(_flow.CurrentOffer, "un client qui tire son offre affiche un autre tableau de quêtes que l'hôte");

            _flow.AdoptOffer(new[] { 0, 0, 0 });

            Assert.AreEqual(3, _flow.CurrentOffer.Count);
            Assert.IsTrue(_flow.CurrentOffer.TryGet(Difficulty.Moyen, out LevelDefinition moyen));
            Assert.AreEqual("pirate", moyen.Id);
        }

        [Test]
        public void UneOffreOuUnPoolEstVide_LaisseSaPropositionAbsente()
        {
            Configurer(estHote: false);

            _flow.AdoptOffer(new[] { 0, -1, 0 });

            Assert.AreEqual(2, _flow.CurrentOffer.Count);
            Assert.IsFalse(_flow.CurrentOffer.Has(Difficulty.Moyen));
        }

        /// <summary>
        /// Met la boucle dans l'état d'une machine qui vient de charger un niveau : la scène est
        /// celle du niveau, et le contrôleur s'est présenté. C'est le seul chemin par lequel un
        /// client entre dans un niveau — il ne le lance jamais lui-même.
        /// </summary>
        private void EntrerDansUnNiveau(string sceneName)
        {
            _loader.LoadScene(sceneName);

            GameObject porteur = new GameObject(nameof(FauxNiveau));
            _created.Add(porteur);
            _flow.RegisterLevelController(porteur.AddComponent<FauxNiveau>());

            Assert.IsTrue(_flow.IsInLevel);
        }

        private void Configurer(bool estHote = true)
        {
            _flow.Configure(_levels, _upgrades, _loader, null, () => estHote, new System.Random(1));
        }

        private LevelCatalog CreerCatalogueDeNiveaux()
        {
            LevelCatalog catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            _created.Add(catalog);
            catalog.Configure(new[]
            {
                CreerNiveau("menage", Difficulty.Facile, "menage"),
                CreerNiveau("pirate", Difficulty.Moyen, "pirate"),
                CreerNiveau("echecs", Difficulty.Difficile, "echecs")
            });
            return catalog;
        }

        private LevelDefinition CreerNiveau(string id, Difficulty difficulty, string sceneName)
        {
            LevelDefinition level = ScriptableObject.CreateInstance<LevelDefinition>();
            _created.Add(level);
            level.Configure(id, id, difficulty, sceneName);
            return level;
        }

        private UpgradeCatalog CreerCatalogueDAmeliorations()
        {
            UpgradeCatalog catalog = ScriptableObject.CreateInstance<UpgradeCatalog>();
            _created.Add(catalog);
            catalog.Configure(new[]
            {
                new UpgradeTrack(UpgradeKey.Armor, new[] { new UpgradeTier(0, 0f), new UpgradeTier(200, 25f), new UpgradeTier(1500, 100f) })
            });
            return catalog;
        }

        /// <summary>
        /// Un niveau qui ne fait rien : il ne sert qu'à se présenter à la boucle, comme le fait
        /// tout niveau dont la scène vient de s'ouvrir.
        /// </summary>
        private class FauxNiveau : LevelController
        {
            protected override void OnLevelStarted()
            {
            }
        }

        /// <summary>
        /// Chargeur de scène factice : retient ce qu'on lui demande de charger, sans qu'aucune
        /// scène ait besoin d'exister ni d'être déclarée dans les Build Settings.
        /// </summary>
        private class FakeSceneLoader : ISceneLoader
        {
            public FakeSceneLoader(string initialScene)
            {
                CurrentSceneName = initialScene;
                LoadCount = 1;
            }

            public string CurrentSceneName { get; private set; }

            public int LoadCount { get; private set; }

            public event System.Action<string> SceneLoaded;

            public void LoadScene(string sceneName)
            {
                CurrentSceneName = sceneName;
                LoadCount++;
                SceneLoaded?.Invoke(sceneName);
            }
        }
    }
}
