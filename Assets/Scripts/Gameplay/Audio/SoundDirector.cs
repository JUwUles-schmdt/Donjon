using Donjon.Core.Audio;
using UnityEngine;

namespace Donjon.Gameplay.Audio
{
    /// <summary>
    /// Le seul endroit du jeu qui joue quelque chose : résout un rôle sonore en clip, et le pose
    /// dans le monde, ou pas, selon ce que le catalogue en sait.
    ///
    /// Posé une fois par scène par le montage, sur le modèle des singletons de scène du dépôt
    /// (<see cref="Donjon.Core.Flow.GameFlowController"/>) — sauf que celui-ci n'appelle jamais
    /// <c>DontDestroyOnLoad</c> : le directeur vit et meurt avec sa scène, une nouvelle instance
    /// prenant la suite à chaque changement.
    ///
    /// Un vivier d'<see cref="AudioSource"/> de taille fixe, réemployé en rond, plutôt qu'un
    /// <c>GameObject</c> instancié par son : une salle de rats en produirait des dizaines par
    /// seconde, et le ramasse-miettes s'en apercevrait bien avant le joueur.
    /// </summary>
    [DisallowMultipleComponent]
    public class SoundDirector : MonoBehaviour
    {
        /// <summary>
        /// Le nombre de sources tenues en réserve. Volontairement fixe et modeste : ni les combats
        /// ni les salles de ce jeu n'ont besoin de plus de sons distincts au même instant, et un
        /// vivier plus grand ne ferait que réserver des composants qui ne serviraient jamais.
        /// </summary>
        private const int PoolSize = 16;

        [Tooltip("Le catalogue rôle -> clips. Rechargé après l'ouverture de la scène, jamais transporté.")]
        [SerializeField] private SoundCatalog _catalog;

        private readonly SoundMix _mix = new SoundMix();
        private AudioSource[] _pool;
        private int _nextSource;

        /// <summary>
        /// L'instance de la scène courante, ou <c>null</c> tant qu'aucun directeur n'y est posé.
        ///
        /// Chaque appelant doit survivre à cette absence : une scène montée sans directeur — un
        /// test, une scène oubliée — ne doit jamais faire tomber ce qui demande un son. D'où l'usage
        /// systématique de <c>SoundDirector.Instance?.Play(...)</c> aux points d'appel, jamais
        /// <c>SoundDirector.Instance.Play(...)</c>.
        /// </summary>
        public static SoundDirector Instance { get; private set; }

        /// <summary>Les molettes de volume de cette scène.</summary>
        public SoundMix Mix => _mix;

        /// <summary>Le catalogue en vigueur. Assigné par le montage après l'ouverture de la scène.</summary>
        public SoundCatalog Catalog
        {
            get => _catalog;
            set => _catalog = value;
        }

        private void Awake()
        {
            Instance = this;
            BuildPool();
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }
        }

        /// <summary>Joue un rôle à un endroit du monde : atténué par la distance, orienté depuis là.</summary>
        public void Play(string role, Vector3 position, string fallbackRole = null)
        {
            PlayResolved(ResolveClip(role, fallbackRole, out SoundEntry entry), entry, position, true);
        }

        /// <summary>
        /// Joue un rôle sans lieu : la boutique, la fin d'un niveau — rien dans le monde ne l'a
        /// produit, il n'y a donc rien à atténuer ni à situer.
        /// </summary>
        public void Play(string role, string fallbackRole = null)
        {
            PlayResolved(ResolveClip(role, fallbackRole, out SoundEntry entry), entry, Vector3.zero, false);
        }

        /// <summary>
        /// Le rôle demandé d'abord, son repli ensuite si le premier n'a rien à jouer — c'est ce qui
        /// permettrait un jour à une créature de miser sur son propre cri avant de retomber sur son
        /// générique, sans qu'aucun code appelant n'ait à connaître les deux catalogues. Rôle
        /// inconnu ou sans clip, aux deux étages : silence, jamais de journal — c'est l'état ordinaire
        /// du catalogue, et une plainte par pas noierait la console.
        /// </summary>
        private AudioClip ResolveClip(string role, string fallbackRole, out SoundEntry entry)
        {
            entry = null;

            if (_catalog == null)
            {
                return null;
            }

            if (_catalog.TryGet(role, out SoundEntry direct) && !direct.IsSilent)
            {
                entry = direct;
                return direct.PickVariant(Random.value);
            }

            if (!string.IsNullOrEmpty(fallbackRole)
                && _catalog.TryGet(fallbackRole, out SoundEntry fallback)
                && !fallback.IsSilent)
            {
                entry = fallback;
                return fallback.PickVariant(Random.value);
            }

            return null;
        }

        private void PlayResolved(AudioClip clip, SoundEntry entry, Vector3 position, bool spatial)
        {
            if (clip == null || entry == null)
            {
                return;
            }

            AudioSource source = NextSource();

            if (source == null)
            {
                return;
            }

            source.transform.position = position;
            source.clip = clip;
            source.spatialBlend = spatial ? 1f : 0f;
            source.maxDistance = entry.Range;
            source.volume = _mix.Volume(entry.Family, entry.Volume);
            source.Play();
        }

        /// <summary>La source suivante du vivier, en rond : elle coupe ce qu'elle jouait, s'il restait quelque chose.</summary>
        private AudioSource NextSource()
        {
            if (_pool == null || _pool.Length == 0)
            {
                return null;
            }

            AudioSource source = _pool[_nextSource];
            _nextSource = (_nextSource + 1) % _pool.Length;
            return source;
        }

        private void BuildPool()
        {
            _pool = new AudioSource[PoolSize];

            for (int i = 0; i < PoolSize; i++)
            {
                GameObject holder = new GameObject($"Source{i}");
                holder.transform.SetParent(transform, false);

                AudioSource source = holder.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.rolloffMode = AudioRolloffMode.Linear;
                _pool[i] = source;
            }
        }
    }
}
