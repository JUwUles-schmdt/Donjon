using System.Collections.Generic;

namespace Donjon.Core.Net
{
    /// <summary>
    /// Le hasard de la partie : une suite de tirages que toutes les machines produisent à
    /// l'identique, parce qu'elles partent de la même graine.
    ///
    /// C'est l'autre façon de mettre deux joueurs d'accord, à côté du canal de messages, et de loin
    /// la moins chère : là où répliquer le tracé d'un dédale demanderait de transmettre chacune de
    /// ses cases, une graine tient dans quatre octets envoyés une fois pour la partie entière. Tout
    /// ce qui peut être <b>reproduit</b> plutôt que transmis doit l'être.
    ///
    /// La contrepartie est stricte : les deux machines doivent puiser dans la suite au même moment,
    /// dans le même ordre et le même nombre de fois. Un tirage fait chez l'un et pas chez l'autre
    /// décale tout ce qui suit. D'où la suite <b>par niveau</b> : chaque niveau puise dans la sienne,
    /// et un décalage survenu dans l'un ne contamine pas le suivant.
    ///
    /// L'algorithme est écrit ici plutôt qu'emprunté à <c>UnityEngine.Random</c> pour la même raison :
    /// celui d'Unity est un état global que n'importe quel effet visuel peut faire avancer entre deux
    /// tirages du jeu, et rien ne garantit qu'il tire pareil d'une version du moteur à l'autre.
    /// </summary>
    public sealed class SessionRandom
    {
        // SplitMix64 : un pas d'addition et trois brassages, sans état caché ni table. Court à
        // écrire, donc court à vérifier, et surtout défini au bit près — c'est la seule propriété
        // qui compte quand deux machines doivent tomber d'accord.
        private const ulong Gamma = 0x9E3779B97F4A7C15UL;
        private const ulong Mix1 = 0xBF58476D1CE4E5B9UL;
        private const ulong Mix2 = 0x94D049BB133111EBUL;

        /// <summary>Ce par quoi on divise pour ramener un tirage entre zéro et un.</summary>
        private const float UnitScale = 1f / 16777216f;

        private static SessionRandom s_level;
        private static int s_seed;
        private static bool s_hasSeed;

        /// <summary>Combien de niveaux ont été lancés depuis le début de la partie.</summary>
        private static int s_levelCount;

        private ulong _state;

        public SessionRandom(int seed)
        {
            _state = unchecked((ulong)seed);
        }

        /// <summary>La graine de la partie, telle que l'hôte l'a tirée.</summary>
        public static int Seed => s_seed;

        /// <summary>Vrai une fois la graine connue de cette machine.</summary>
        public static bool HasSeed => s_hasSeed;

        /// <summary>
        /// La suite du niveau en cours. Existe toujours, même sans graine reçue ni niveau lancé :
        /// une scène ouverte seule dans l'éditeur doit pouvoir tirer au sort comme avant.
        /// </summary>
        public static SessionRandom Level => s_level ??= new SessionRandom(Derive(s_seed, 0, 0));

        /// <summary>
        /// Adopte la graine de la partie. Chez l'hôte elle vient d'être tirée, chez un client elle
        /// arrive par le canal ; le niveau en cours repart de zéro dans les deux cas, sans quoi il
        /// continuerait sur la suite d'avant.
        /// </summary>
        public static void UseSeed(int seed)
        {
            s_seed = seed;
            s_hasSeed = true;
            s_levelCount = 0;
            s_level = null;
        }

        /// <summary>
        /// Ouvre la suite d'un niveau, dérivée de la graine de partie, de l'identité du niveau et du
        /// rang auquel il est lancé.
        ///
        /// Le rang compte : sans lui, retrouver la même chasse aux rats deux fois de suite donnerait
        /// deux fois exactement la même vague, aux mêmes places. Il est le même sur toutes les
        /// machines parce que les niveaux sont lancés par l'hôte, et que chacune en voit donc la même
        /// succession.
        /// </summary>
        public static void BeginLevel(string levelId)
        {
            s_levelCount++;
            s_level = new SessionRandom(Derive(s_seed, Hash(levelId), s_levelCount));
        }

        /// <summary>Un entier entre zéro et la borne, celle-ci exclue. Rend zéro sur une borne nulle.</summary>
        public int Next(int maxExclusive)
        {
            if (maxExclusive <= 0)
            {
                return 0;
            }

            return (int)(NextBits() % (ulong)maxExclusive);
        }

        /// <summary>Un entier de la borne basse incluse à la borne haute exclue, comme celui d'Unity.</summary>
        public int Range(int minInclusive, int maxExclusive)
        {
            return maxExclusive <= minInclusive ? minInclusive : minInclusive + Next(maxExclusive - minInclusive);
        }

        /// <summary>Un flottant entre zéro inclus et un exclu.</summary>
        public float NextFloat()
        {
            // Vingt-quatre bits pris en haut du tirage : c'est tout ce qu'un flottant simple sait
            // garder, et les bits de poids faible d'un générateur sont toujours les plus pauvres.
            return (NextBits() >> 40) * UnitScale;
        }

        /// <summary>Un flottant entre deux bornes, comme celui d'Unity.</summary>
        public float Range(float min, float max)
        {
            return max <= min ? min : min + NextFloat() * (max - min);
        }

        /// <summary>Vrai avec la probabilité donnée, de zéro à un.</summary>
        public bool Chance(float probability)
        {
            return NextFloat() < probability;
        }

        /// <summary>Un élément au hasard. Rend le défaut du type sur une liste vide.</summary>
        public T Pick<T>(IReadOnlyList<T> items)
        {
            if (items == null || items.Count == 0)
            {
                return default;
            }

            return items[Next(items.Count)];
        }

        /// <summary>
        /// Mêle la graine de partie, le niveau et son rang en une graine de niveau. Les trois sont
        /// brassés plutôt qu'additionnés : deux niveaux dont les identifiants ne diffèrent que d'une
        /// lettre donneraient sinon deux suites voisines, et l'un annoncerait ce que l'autre va
        /// tirer.
        /// </summary>
        private static int Derive(int seed, int levelHash, int rank)
        {
            unchecked
            {
                ulong mixed = (ulong)(uint)seed;
                mixed = Scramble(mixed + Gamma * (ulong)(uint)levelHash);
                mixed = Scramble(mixed + Gamma * (ulong)(uint)rank);
                return (int)(uint)mixed;
            }
        }

        /// <summary>
        /// Le condensé d'un identifiant de niveau. Écrit à la main plutôt que pris de
        /// <c>string.GetHashCode</c> : celui du moteur peut changer d'une exécution à l'autre, et
        /// deux machines n'en tireraient pas le même dédale.
        /// </summary>
        private static int Hash(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return 0;
            }

            unchecked
            {
                uint hash = 2166136261u;

                foreach (char character in value)
                {
                    hash = (hash ^ character) * 16777619u;
                }

                return (int)hash;
            }
        }

        private ulong NextBits()
        {
            unchecked
            {
                _state += Gamma;
                return Scramble(_state);
            }
        }

        private static ulong Scramble(ulong value)
        {
            unchecked
            {
                ulong mixed = (value ^ (value >> 30)) * Mix1;
                mixed = (mixed ^ (mixed >> 27)) * Mix2;
                return mixed ^ (mixed >> 31);
            }
        }
    }
}
