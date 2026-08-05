using Donjon.Core.Combat;
using Donjon.Gameplay.Levels.Alien;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// L'état de l'alien, en haut de l'écran : sa vie, et sous elle son adaptation.
    ///
    /// Les deux jauges sont superposées parce qu'elles se lisent ensemble : voir la vie descendre
    /// de moins en moins vite pendant que l'adaptation monte est ce qui fait comprendre, sans
    /// aucun texte d'explication, qu'il faut changer de manière de frapper.
    /// </summary>
    public class AlienVitalsHud : MonoBehaviour
    {
        [SerializeField] private AdaptiveAlien _alien;
        [SerializeField] private AlienBossPattern _pattern;
        [SerializeField] private Image _healthFill;
        [SerializeField] private Image _adaptationFill;
        [SerializeField] private TMP_Text _adaptationLabel;
        [SerializeField] private TMP_Text _actionLabel;

        private void Update()
        {
            // L'alien vaincu se désactive : garder sa dernière barre affichée laisserait croire
            // qu'il reste quelque chose à frapper.
            bool visible = _alien != null && _alien.isActiveAndEnabled && _alien.IsAlive;

            if (_healthFill != null)
            {
                _healthFill.transform.parent.gameObject.SetActive(visible);
            }

            if (!visible)
            {
                return;
            }

            if (_healthFill != null)
            {
                _healthFill.fillAmount = _alien.Health.Ratio;
            }

            float resistance = _alien.GetResistance(_alien.LastDamageType);

            if (_adaptationFill != null)
            {
                // Rapportée au plafond et non à 1 : une jauge qui s'arrêterait au tiers de sa
                // course une fois l'adaptation maximale se lirait comme une jauge en panne.
                _adaptationFill.fillAmount = _alien.MaxResistance <= 0f ? 0f : resistance / _alien.MaxResistance;
            }

            if (_adaptationLabel != null)
            {
                _adaptationLabel.text = $"Adaptation {Label(_alien.LastDamageType)} : {Mathf.RoundToInt(resistance * 100f)} %";
            }

            if (_actionLabel != null)
            {
                _actionLabel.text = ActionLabel();
            }
        }

        /// <summary>
        /// Annonce ce que l'alien s'apprête à faire. Un boss dont les coups spéciaux se voient
        /// venir se combat ; un boss qui frappe sans prévenir se subit. La couleur de l'alien le
        /// dit déjà dans la scène, ce texte le dit à qui regardait ailleurs.
        /// </summary>
        private string ActionLabel()
        {
            if (_pattern == null)
            {
                return string.Empty;
            }

            switch (_pattern.CurrentAction)
            {
                case AlienBossPattern.Action.AnnonceFrappe:
                    return "IL ARME SON COUP";
                case AlienBossPattern.Action.AnnonceBond:
                    return "IL PREND SON ÉLAN — dispersez-vous";
                case AlienBossPattern.Action.Bond:
                    return "IL CHERCHE SA CIBLE";
                case AlienBossPattern.Action.Piquee:
                    return "IL PIQUE — dégagez";
                case AlienBossPattern.Action.AnnonceRuee:
                case AlienBossPattern.Action.Recul:
                case AlienBossPattern.Action.Suspens:
                    return "IL RECULE — dégagez sa ligne";
                case AlienBossPattern.Action.Ruee:
                    return "RUÉE";
                case AlienBossPattern.Action.Repos:
                    return "À DÉCOUVERT — frappez";
                default:
                    return string.Empty;
            }
        }

        private static string Label(DamageType type)
        {
            switch (type)
            {
                case DamageType.Tranchant:
                    return "au tranchant";
                case DamageType.Percant:
                    return "au perçant";
                default:
                    return "au contondant";
            }
        }
    }
}
