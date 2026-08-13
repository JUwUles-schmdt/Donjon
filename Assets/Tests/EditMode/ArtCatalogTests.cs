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
        public void UnRoleNouveau_ArriveEteint()
        {
            ArtCatalog catalog = Catalogue();

            catalog.Refresh(new[] { "CaveWall" });

            // La garde de tout l'habillage. Sans elle, déposer un fichier nommé CaveWall.fbx sous
            // Assets/Art/Models suffit à habiller les murs des cinq niveaux au montage suivant,
            // sans que personne l'ait demandé — et c'est exactement ce qui les a cassés une fois.
            Assert.IsTrue(catalog.TryGet("CaveWall", out ArtEntry mur));
            Assert.AreEqual(ArtFit.Aucun, mur.Fit);
            Assert.IsFalse(mur.IsDressed);
        }

        [Test]
        public void UnMontage_NeTouchePasAuReglagePose()
        {
            ArtCatalog catalog = Catalogue(new ArtEntry("Rat", null, ArtFit.Hauteur));

            catalog.Refresh(new[] { "Rat", "CaveWall" });

            // Un réglage sans modèle est le cas ordinaire : le fichier est trouvé au nom du rôle,
            // et ce que porte la ligne est le seul choix qui ait été fait à la main.
            Assert.IsTrue(catalog.TryGet("Rat", out ArtEntry rat));
            Assert.AreEqual(ArtFit.Hauteur, rat.Fit);
        }

        [Test]
        public void UnRoleDisparuQuiPorteUnReglage_EstGardeEtNomme()
        {
            ArtCatalog catalog = Catalogue(new ArtEntry("RatRenomme", null, ArtFit.Hauteur));

            IReadOnlyList<string> orphelins = catalog.Refresh(new[] { "CaveWall" });

            // Un modèle lié n'est pas la seule chose qu'un montage ne saurait pas refaire : une
            // orientation relevée au degré près en est une autre, et elle se perdrait sans bruit.
            Assert.IsTrue(catalog.TryGet("RatRenomme", out _));
            CollectionAssert.Contains(orphelins, "RatRenomme");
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
