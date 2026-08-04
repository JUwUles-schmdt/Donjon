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
        [SerializeField] private Image _healthFill;
        [SerializeField] private Image _adaptationFill;
        [SerializeField] private TMP_Text _adaptationLabel;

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
