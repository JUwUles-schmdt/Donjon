using Donjon.Gameplay.Player;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Le venin du rat toxique : ce qu'il retire, sur combien de temps, et ce qui arrive quand on
    /// se fait mordre plusieurs fois.
    ///
    /// C'est le premier mal du jeu qui ne se règle pas en reculant, et le seul dont on ne peut pas
    /// juger à l'œil : deux morsures qui allongent la durée et deux morsures qui l'intensifient
    /// donnent la même barre qui descend, et l'on ne s'apercevrait de la différence qu'au bout
    /// d'une minute passée à regarder mourir un joueur qui ne peut plus rien y faire.
    /// </summary>
    public class PlayerPoisonTests
    {
        private GameObject _go;
        private PlayerHealth _health;
        private PlayerPoison _poison;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("Joueur");
            _health = _go.AddComponent<PlayerHealth>();
            _poison = _go.AddComponent<PlayerPoison>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_go);
        }

        [Test]
        public void SansMorsure_RienNeDescend()
        {
            float avant = _health.Health.Current;

            Courir(5f);

            Assert.AreEqual(avant, _health.Health.Current, 0.001f);
            Assert.IsFalse(_poison.IsPoisoned);
        }

        [Test]
        public void UneMorsure_RetireCeQuElleAnnonceSurSaDuree()
        {
            float avant = _health.Health.Current;

            _poison.Apply(12f, 6f);
            Courir(6f);

            // À un cran près : le dernier tombe au moment où le venin s'éteint, et l'ordre des deux
            // dépend du pas de simulation. Ce qui est vérifié ici est l'ordre de grandeur, pas la
            // dernière décimale.
            Assert.AreEqual(12f, avant - _health.Health.Current, 1.5f);
        }

        [Test]
        public void PendantQuIlCourt_LeJoueurEstAnnonceEmpoisonne()
        {
            _poison.Apply(12f, 6f);

            Assert.IsTrue(_poison.IsPoisoned);

            Courir(7f);

            Assert.IsFalse(_poison.IsPoisoned);
        }

        /// <summary>
        /// La règle qui rend une nuée de rats toxiques dangereuse sur le moment sans condamner
        /// celui qu'elle a mordu : deux morsures font mal deux fois plus vite, pas deux fois plus
        /// longtemps.
        /// </summary>
        [Test]
        public void DeuxMorsures_IntensifientLeVeninSansAllongerSaDuree()
        {
            _poison.Apply(12f, 6f);
            float apresUne = _poison.DamagePerSecond;

            _poison.Apply(12f, 6f);

            Assert.AreEqual(apresUne * 2f, _poison.DamagePerSecond, 0.001f);
            Assert.AreEqual(6f, _poison.SecondsLeft, 0.001f);
        }

        /// <summary>
        /// La durée se recharge et ne s'ajoute pas : quel que soit le nombre de morsures, le venin
        /// s'arrête au plus tard une durée après la dernière.
        /// </summary>
        [Test]
        public void UneMorsureTardive_RechargeLaDureeSansLaCumuler()
        {
            _poison.Apply(12f, 6f);
            Courir(4f);

            _poison.Apply(12f, 6f);

            Assert.AreEqual(6f, _poison.SecondsLeft, 0.001f);
        }

        /// <summary>
        /// La relève dissipe le venin. Sans cela, un joueur qu'on vient de remettre debout
        /// retomberait dans les secondes qui suivent sans que personne ne l'ait touché, et le geste
        /// de son coéquipier n'aurait servi à rien.
        /// </summary>
        [Test]
        public void LeVeninDissipe_NeRetirePlusRien()
        {
            _poison.Apply(50f, 6f);
            _poison.Clear();

            float avant = _health.Health.Current;
            Courir(6f);

            Assert.AreEqual(avant, _health.Health.Current, 0.001f);
            Assert.IsFalse(_poison.IsPoisoned);
        }

        [Test]
        public void UneMorsureSansDegatOuSansDuree_NEmpoisonnePas()
        {
            _poison.Apply(0f, 6f);
            _poison.Apply(12f, 0f);

            Assert.IsFalse(_poison.IsPoisoned);
        }

        /// <summary>Fait courir le venin pour une durée, par pas de simulation d'un dixième.</summary>
        private void Courir(float seconds)
        {
            int steps = Mathf.RoundToInt(seconds / 0.1f);

            for (int i = 0; i < steps; i++)
            {
                _poison.Tick(0.1f);
            }
        }
    }
}
