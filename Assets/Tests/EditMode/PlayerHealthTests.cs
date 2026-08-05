using System.Collections.Generic;
using Donjon.Core.Combat;
using Donjon.Core.Economy;
using Donjon.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    public class PlayerHealthTests
    {
        private readonly List<GameObject> _spawned = new List<GameObject>();
        private UpgradeCatalog _catalog;
        private int _allDownedAnnonces;

        [SetUp]
        public void SetUp()
        {
            _allDownedAnnonces = 0;
            PlayerHealth.AllPlayersDowned += OnAllPlayersDowned;

            _catalog = ScriptableObject.CreateInstance<UpgradeCatalog>();
            _catalog.Configure(new[]
            {
                new UpgradeTrack(UpgradeKey.Armor, new[] { new UpgradeTier(0, 0f), new UpgradeTier(200, 25f), new UpgradeTier(1500, 100f) })
            });
        }

        [TearDown]
        public void TearDown()
        {
            PlayerHealth.AllPlayersDowned -= OnAllPlayersDowned;

            foreach (GameObject spawned in _spawned)
            {
                Object.DestroyImmediate(spawned);
            }

            _spawned.Clear();
            Object.DestroyImmediate(_catalog);
        }

        [Test]
        public void UnJoueurAZeroPointDeVie_EstMisAterre()
        {
            PlayerHealth joueur = CreerJoueur();

            Frapper(joueur, 500f);

            Assert.IsTrue(joueur.IsDowned);
            Assert.IsFalse(joueur.IsAlive);
        }

        [Test]
        public void UnJoueurAterre_NEncaissePlusDeDegats()
        {
            PlayerHealth joueur = CreerJoueur();
            Frapper(joueur, 500f);

            Frapper(joueur, 50f);

            Assert.AreEqual(0f, joueur.Health.Current);
        }

        [Test]
        public void UnCoupVenantDUnJoueur_NeRetireAucunPointDeVie()
        {
            PlayerHealth joueur = CreerJoueur();

            joueur.TakeDamage(new DamageInfo(40f, null, true));

            Assert.AreEqual(joueur.Health.Max, joueur.Health.Current);
            Assert.IsFalse(joueur.IsDowned);
        }

        [Test]
        public void UneParadeEnCours_NeLaissePasserQueSaPartDesDegats()
        {
            PlayerHealth joueur = CreerJoueur();
            joueur.SetDamageReduction(0.7f);
            float avant = joueur.Health.Current;

            Frapper(joueur, 50f);

            Assert.AreEqual(avant - 15f, joueur.Health.Current, 0.001f);
        }

        [Test]
        public void UneParadeRelachee_LaissePasserLesDegatsEnEntier()
        {
            PlayerHealth joueur = CreerJoueur();
            joueur.SetDamageReduction(0.7f);
            joueur.SetDamageReduction(0f);
            float avant = joueur.Health.Current;

            Frapper(joueur, 50f);

            Assert.AreEqual(avant - 50f, joueur.Health.Current, 0.001f);
        }

        [Test]
        public void UneReductionAuDela_EstRameneeAUnJoueurSimplementIntouchable()
        {
            PlayerHealth joueur = CreerJoueur();
            joueur.SetDamageReduction(3f);
            float avant = joueur.Health.Current;

            Frapper(joueur, 50f);

            // Ramenée à 1 et non laissée à 3 : au-delà, le coup rendrait des points de vie.
            Assert.AreEqual(1f, joueur.DamageReduction);
            Assert.AreEqual(avant, joueur.Health.Current);
        }

        [Test]
        public void AcheterUnPalierDArmure_AugmenteLesPointsDeVieMaximum()
        {
            PlayerHealth joueur = CreerJoueur();
            ProgressionState progression = new ProgressionState(_catalog);
            progression.TryGrantReward(500);
            joueur.BindProgression(progression);
            float avant = joueur.Health.Max;

            progression.TryPurchaseNextTier(UpgradeKey.Armor, out _);

            Assert.AreEqual(avant + 25f, joueur.Health.Max);
        }

        [Test]
        public void UnSeulJoueurAterre_NAnnonceRienQuandUnAutreEstDebout()
        {
            PlayerHealth premier = CreerJoueur();
            CreerJoueur();

            Frapper(premier, 500f);

            Assert.AreEqual(0, _allDownedAnnonces);
        }

        [Test]
        public void TouteLEquipeAterre_EstAnnonceUneSeuleFois()
        {
            PlayerHealth premier = CreerJoueur();
            PlayerHealth second = CreerJoueur();

            Frapper(premier, 500f);
            Frapper(second, 500f);
            Frapper(premier, 500f);
            Frapper(second, 500f);

            Assert.AreEqual(1, _allDownedAnnonces);
        }

        [Test]
        public void EnSolo_TomberAnnonceImmediatementLEquipeAterre()
        {
            PlayerHealth joueur = CreerJoueur();

            Frapper(joueur, 500f);

            Assert.AreEqual(1, _allDownedAnnonces);
        }

        [Test]
        public void Relever_RemetDeboutAvecUnePartDeVie()
        {
            PlayerHealth joueur = CreerJoueur();
            Frapper(joueur, 500f);

            joueur.Revive();

            Assert.IsFalse(joueur.IsDowned);
            Assert.Greater(joueur.Health.Current, 0f);
            Assert.Less(joueur.Health.Current, joueur.Health.Max);
        }

        [Test]
        public void ResetForHub_RemetDeboutEtEnPleineVie()
        {
            PlayerHealth joueur = CreerJoueur();
            Frapper(joueur, 500f);

            joueur.ResetForHub();

            Assert.IsFalse(joueur.IsDowned);
            Assert.AreEqual(joueur.Health.Max, joueur.Health.Current);
        }

        [Test]
        public void ReleverPuisRetomber_ReannonceLEquipeAterre()
        {
            PlayerHealth joueur = CreerJoueur();
            Frapper(joueur, 500f);
            joueur.Revive();

            Frapper(joueur, 500f);

            Assert.AreEqual(2, _allDownedAnnonces);
        }

        private PlayerHealth CreerJoueur()
        {
            GameObject go = new GameObject("Joueur");
            _spawned.Add(go);
            PlayerHealth joueur = go.AddComponent<PlayerHealth>();

            // Hors mode Play, Unity n'appelle ni Awake ni OnEnable : toucher les points de vie
            // déclenche la même initialisation que le ferait le jeu, inscription au registre comprise.
            _ = joueur.Health;

            return joueur;
        }

        private static void Frapper(PlayerHealth cible, float degats)
        {
            cible.TakeDamage(new DamageInfo(degats, null, false));
        }

        private void OnAllPlayersDowned()
        {
            _allDownedAnnonces++;
        }
    }
}
