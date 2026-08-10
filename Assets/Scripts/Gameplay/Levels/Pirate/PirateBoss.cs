using System;
using Donjon.Gameplay.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Ce que l'équipe trouve en arrivant : un adversaire qui garde la zone d'arrivée, et sans
    /// lequel la traversée s'achevait par le simple fait d'y être parvenu.
    ///
    /// Trois gardiens possibles, tirés au sort, et rien de commun dans leur façon de se battre :
    /// l'un se frappe à l'arme, l'autre se canonne et s'esquive, le troisième déverse du monde sur
    /// le pont. C'est ce qui fait qu'une seconde traversée ne se prépare pas comme la première —
    /// l'équipe ne sait pas, en partant, si elle aura besoin de son canon ou de ses lames.
    ///
    /// Le contrôleur du niveau ne connaît que cette classe : il en réveille un et attend sa chute.
    /// Ajouter un quatrième gardien ne lui demandera pas une ligne.
    ///
    /// Le tirage n'a lieu qu'une fois, mais le réveil, lui, a lieu partout : le contrôleur annonce
    /// lequel des trois est entré, et chaque machine ouvre le sien. Ce qui suit — la ronde, les
    /// bras, les spectres — n'est décidé que là où la créature est simulée, et le reste des écrans
    /// le reçoit par la pose et par le canal, comme pour n'importe quel ennemi.
    /// </summary>
    public abstract class PirateBoss : MonoBehaviour
    {
        private PirateLevelController _level;
        private ShipController _ship;
        private bool _isFighting;

        /// <summary>Émis quand le gardien tombe, une seule fois.</summary>
        public event Action<PirateBoss> Defeated;

        /// <summary>Le nom sous lequel il s'annonce.</summary>
        public abstract string DisplayName { get; }

        public bool IsFighting => _isFighting;

        protected PirateLevelController Level => _level;

        protected ShipController Ship => _ship;

        /// <summary>
        /// Réveille le gardien. Il dort dans la scène jusque-là : monter les trois et n'en allumer
        /// qu'un coûte moins qu'instancier celui qu'on a tiré, et laisse les trois inspectables.
        /// </summary>
        public void BeginFight(PirateLevelController level, ShipController ship)
        {
            if (_isFighting)
            {
                return;
            }

            _level = level;
            _ship = ship;
            _isFighting = true;
            gameObject.SetActive(true);

            // Les points de vie suivent l'effectif, et ils le suivent ici : le gardien s'éveille
            // une fois l'équipe arrivée, c'est-à-dire au seul moment où l'on sait combien elle est.
            // Tout ce qui porte des points de vie sous lui compte — un kraken n'est que ses bras.
            foreach (EnemyHealth health in GetComponentsInChildren<EnemyHealth>(true))
            {
                health.ApplyTeamScaling();
            }

            OnFightBegan();
        }

        /// <summary>Ce que le gardien met en place à son réveil.</summary>
        protected abstract void OnFightBegan();

        /// <summary>Signale sa chute. Le niveau n'est gagné qu'à ce moment-là.</summary>
        protected void ReportDefeated()
        {
            if (!_isFighting)
            {
                return;
            }

            _isFighting = false;
            Defeated?.Invoke(this);
        }

        /// <summary>La position du navire au ras de l'eau, autour de laquelle tout gardien manœuvre.</summary>
        protected Vector3 ShipPositionFlat()
        {
            if (_ship == null)
            {
                return Vector3.zero;
            }

            Vector3 position = _ship.transform.position;
            position.y = 0f;
            return position;
        }
    }
}
