using System.Collections.Generic;
using Donjon.Core.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    public class LevelOfferGeneratorTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object asset in _created)
            {
                Object.DestroyImmediate(asset);
            }

            _created.Clear();
        }

        [Test]
        public void UneOffre_PorteAuPlusUnePropositionParPool()
        {
            LevelCatalog catalog = CreerCatalogueComplet();
            LevelOfferGenerator generator = new LevelOfferGenerator(catalog, new System.Random(1));

            LevelOffer offre = generator.Generate();

            Assert.AreEqual(3, offre.Count);
            Assert.IsTrue(offre.Has(Difficulty.Facile));
            Assert.IsTrue(offre.Has(Difficulty.Moyen));
            Assert.IsTrue(offre.Has(Difficulty.Difficile));
        }

        [Test]
        public void UneOffre_NeProposeJamaisDeuxFoisLeMemeNiveau()
        {
            LevelCatalog catalog = CreerCatalogueComplet();
            LevelOfferGenerator generator = new LevelOfferGenerator(catalog, new System.Random(7));

            LevelOffer offre = generator.Generate();

            HashSet<string> ids = new HashSet<string>();

            foreach (LevelDefinition proposition in offre.Proposals)
            {
                Assert.IsTrue(ids.Add(proposition.Id), $"{proposition.Id} apparaît deux fois");
            }
        }

        [Test]
        public void DeuxTiragesAvecLaMemeGraine_DonnentLaMemeOffre()
        {
            LevelCatalog catalog = CreerCatalogueComplet();

            LevelOffer premiere = new LevelOfferGenerator(catalog, new System.Random(42)).Generate();
            LevelOffer seconde = new LevelOfferGenerator(catalog, new System.Random(42)).Generate();

            Assert.AreEqual(premiere.Count, seconde.Count);

            for (int i = 0; i < premiere.Count; i++)
            {
                Assert.AreEqual(premiere.Proposals[i].Id, seconde.Proposals[i].Id);
            }
        }

        [Test]
        public void DeuxTiragesSuccessifs_PeuventDifferer()
        {
            LevelCatalog catalog = CreerCatalogueComplet();
            LevelOfferGenerator generator = new LevelOfferGenerator(catalog, new System.Random(3));

            bool auMoinsUneDifference = false;

            LevelOffer precedente = generator.Generate();

            for (int i = 0; i < 20 && !auMoinsUneDifference; i++)
            {
                LevelOffer suivante = generator.Generate();

                for (int p = 0; p < precedente.Count; p++)
                {
                    if (precedente.Proposals[p].Id != suivante.Proposals[p].Id)
                    {
                        auMoinsUneDifference = true;
                        break;
                    }
                }

                precedente = suivante;
            }

            Assert.IsTrue(auMoinsUneDifference, "vingt tirages consécutifs ont donné la même offre");
        }

        [Test]
        public void UnPoolVide_ProduitUneOffreAmputeeSansErreur()
        {
            LevelCatalog catalog = CreerCatalogue(
                CreerNiveau("menage", Difficulty.Facile),
                CreerNiveau("echecs", Difficulty.Difficile));

            LevelOffer offre = new LevelOfferGenerator(catalog, new System.Random(1)).Generate();

            Assert.AreEqual(2, offre.Count);
            Assert.IsFalse(offre.Has(Difficulty.Moyen));
            Assert.IsFalse(offre.TryGet(Difficulty.Moyen, out _));
        }

        [Test]
        public void UnCatalogueVide_ProduitUneOffreVideSansErreur()
        {
            LevelCatalog catalog = CreerCatalogue();

            LevelOffer offre = new LevelOfferGenerator(catalog, new System.Random(1)).Generate();

            Assert.AreEqual(0, offre.Count);
        }

        [Test]
        public void UnNiveauAjouteAUnPool_PeutSortirAuTirage()
        {
            LevelDefinition nouveau = CreerNiveau("nouveau", Difficulty.Moyen);
            LevelCatalog catalog = CreerCatalogue(CreerNiveau("pirate", Difficulty.Moyen), nouveau);
            LevelOfferGenerator generator = new LevelOfferGenerator(catalog, new System.Random(5));

            bool sorti = false;

            for (int i = 0; i < 50 && !sorti; i++)
            {
                if (generator.Generate().TryGet(Difficulty.Moyen, out LevelDefinition propose) && propose.Id == "nouveau")
                {
                    sorti = true;
                }
            }

            Assert.IsTrue(sorti, "le niveau ajouté n'est jamais sorti en cinquante tirages");
        }

        private LevelCatalog CreerCatalogueComplet()
        {
            return CreerCatalogue(
                CreerNiveau("menage", Difficulty.Facile),
                CreerNiveau("pirate", Difficulty.Moyen),
                CreerNiveau("echecs", Difficulty.Difficile),
                CreerNiveau("alien", Difficulty.Difficile));
        }

        private LevelCatalog CreerCatalogue(params LevelDefinition[] niveaux)
        {
            LevelCatalog catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            _created.Add(catalog);
            catalog.Configure(niveaux);
            return catalog;
        }

        private LevelDefinition CreerNiveau(string id, Difficulty difficulty)
        {
            LevelDefinition level = ScriptableObject.CreateInstance<LevelDefinition>();
            _created.Add(level);
            level.Configure(id, id, difficulty, id);
            return level;
        }
    }
}
