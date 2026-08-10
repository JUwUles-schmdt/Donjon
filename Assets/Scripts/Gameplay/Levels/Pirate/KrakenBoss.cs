using System.Collections.Generic;
using Donjon.Core.Net;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Le kraken : il saisit le navire par le travers et l'écrase de ses bras, un à la fois.
    ///
    /// C'est le gardien qui se combat à l'arme. Il n'a pas de corps à canonner : ce qu'on abat,
    /// ce sont ses tentacules, et le combat se joue donc sur le pont, à portée de coup. L'équipe
    /// alterne entre frapper le bras dressé devant elle et quitter la zone que le suivant vise —
    /// et c'est précisément le rythme que le canon ne sait pas jouer.
    ///
    /// Il n'attaque jamais de deux bras à la fois. Deux annonces simultanées se couvriraient l'une
    /// l'autre, et il ne resterait plus à l'équipe qu'à espérer avoir choisi le bon côté — et c'est
    /// exactement ce que deux machines qui lanceraient chacune un bras produiraient.
    ///
    /// Lui-même n'a ni identité réseau ni pose à répliquer, et c'est délibéré : il tient le navire,
    /// donc il est là où le navire est, et le navire est déjà répliqué. Ce qui a besoin d'une
    /// identité, ce sont ses bras — ce sont eux qu'on abat, et une machine qui les compterait pour
    /// elle-même en verrait tomber d'autres que sa voisine.
    /// </summary>
    public class KrakenBoss : PirateBoss
    {
        [Tooltip("Les bras dressés autour de la coque.")]
        [SerializeField] private List<KrakenTentacle> _tentacles = new List<KrakenTentacle>();

        [Header("Rythme")]
        [Tooltip("Temps entre deux coups de bras.")]
        [SerializeField] private float _secondsBetweenStrikes = 3.5f;

        [Tooltip("Temps de répit à son réveil, avant le premier coup.")]
        [SerializeField] private float _openingDelaySeconds = 2f;

        private float _nextStrikeTime;

        public override string DisplayName => "LE KRAKEN";

        /// <summary>Le niveau attaqué, que les bras interrogent pour entamer la coque.</summary>
        public PirateLevelController LevelController => Level;

        protected override void OnFightBegan()
        {
            _nextStrikeTime = Time.time + _openingDelaySeconds;
        }

        private void Update()
        {
            if (!IsFighting)
            {
                return;
            }

            // Le kraken tient le navire : il le suit au lieu d'être semé, sans quoi la première
            // chose à faire en le voyant serait de remettre les gaz.
            transform.position = ShipPositionFlat();

            // Il suit aussi son cap, faute de quoi un virage ferait passer les bras d'un bord à
            // l'autre — certains dans la coque, les autres hors de portée.
            if (Ship != null)
            {
                transform.rotation = Ship.transform.rotation;
            }

            if (CountAlive() == 0)
            {
                // Constaté partout : les bras sont répliqués, les deux machines en comptent donc le
                // même nombre debout, et n'ont rien à s'annoncer pour tomber d'accord sur sa chute.
                ReportDefeated();
                return;
            }

            // Le choix du bras qui frappe, en revanche, est un tirage : fait deux fois, il lèverait
            // un bras chez l'un pendant qu'un autre se dresse chez son coéquipier.
            if (!NetworkAuthority.IsHost || Time.time < _nextStrikeTime)
            {
                return;
            }

            if (TryStrikeWithOne())
            {
                _nextStrikeTime = Time.time + _secondsBetweenStrikes;
            }
        }

        /// <summary>
        /// Lance un bras au hasard parmi ceux qui sont libres. Tiré au sort et non pris dans
        /// l'ordre : des bras qui frapperaient à tour de rôle s'apprendraient par cœur en deux
        /// tours, et il suffirait alors de faire le tour du pont dans le bon sens.
        /// </summary>
        private bool TryStrikeWithOne()
        {
            List<KrakenTentacle> ready = new List<KrakenTentacle>();

            foreach (KrakenTentacle tentacle in _tentacles)
            {
                if (tentacle != null && tentacle.IsAlive && !tentacle.IsBusy)
                {
                    ready.Add(tentacle);
                }
            }

            if (ready.Count == 0)
            {
                return false;
            }

            return ready[Random.Range(0, ready.Count)].TryStrike();
        }

        private int CountAlive()
        {
            int alive = 0;

            foreach (KrakenTentacle tentacle in _tentacles)
            {
                if (tentacle != null && tentacle.IsAlive)
                {
                    alive++;
                }
            }

            return alive;
        }
    }
}
