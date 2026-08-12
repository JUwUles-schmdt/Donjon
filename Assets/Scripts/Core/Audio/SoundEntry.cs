using System;
using System.Collections.Generic;
using UnityEngine;

namespace Donjon.Core.Audio
{
    /// <summary>
    /// Ce qu'un rôle sonore porte, quand il en porte : ses variantes, sa famille, son volume propre
    /// et sa portée d'atténuation.
    ///
    /// Plusieurs clips par rôle et non un seul : un son de pas rejoué à l'identique s'entend comme
    /// un défaut, bien plus que son absence. Une entrée sans clip n'est pas une erreur — c'est
    /// l'état de départ de tout le catalogue, et il doit rester silencieux, exactement comme une
    /// <see cref="Donjon.Core.Art.ArtEntry"/> sans modèle laisse la primitive.
    /// </summary>
    [Serializable]
    public class SoundEntry
    {
        [Tooltip("Le rôle sonore habillé, tel que SoundRoles le nomme. Ne pas l'inventer.")]
        [SerializeField] private string _role;

        [Tooltip("Les variantes du son. Vide : le rôle reste silencieux.")]
        [SerializeField] private List<AudioClip> _clips = new List<AudioClip>();

        [Tooltip("La molette qui règle ce son parmi d'autres du même genre.")]
        [SerializeField] private SoundFamily _family;

        [Tooltip("Volume propre du rôle, avant celui de sa famille et le maître.")]
        [SerializeField, Range(0f, 1f)] private float _volume = 1f;

        [Tooltip("Distance au-delà de laquelle le son ne s'entend plus.")]
        [SerializeField] private float _range = 20f;

        public SoundEntry()
        {
        }

        public SoundEntry(string role, SoundFamily family = SoundFamily.Decor, params AudioClip[] clips)
        {
            _role = role;
            _family = family;

            if (clips != null && clips.Length > 0)
            {
                _clips = new List<AudioClip>(clips);
            }
        }

        public string Role => _role;

        public IReadOnlyList<AudioClip> Clips => _clips;

        public SoundFamily Family => _family;

        public float Volume => _volume;

        /// <summary>Jamais négative : une portée à zéro éteindrait le son sans le dire.</summary>
        public float Range => _range > 0f ? _range : 1f;

        /// <summary>Vrai quand le rôle n'a rien à jouer.</summary>
        public bool IsSilent => _clips.Count == 0;

        /// <summary>
        /// Tire une variante parmi les clips posés, sans jamais toucher à <c>Random</c> en dur : la
        /// méthode est pure, c'est ce qui la rend testable et déterministe pour un aléa donné.
        /// </summary>
        /// <param name="randomSample">Un tirage dans <c>[0,1)</c>. Un tirage tombant à 1 reste couvert.</param>
        public AudioClip PickVariant(float randomSample)
        {
            if (_clips.Count == 0)
            {
                return null;
            }

            float sample = Mathf.Clamp01(randomSample);
            int index = Mathf.Clamp(Mathf.FloorToInt(sample * _clips.Count), 0, _clips.Count - 1);
            return _clips[index];
        }

        /// <summary>
        /// Reprend tout d'une autre entrée, sauf le rôle. C'est ce qui permet à la fabrique de
        /// refaire la liste des rôles sans perdre ce qui a été posé à la main dessus.
        /// </summary>
        public void Adopt(SoundEntry other)
        {
            if (other == null)
            {
                return;
            }

            _clips = new List<AudioClip>(other._clips);
            _family = other._family;
            _volume = other._volume;
            _range = other._range;
        }
    }
}
