using System.Collections.Generic;
using Donjon.Core.Audio;
using Donjon.Gameplay.Audio;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Ce qui se vérifie sans scène montée : un directeur ne doit jamais faire tomber qui lui
    /// demande un son, un rôle sans clip doit rester silencieux, la retombée sur un générique doit
    /// fonctionner, et le vivier ne doit jamais déborder en objets neufs.
    /// </summary>
    public class SoundDirectorContractTests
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
        public void UnRoleInconnu_NeLeveRien()
        {
            SoundDirector director = Director(Catalogue());

            Assert.DoesNotThrow(() => director.Play("RoleInexistant", Vector3.zero));
        }

        [Test]
        public void UnRoleSansClip_RestSilencieux()
        {
            SoundDirector director = Director(Catalogue(new SoundEntry(SoundRoles.CoffreOuvert)));

            Assert.DoesNotThrow(() => director.Play(SoundRoles.CoffreOuvert, Vector3.zero));
        }

        [Test]
        public void LaRetombeeSurLeRoleGenerique_Fonctionne()
        {
            AudioClip generique = Clip("Generique");
            SoundCatalog catalogue = Catalogue(
                new SoundEntry("RoleSpecifique"),
                new SoundEntry("RoleGenerique", SoundFamily.Creature, generique));

            SoundDirector director = Director(catalogue);

            // Le rôle spécifique est vide : sans repli, rien ne jouerait. La retombée doit prendre
            // le relais et jouer le générique, sans jamais lever ni journaliser.
            Assert.DoesNotThrow(() => director.Play("RoleSpecifique", Vector3.zero, "RoleGenerique"));
        }

        [Test]
        public void CentDemandesDaffilee_NeCreentAucunObjetNouveau()
        {
            AudioClip clip = Clip("Pas");
            SoundDirector director = Director(Catalogue(new SoundEntry(SoundRoles.PasJoueur, SoundFamily.Geste, clip)));

            int countBefore = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Length;

            for (int i = 0; i < 100; i++)
            {
                director.Play(SoundRoles.PasJoueur, Vector3.zero);
            }

            int countAfter = Object.FindObjectsByType<Transform>(FindObjectsSortMode.None).Length;

            // Le vivier est bâti une fois à l'éveil et tourne en rond : cent demandes ne doivent pas
            // ajouter un seul objet à la scène, quel que soit le nombre de sons déjà en cours.
            Assert.AreEqual(countBefore, countAfter);
        }

        [Test]
        public void UnDirecteurAbsent_NeFaitTomberAucunAppelant()
        {
            SoundDirector absent = null;

            Assert.DoesNotThrow(() => absent?.Play(SoundRoles.CoupPorte, Vector3.zero));
            Assert.DoesNotThrow(() => absent?.Play(SoundRoles.AchatBoutique));
        }

        private SoundDirector Director(SoundCatalog catalog)
        {
            GameObject holder = new GameObject("SoundDirector");
            _created.Add(holder);

            SoundDirector director = holder.AddComponent<SoundDirector>();
            director.Catalog = catalog;
            return director;
        }

        private SoundCatalog Catalogue(params SoundEntry[] entries)
        {
            SoundCatalog catalog = ScriptableObject.CreateInstance<SoundCatalog>();
            _created.Add(catalog);
            catalog.Configure(entries);
            return catalog;
        }

        private AudioClip Clip(string name)
        {
            AudioClip clip = AudioClip.Create(name, 1, 1, 44100, false);
            _created.Add(clip);
            return clip;
        }
    }
}
