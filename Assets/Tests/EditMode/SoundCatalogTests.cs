using System.Collections.Generic;
using Donjon.Core.Audio;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Le catalogue de sons tient le même contrat que le catalogue d'art : un clip posé à la main
    /// est une liaison que rien ne sait refaire, et c'est ce qui doit survivre à un montage. Ces
    /// tests portent sur la même question que ceux d'<c>ArtCatalog</c> — qu'est-ce qui survit ? —
    /// et sur le tirage de variante, propre au son.
    /// </summary>
    public class SoundCatalogTests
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
        public void UnMontage_NeTouchePasAuClipDejaPose()
        {
            AudioClip clip = Clip("PasPierre");
            SoundCatalog catalog = Catalogue(Entry(SoundRoles.PasJoueur, clip));

            catalog.Refresh(new[] { SoundRoles.PasJoueur, SoundRoles.CoffreOuvert });

            Assert.IsTrue(catalog.TryGet(SoundRoles.PasJoueur, out SoundEntry entry));
            Assert.AreSame(clip, entry.Clips[0]);
        }

        [Test]
        public void UnRoleNouveau_GagneUneLigneVideAvecSaFamilleParDefaut()
        {
            SoundCatalog catalog = Catalogue();

            catalog.Refresh(new[] { SoundRoles.CoffreOuvert });

            Assert.IsTrue(catalog.TryGet(SoundRoles.CoffreOuvert, out SoundEntry entry));
            Assert.IsTrue(entry.IsSilent);
            Assert.AreEqual(SoundFamily.Decor, entry.Family);
        }

        [Test]
        public void UnRoleDisparuSansClip_PerdSaLigne()
        {
            SoundCatalog catalog = Catalogue(new SoundEntry("RoleOublie"));

            catalog.Refresh(new[] { SoundRoles.CoffreOuvert });

            Assert.IsFalse(catalog.TryGet("RoleOublie", out _));
        }

        [Test]
        public void UnRoleDisparuQuiPorteUnClip_EstGardeEtSignale()
        {
            SoundCatalog catalog = Catalogue(Entry("RoleRenomme", Clip("Renomme")));

            IReadOnlyList<string> orphelins = catalog.Refresh(new[] { SoundRoles.CoffreOuvert });

            Assert.IsTrue(catalog.TryGet("RoleRenomme", out _));
            CollectionAssert.Contains(orphelins, "RoleRenomme");
        }

        [Test]
        public void UnRoleDeclareDeuxFois_EstUnDefaut()
        {
            SoundCatalog catalog = Catalogue(new SoundEntry(SoundRoles.CoupPorte), new SoundEntry(SoundRoles.CoupPorte));

            IReadOnlyList<string> defauts = catalog.Validate();

            Assert.AreEqual(1, defauts.Count);
            StringAssert.Contains(SoundRoles.CoupPorte, defauts[0]);
        }

        [Test]
        public void UneLigneNonRenseignee_EstUnDefaut()
        {
            // Catalogue(null) passerait null comme le tableau lui-même — le piège ordinaire d'un
            // argument littéral sur un paramètre params — au lieu d'un tableau à une ligne vide.
            // Ce que ce test veut, une ligne jamais renseignée dans l'inspecteur, c'est une entrée
            // nulle au sein du tableau.
            SoundCatalog catalog = Catalogue(new SoundEntry[] { null });

            IReadOnlyList<string> defauts = catalog.Validate();

            Assert.AreEqual(1, defauts.Count);
        }

        [Test]
        public void UnRoleVide_EstUnDefaut()
        {
            SoundCatalog catalog = Catalogue(new SoundEntry(string.Empty));

            IReadOnlyList<string> defauts = catalog.Validate();

            Assert.AreEqual(1, defauts.Count);
        }

        [Test]
        public void TryGet_RendFauxSurUnRoleInconnu()
        {
            SoundCatalog catalog = Catalogue();

            Assert.IsFalse(catalog.TryGet("RoleInexistant", out _));
        }

        [Test]
        public void LeTirageDeVariante_EstDeterministePourUnAleaDonne()
        {
            AudioClip a = Clip("A");
            AudioClip b = Clip("B");
            SoundEntry entry = new SoundEntry(SoundRoles.PasJoueur, SoundFamily.Geste, a, b);

            Assert.AreSame(a, entry.PickVariant(0f));
            Assert.AreSame(a, entry.PickVariant(0.49f));
            Assert.AreSame(b, entry.PickVariant(0.51f));
            Assert.AreSame(b, entry.PickVariant(0.999f));
        }

        [Test]
        public void LeTirageDeVariante_CouvreToutesLesVariantes()
        {
            AudioClip a = Clip("A");
            AudioClip b = Clip("B");
            AudioClip c = Clip("C");
            SoundEntry entry = new SoundEntry(SoundRoles.PasJoueur, SoundFamily.Geste, a, b, c);

            HashSet<AudioClip> seen = new HashSet<AudioClip>
            {
                entry.PickVariant(0f),
                entry.PickVariant(1f / 3f),
                entry.PickVariant(2f / 3f)
            };

            Assert.AreEqual(3, seen.Count);
        }

        [Test]
        public void UnRoleSansClip_NeRendRienAuTirage()
        {
            SoundEntry entry = new SoundEntry(SoundRoles.PasJoueur);

            Assert.IsNull(entry.PickVariant(0.5f));
        }

        private SoundCatalog Catalogue(params SoundEntry[] entries)
        {
            SoundCatalog catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            _created.Add(catalog);
            catalog.Configure(entries);
            return catalog;
        }

        private SoundEntry Entry(string role, params AudioClip[] clips)
        {
            return new SoundEntry(role, SoundRoles.DefaultFamily(role), clips);
        }

        private AudioClip Clip(string name)
        {
            AudioClip clip = AudioClip.Create(name, 1, 1, 44100, false);
            _created.Add(clip);
            return clip;
        }
    }
}
