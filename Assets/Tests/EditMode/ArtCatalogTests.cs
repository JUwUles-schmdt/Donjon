using System.Collections.Generic;
using Donjon.Core.Art;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Le catalogue d'art est le seul asset du montage qui se met à jour au lieu de se refaire :
    /// tout le reste est reproductible, lui porte des liaisons vers des fichiers que personne ne
    /// sait recréer. Ces tests portent tous sur la même question — qu'est-ce qui survit à un
    /// montage ?
    /// </summary>
    public class ArtCatalogTests
    {
        private readonly List<Object> _created = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object created in _created)
            {
                Object.DestroyImmediate(created);
            }

            _created.Clear();
        }

        [Test]
        public void UnMontage_NeTouchePasAuModeleDejaPose()
        {
            GameObject modele = Modele("RatImporte");
            ArtCatalog catalog = Catalogue(new ArtEntry("Rat", modele));

            catalog.Refresh(new[] { "Rat", "CaveWall" });

            Assert.IsTrue(catalog.TryGet("Rat", out ArtEntry rat));
            Assert.AreSame(modele, rat.Model);
        }

        [Test]
        public void UnRoleNouveau_GagneUneLigneVide()
        {
            ArtCatalog catalog = Catalogue();

            catalog.Refresh(new[] { "CaveWall" });

            Assert.IsTrue(catalog.TryGet("CaveWall", out ArtEntry mur));
            Assert.IsNull(mur.Model);
        }

        [Test]
        public void UnRoleDisparuSansModele_PerdSaLigne()
        {
            ArtCatalog catalog = Catalogue(new ArtEntry("MurOublie"));

            catalog.Refresh(new[] { "CaveWall" });

            Assert.IsFalse(catalog.TryGet("MurOublie", out _));
        }

        [Test]
        public void UnRoleDisparuQuiPorteUnModele_EstGardeEtNomme()
        {
            ArtCatalog catalog = Catalogue(new ArtEntry("MurRenomme", Modele("MurImporte")));

            IReadOnlyList<string> orphelins = catalog.Refresh(new[] { "CaveWall" });

            // Perdre une liaison faite à la main coûte une soirée de reglissage ; garder une ligne
            // inutile ne coûte rien. Le choix ne se discute que dans ce sens-là.
            Assert.IsTrue(catalog.TryGet("MurRenomme", out _));
            CollectionAssert.Contains(orphelins, "MurRenomme");
        }

        [Test]
        public void UnRoleDeclareDeuxFois_EstUnDefaut()
        {
            ArtCatalog catalog = Catalogue(new ArtEntry("Rat"), new ArtEntry("Rat"));

            IReadOnlyList<string> defauts = catalog.Validate();

            Assert.AreEqual(1, defauts.Count);
            StringAssert.Contains("Rat", defauts[0]);
        }

        [Test]
        public void UnMontage_NeLaisseJamaisDeuxLignesPourUnRole()
        {
            ArtCatalog catalog = Catalogue(new ArtEntry("Rat", Modele("RatImporte")));

            catalog.Refresh(new[] { "Rat", "Rat" });

            Assert.AreEqual(1, catalog.Entries.Count);
            Assert.AreEqual(0, catalog.Validate().Count);
        }

        private ArtCatalog Catalogue(params ArtEntry[] entries)
        {
            ArtCatalog catalog = ScriptableObject.CreateInstance<ArtCatalog>();
            _created.Add(catalog);
            catalog.Configure(entries);
            return catalog;
        }

        private GameObject Modele(string name)
        {
            GameObject model = new GameObject(name);
            _created.Add(model);
            return model;
        }
    }
}
