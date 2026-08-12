using System;

namespace Donjon.Core.Audio
{
    /// <summary>
    /// Le volume qui résulte d'une famille, en C# pur — sans <c>UnityEngine</c> au-delà des types
    /// de valeur, pour rester vérifiable par les tests en mode édition sans ouvrir l'éditeur.
    ///
    /// Porte un volume maître et un volume par famille, tous bornés à <c>[0,1]</c>. Régler une
    /// famille ne doit rien changer aux autres — c'est le critère d'acceptation de la spec — et le
    /// maître à zéro doit tout faire taire, quels que soient les réglages de famille.
    /// </summary>
    [Serializable]
    public sealed class SoundMix
    {
        private float _master = 1f;
        private readonly float[] _families;

        public SoundMix()
        {
            int count = Enum.GetValues(typeof(SoundFamily)).Length;
            _families = new float[count];

            for (int i = 0; i < _families.Length; i++)
            {
                _families[i] = 1f;
            }
        }

        /// <summary>Le volume maître, appliqué par-dessus toutes les familles.</summary>
        public float Master
        {
            get => _master;
            set => _master = Clamp(value);
        }

        /// <summary>Le volume d'une famille, indépendant de celui des autres.</summary>
        public float VolumeOf(SoundFamily family)
        {
            return _families[Index(family)];
        }

        /// <summary>Règle une famille sans toucher aux autres.</summary>
        public void SetVolume(SoundFamily family, float volume)
        {
            _families[Index(family)] = Clamp(volume);
        }

        /// <summary>
        /// Le volume final d'un son de ce rôle : le volume propre du rôle, multiplié par celui de sa
        /// famille, multiplié par le maître — borné à <c>[0,1]</c>.
        /// </summary>
        public float Volume(SoundFamily family, float roleVolume)
        {
            return Clamp(Clamp(roleVolume) * VolumeOf(family) * _master);
        }

        private static int Index(SoundFamily family)
        {
            return (int)family;
        }

        private static float Clamp(float value)
        {
            if (value < 0f)
            {
                return 0f;
            }

            return value > 1f ? 1f : value;
        }
    }
}
