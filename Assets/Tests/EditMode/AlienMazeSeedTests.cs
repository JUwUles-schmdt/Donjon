using System.Collections.Generic;
using System.Text;
using Donjon.Gameplay.Levels.Alien;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Ce que le dédale doit à une partie à plusieurs : la même graine, le même plan.
    ///
    /// C'est la seule chose qui circule entre deux machines à propos du dédale — quatre octets — et
    /// tout le reste en est reproduit. Un générateur qui ne rendrait pas exactement le même tracé
    /// pour la même graine ne ferait pas un dédale un peu différent : il enfermerait un équipier
    /// derrière un mur que l'autre ne voit pas, et le niveau deviendrait injouable à deux sans que
    /// rien ne signale la panne.
    ///
    /// Le tracé est lu sur les murs posés dans la scène, et non sur un état interne exposé pour
    /// l'occasion : c'est ce que l'équipe traverse qui doit concorder, pas un tableau de booléens.
    /// </summary>
    public class AlienMazeSeedTests
    {
        private readonly List<GameObject> _built = new List<GameObject>();

        [TearDown]
        public void TearDown()
        {
            foreach (GameObject go in _built)
            {
                Object.DestroyImmediate(go);
            }

            _built.Clear();
        }

        [Test]
        public void LaMemeGraine_DonneLeMemeTrace()
        {
            Assert.AreEqual(Tracer(20260807), Tracer(20260807));
        }

        [Test]
        public void DeuxGrainesDifferentes_DonnentDeuxTraces()
        {
            Assert.AreNotEqual(Tracer(1), Tracer(2));
        }

        /// <summary>
        /// La même graine reste la même graine d'un dédale à l'autre : la chasse de l'alien et le
        /// dédale aux coffres partagent ce générateur, à deux tailles différentes, et l'un ne doit
        /// pas dépendre de ce que l'autre a tiré avant lui.
        /// </summary>
        [Test]
        public void UnDedaleTireAvantUnAutre_NeChangeRienAuSien()
        {
            string seul = Tracer(4242);

            Tracer(99);
            string apresUnAutre = Tracer(4242);

            Assert.AreEqual(seul, apresUnAutre);
        }

        /// <summary>
        /// Creuse un dédale et rend la signature de ce qu'il a posé : un mur par ligne, avec sa
        /// place et ses dimensions. Un dédale neuf à chaque appel, le générateur effaçant le
        /// précédent par une destruction différée dont l'éditeur ne veut pas hors du jeu.
        /// </summary>
        private string Tracer(int graine)
        {
            GameObject go = new GameObject("Maze");
            _built.Add(go);

            AlienMaze maze = go.AddComponent<AlienMaze>();
            maze.Generate(graine);

            Assert.IsTrue(maze.IsBuilt, "le dédale n'a pas été creusé");

            StringBuilder trace = new StringBuilder();

            foreach (Transform piece in go.transform)
            {
                trace
                    .Append(piece.localPosition.ToString("F3"))
                    .Append(' ')
                    .Append(piece.localScale.ToString("F3"))
                    .Append('\n');
            }

            return trace.ToString();
        }
    }
}
