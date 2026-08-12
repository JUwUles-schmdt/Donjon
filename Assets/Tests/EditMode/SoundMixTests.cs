using Donjon.Core.Audio;
using NUnit.Framework;

namespace Donjon.Tests.EditMode
{
    /// <summary>
    /// Trois molettes, pas une par son : ces tests vérifient qu'elles ne débordent jamais l'une sur
    /// l'autre, que le produit reste dans les bornes, et que le maître à zéro fait taire tout le
    /// monde — le critère d'acceptation que la spec pose noir sur blanc.
    /// </summary>
    public class SoundMixTests
    {
        [Test]
        public void UnVolumeDeFamille_ResteBorneEntreZeroEtUn()
        {
            SoundMix mix = new SoundMix();

            mix.SetVolume(SoundFamily.Geste, 4f);
            Assert.AreEqual(1f, mix.VolumeOf(SoundFamily.Geste));

            mix.SetVolume(SoundFamily.Geste, -2f);
            Assert.AreEqual(0f, mix.VolumeOf(SoundFamily.Geste));
        }

        [Test]
        public void LeVolumeMaitre_ResteBorneEntreZeroEtUn()
        {
            SoundMix mix = new SoundMix { Master = 3f };
            Assert.AreEqual(1f, mix.Master);

            mix.Master = -1f;
            Assert.AreEqual(0f, mix.Master);
        }

        [Test]
        public void LeVolumeResultant_EstLeProduitDesTrois()
        {
            SoundMix mix = new SoundMix { Master = 0.5f };
            mix.SetVolume(SoundFamily.Creature, 0.5f);

            Assert.AreEqual(0.5f * 0.5f * 0.8f, mix.Volume(SoundFamily.Creature, 0.8f), 0.0001f);
        }

        [Test]
        public void BaisserUneFamille_NeChangeRienAuxAutres()
        {
            SoundMix mix = new SoundMix();
            float creatureAvant = mix.Volume(SoundFamily.Creature, 1f);
            float decorAvant = mix.Volume(SoundFamily.Decor, 1f);

            mix.SetVolume(SoundFamily.Geste, 0f);

            Assert.AreEqual(0f, mix.Volume(SoundFamily.Geste, 1f));
            Assert.AreEqual(creatureAvant, mix.Volume(SoundFamily.Creature, 1f));
            Assert.AreEqual(decorAvant, mix.Volume(SoundFamily.Decor, 1f));
        }

        [Test]
        public void LeMaitreAZero_FaitTaireTouteLesFamilles()
        {
            SoundMix mix = new SoundMix { Master = 0f };

            Assert.AreEqual(0f, mix.Volume(SoundFamily.Geste, 1f));
            Assert.AreEqual(0f, mix.Volume(SoundFamily.Creature, 1f));
            Assert.AreEqual(0f, mix.Volume(SoundFamily.Decor, 1f));
            Assert.AreEqual(0f, mix.Volume(SoundFamily.Interface, 1f));
        }
    }
}
