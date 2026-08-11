using System.Collections.Generic;
using Donjon.Core.Art;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// La teinte est ce par quoi un ennemi annonce ses coups. Elle doit tomber sur ce qui s'affiche
    /// — primitive nue hier, modèle importé aujourd'hui — et sur rien d'autre. Ces tests portent
    /// sur ce choix, et sur lui seul.
    /// </summary>
    public class TintGroupTests
    {
        private static readonly int s_baseColor = Shader.PropertyToID("_BaseColor");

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
        public void UnObjetQuiSAfficheLuiMeme_EstTeint()
        {
            GameObject cube = Forme("Cube", Color.green);

            TintGroup groupe = new TintGroup(cube);
            groupe.Paint(Color.red);

            Assert.IsFalse(groupe.IsEmpty);
            Assert.AreEqual(Color.red, TeinteDe(cube));
        }

        [Test]
        public void UnObjetHabille_TeintSonModeleEtNonSaPrimitiveEteinte()
        {
            GameObject primitive = Forme("Rat", Color.green);
            GameObject modele = Forme("Modele", Color.blue);
            modele.transform.SetParent(primitive.transform, false);

            // Ce que fait l'habillage : la primitive garde tout, et cesse seulement de s'afficher.
            primitive.GetComponent<Renderer>().enabled = false;

            TintGroup groupe = new TintGroup(primitive);
            groupe.Paint(Color.red);

            Assert.AreEqual(Color.red, TeinteDe(modele));
            Assert.AreNotEqual(Color.red, TeinteDe(primitive), "peindre sous le tapis ne s'annonce pas");
        }

        [Test]
        public void UnModeleEnPlusieursMorceaux_EstTeintEnEntier()
        {
            GameObject primitive = Forme("Kraken", Color.green);
            primitive.GetComponent<Renderer>().enabled = false;

            GameObject modele = new GameObject("Modele");
            _created.Add(modele);
            modele.transform.SetParent(primitive.transform, false);

            GameObject corps = Forme("Corps", Color.blue);
            corps.transform.SetParent(modele.transform, false);

            GameObject bras = Forme("Bras", Color.blue);
            bras.transform.SetParent(modele.transform, false);

            new TintGroup(primitive).Paint(Color.red);

            // N'en teindre qu'un serait pire que rien : le joueur apprendrait à ne plus regarder.
            Assert.AreEqual(Color.red, TeinteDe(corps));
            Assert.AreEqual(Color.red, TeinteDe(bras));
        }

        [Test]
        public void UnEnnemiEnMorceauxSansModele_GardeLeRepliDAvant()
        {
            GameObject racine = new GameObject("Vaisseau");
            _created.Add(racine);

            GameObject coque = Forme("Coque", Color.green);
            coque.transform.SetParent(racine.transform, false);

            new TintGroup(racine).Paint(Color.red);

            Assert.AreEqual(Color.red, TeinteDe(coque));
        }

        [Test]
        public void UneCouleurMelee_PartDeLaCouleurPropreDeChaqueMorceau()
        {
            GameObject vert = Forme("Vert", Color.green);

            TintGroup groupe = new TintGroup(vert);
            groupe.Blend(Color.red, 0.5f);

            Assert.AreEqual(Color.Lerp(Color.green, Color.red, 0.5f), TeinteDe(vert));
        }

        [Test]
        public void UnObjetRendu_RetrouveSaCouleurPropre()
        {
            GameObject vert = Forme("Vert", Color.green);

            TintGroup groupe = new TintGroup(vert);
            groupe.Paint(Color.red);
            groupe.Reset();

            Assert.AreEqual(Color.green, TeinteDe(vert));
        }

        [Test]
        public void UnObjetSansRienAMontrer_NeFaitRienTomber()
        {
            GameObject vide = new GameObject("Ancrage");
            _created.Add(vide);

            TintGroup groupe = new TintGroup(vide);
            groupe.Paint(Color.red);
            groupe.Reset();

            Assert.IsTrue(groupe.IsEmpty);
        }

        private GameObject Forme(string name, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            _created.Add(go);
            go.name = name;

            // Un matériau à nous plutôt que celui par défaut : la couleur propre doit être connue
            // pour que le mélange soit vérifiable, et le shader d'URP est celui du jeu.
            Material material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            _created.Add(material);
            material.SetColor(s_baseColor, color);
            go.GetComponent<Renderer>().sharedMaterial = material;

            return go;
        }

        private static Color TeinteDe(GameObject go)
        {
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            go.GetComponent<Renderer>().GetPropertyBlock(block);
            return block.GetColor(s_baseColor);
        }
    }
}
