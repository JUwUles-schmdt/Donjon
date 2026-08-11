using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Levels.Hunt;
using NUnit.Framework;
using UnityEngine;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// L'ascendant d'un alpha sur la cave : qui est mené, et à partir de quand on ne l'est plus.
    ///
    /// C'est la règle qui décide si le niveau est une chasse ou un combat, et elle ne se lit nulle
    /// part en jouant : un rat commun qui reste fuyard alors qu'un alpha est à dix pas ne se
    /// distingue pas d'un rat commun ordinaire. On ne s'en apercevrait qu'en trouvant le niveau
    /// « bizarrement facile », ce qui n'est pas un constat sur lequel on peut corriger quoi que ce
    /// soit.
    /// </summary>
    public class RatPackTests
    {
        private GameObject _alpha;

        [SetUp]
        public void SetUp()
        {
            _alpha = new GameObject("Alpha");
            _alpha.AddComponent<EnemyHealth>();
        }

        [TearDown]
        public void TearDown()
        {
            // Le registre est statique et survit à l'objet : un alpha qu'on oublierait de retirer
            // mènerait encore la meute du test suivant.
            RatPack.Forget(_alpha.GetComponent<Rat>());
            Object.DestroyImmediate(_alpha);
        }

        /// <summary>
        /// Le cas courant : deux visites sur trois n'ont pas d'alpha, et la cave y est ce qu'elle a
        /// toujours été — des bêtes qui détalent et ne rendent pas de coup.
        /// </summary>
        [Test]
        public void SansAucunAlpha_PersonneNEstMene()
        {
            Assert.IsFalse(RatPack.IsLed(Vector3.zero));
        }

        [Test]
        public void UnAlphaAPortee_MeneCeQuiLEntoure()
        {
            Rat alpha = Poser(Vector3.zero);

            Assert.IsTrue(RatPack.IsLed(new Vector3(0f, 0f, alpha.RallyRadius - 1f)));
        }

        /// <summary>
        /// Sa portée est bornée, et c'est ce qui donne son intérêt à savoir où il se trouve : un
        /// ascendant qui couvrirait la cave entière rendrait sa position sans importance.
        /// </summary>
        [Test]
        public void AuDelaDeSaPortee_PlusPersonneNEstMene()
        {
            Rat alpha = Poser(Vector3.zero);

            Assert.IsFalse(RatPack.IsLed(new Vector3(0f, 0f, alpha.RallyRadius + 1f)));
        }

        /// <summary>
        /// La hauteur ne compte pas. La cave est de plain-pied, mais un rat posé au ras du sol et un
        /// alpha dont le centre est plus haut ne doivent pas se croire éloignés pour autant.
        /// </summary>
        [Test]
        public void LaHauteurNeComptePasDansSaPortee()
        {
            Poser(new Vector3(0f, 6f, 0f));

            Assert.IsTrue(RatPack.IsLed(Vector3.zero));
        }

        /// <summary>
        /// La règle qui fait de l'alpha une cible et non un rat de plus : l'abattre désamorce tout
        /// ce qu'il entraînait, sans qu'aucun ordre n'ait à circuler.
        /// </summary>
        [Test]
        public void UnAlphaAbattu_NeMenePlusPersonne()
        {
            Rat alpha = Poser(Vector3.zero);
            Assert.IsTrue(RatPack.IsLed(Vector3.zero));

            Abattre(alpha);

            Assert.IsFalse(RatPack.IsLed(Vector3.zero));
        }

        /// <summary>
        /// Retiré du registre — emporté par un changement de scène plutôt qu'abattu — il ne mène
        /// pas davantage. Les deux se valent : ce qui compte est qu'il ne soit plus là.
        /// </summary>
        [Test]
        public void UnAlphaRetireDuRegistre_NeMenePlusPersonne()
        {
            Rat alpha = Poser(Vector3.zero);

            RatPack.Forget(alpha);

            Assert.IsFalse(RatPack.IsLed(Vector3.zero));
        }

        [Test]
        public void UnMemeAlphaInscritDeuxFois_NeCompteQuUneFois()
        {
            Rat alpha = Poser(Vector3.zero);
            RatPack.Register(alpha);

            Assert.AreEqual(1, RatPack.Alphas.Count);
        }

        /// <summary>Pose un alpha au registre et rend sa conduite.</summary>
        private Rat Poser(Vector3 position)
        {
            _alpha.transform.position = position;
            Rat alpha = _alpha.GetComponent<Rat>();

            if (alpha == null)
            {
                alpha = _alpha.AddComponent<Rat>();
            }

            RatPack.Register(alpha);
            return alpha;
        }

        /// <summary>Vide sa réserve de points de vie, ce qui est tout ce que le registre regarde.</summary>
        private static void Abattre(Rat alpha)
        {
            EnemyHealth health = alpha.GetComponent<EnemyHealth>();
            health.TakeDamage(new Donjon.Core.Combat.DamageInfo(health.Health.Max, null, false));
        }
    }
}
