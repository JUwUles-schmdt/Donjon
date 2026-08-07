using Donjon.Core.Combat;
using Donjon.Gameplay.Levels.Alien;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// L'état de l'alien, en haut de l'écran : sa vie, et sous elle ses trois adaptations.
    ///
    /// Les jauges sont superposées parce qu'elles se lisent ensemble : voir la vie descendre de
    /// moins en moins vite pendant qu'une adaptation monte est ce qui fait comprendre, sans aucun
    /// texte d'explication, qu'il faut changer de manière de frapper.
    ///
    /// Les trois natures sont montrées en permanence, et non la seule dont il vient d'encaisser un
    /// coup. Une jauge unique qui change de sujet à chaque changement d'arme retombait à zéro dès
    /// qu'on alternait, et donnait à croire que l'alien oubliait ce qu'il avait appris — alors
    /// qu'il ne l'oublie jamais. Ce qu'on doit lire, c'est laquelle des trois est encore neuve.
    ///
    /// Ce bandeau lit l'alien et rien d'autre, en partie comme en solo. En partie, les chiffres
    /// qu'il y trouve ne sont plus ceux que sa machine a calculés : ils sont ceux que l'hôte a
    /// annoncés, et l'alien les a posés en les recevant. C'est ce qui fait qu'une équipe voit une
    /// seule adaptation monter au lieu de deux moitiés d'adaptation, chacune sur son écran.
    /// </summary>
    public class AlienVitalsHud : MonoBehaviour
    {
        [SerializeField] private AdaptiveAlien _alien;
        [SerializeField] private AlienBossPattern _pattern;

        [Tooltip("Le cadre entier, éteint tant qu'il n'y a pas d'alien à regarder.")]
        [SerializeField] private GameObject _frame;

        [SerializeField] private Image _healthFill;
        [SerializeField] private TMP_Text _actionLabel;

        [Header("Adaptations")]
        [SerializeField] private Image _slashFill;
        [SerializeField] private TMP_Text _slashLabel;
        [SerializeField] private Image _pierceFill;
        [SerializeField] private TMP_Text _pierceLabel;
        [SerializeField] private Image _bluntFill;
        [SerializeField] private TMP_Text _bluntLabel;

        [Header("Couleurs")]
        [Tooltip("La nature dont il vient d'encaisser un coup, mise en avant.")]
        [SerializeField] private Color _activeColor = new Color(1f, 0.85f, 0.4f);

        [SerializeField] private Color _restingColor = new Color(0.75f, 0.78f, 0.82f);

        private void Update()
        {
            // Tout le cadre s'éteint, et non la seule barre de vie. Deux niveaux gardent leur boss
            // hors jeu pendant l'essentiel de la partie — le gardien du colisée derrière ses cinq
            // vagues, le minotaure derrière son dédale — et il ne restait alors du bandeau que ses
            // trois adaptations à zéro, affichées en haut de l'écran d'un niveau où il n'y avait
            // rien à combattre. Un alien vaincu se désactive de la même façon : garder son bandeau
            // laisserait croire qu'il reste quelque chose à frapper.
            bool visible = _alien != null && _alien.isActiveAndEnabled && _alien.IsAlive;

            if (_frame != null)
            {
                _frame.SetActive(visible);
            }

            if (_actionLabel != null)
            {
                _actionLabel.gameObject.SetActive(visible);
            }

            if (!visible)
            {
                return;
            }

            if (_healthFill != null)
            {
                _healthFill.fillAmount = _alien.Health.Ratio;
            }

            Show(DamageType.Tranchant, _slashFill, _slashLabel, "Tranchant");
            Show(DamageType.Percant, _pierceFill, _pierceLabel, "Perçant");
            Show(DamageType.Contondant, _bluntFill, _bluntLabel, "Contondant");

            if (_actionLabel != null)
            {
                _actionLabel.text = ActionLabel();
            }
        }

        /// <summary>
        /// Remplit la jauge d'une nature de coup. Celle qui vient d'encaisser est mise en avant :
        /// les trois se lisent d'un coup d'œil, mais on doit savoir laquelle on est en train de
        /// faire monter.
        /// </summary>
        private void Show(DamageType type, Image fill, TMP_Text label, string caption)
        {
            float resistance = _alien.GetResistance(type);
            bool isActive = _alien.LastDamageType == type;

            if (fill != null)
            {
                // Rapportée au plafond et non à 1 : une jauge qui s'arrêterait aux trois cinquièmes
                // de sa course une fois l'adaptation maximale se lirait comme une jauge en panne.
                fill.fillAmount = _alien.MaxResistance <= 0f ? 0f : resistance / _alien.MaxResistance;
                fill.color = isActive ? _activeColor : _restingColor;
            }

            if (label != null)
            {
                label.text = $"{caption} {Mathf.RoundToInt(resistance * 100f)} %";
                label.color = isActive ? _activeColor : _restingColor;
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
                case AlienBossPattern.Action.AnnonceCoupBas:
                    return "IL FRAPPE LE SOL — écartez-vous";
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
                default:
                    return string.Empty;
            }
        }
    }
}
