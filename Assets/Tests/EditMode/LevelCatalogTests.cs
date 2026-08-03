using System.Collections.Generic;
using Donjon.Core.Levels;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    public class LevelCatalogTests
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
        public void GetByDifficulty_RendUniquementLesNiveauxDuPool()
        {
            LevelCatalog catalog = CreateCatalog(
                CreateLevel("menage", Difficulty.Facile),
                CreateLevel("pirate", Difficulty.Moyen),
                CreateLevel("echecs", Difficulty.Difficile),
                CreateLevel("alien", Difficulty.Difficile));

            IReadOnlyList<LevelDefinition> difficiles = catalog.GetByDifficulty(Difficulty.Difficile);

            Assert.AreEqual(2, difficiles.Count);
            CollectionAssert.AreEquivalent(new[] { "echecs", "alien" }, new[] { difficiles[0].Id, difficiles[1].Id });
        }

        [Test]
        public void GetByDifficulty_RendUneListeVideQuandLePoolEstVide()
        {
            LevelCatalog catalog = CreateCatalog(CreateLevel("menage", Difficulty.Facile));

            IReadOnlyList<LevelDefinition> moyens = catalog.GetByDifficulty(Difficulty.Moyen);

            Assert.IsNotNull(moyens);
            Assert.IsEmpty(moyens);
        }

        [Test]
        public void GetByDifficulty_IgnoreLesEntreesNulles()
        {
            LevelCatalog catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            _created.Add(catalog);
            catalog.Configure(new List<LevelDefinition> { null, CreateLevel("menage", Difficulty.Facile), null });

            IReadOnlyList<LevelDefinition> faciles = catalog.GetByDifficulty(Difficulty.Facile);

            Assert.AreEqual(1, faciles.Count);
            Assert.AreEqual("menage", faciles[0].Id);
        }

        private LevelCatalog CreateCatalog(params LevelDefinition[] levels)
        {
            LevelCatalog catalog = ScriptableObject.CreateInstance<LevelCatalog>();
            _created.Add(catalog);
            catalog.Configure(levels);
            return catalog;
        }

        private LevelDefinition CreateLevel(string id, Difficulty difficulty)
        {
            LevelDefinition level = ScriptableObject.CreateInstance<LevelDefinition>();
            _created.Add(level);
            level.Configure(id, id, difficulty, id);
            return level;
        }
    }
}
