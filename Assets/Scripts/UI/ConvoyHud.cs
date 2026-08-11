using Donjon.Gameplay.Levels.Convoy;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Le bandeau du convoi : la route en haut de l'écran, et la charrette qui la remonte.
    ///
    /// Une barre de progression plutôt qu'un compteur de mètres. Ce que l'équipe a besoin de savoir
    /// tient en une image — combien il reste, et si ça avance — et une jauge le dit sans qu'on ait
    /// à lire un chiffre au milieu d'une mêlée. Le repère qui la parcourt est la charrette
    /// elle-même : on suit du regard un objet qui progresse, pas un pourcentage qui monte.
    ///
    /// La structure, elle, est affichée au-dessus de la charrette et non ici. Ce sont deux
    /// questions différentes — « où en est-on » se lit d'un coup d'œil en l'air, « est-ce qu'elle
    /// tient » se lit en la regardant, c'est-à-dire à l'endroit où l'on se bat.
    /// </summary>
    public class ConvoyHud : MonoBehaviour
    {
        [SerializeField] private ConvoyLevelController _level;

        [Header("Route")]
        [SerializeField] private RectTransform _track;
        [SerializeField] private RectTransform _marker;
        [SerializeField] private Image _travelled;

        [Tooltip("Le pourcentage parcouru, écrit au bout de la piste. Facultatif.")]
        [SerializeField] private TMP_Text _percentLabel;

        [Header("Vagues")]
        [SerializeField] private TMP_Text _waveLabel;

        [Tooltip("Ce qui s'allume quand la charrette est tenue à l'arrêt.")]
        [SerializeField] private TMP_Text _holdLabel;

        private void Update()
        {
            if (_level == null)
            {
                return;
            }

            float progress = _level.Progress;

            if (_travelled != null)
            {
                _travelled.fillAmount = progress;
            }

            // Le repère glisse le long de la piste, d'un bout à l'autre : sa position est celle de
            // la charrette rapportée à la longueur de la route, et non une largeur de barre.
            if (_marker != null && _track != null)
            {
                float width = _track.rect.width;
                _marker.anchoredPosition = new Vector2(Mathf.Lerp(0f, width, progress), _marker.anchoredPosition.y);
            }

            // Le chiffre à côté de la jauge, et non à sa place. Une barre dit « ça avance » d'un
            // coup d'œil et ne dit jamais de combien : à mi-course, deux équipes qui n'ont pas la
            // même idée de la longueur de la route lisent la même image. Le pourcentage tranche, et
            // c'est lui qu'on regarde quand on décide de tenir un dernier assaut ou de pousser.
            if (_percentLabel != null)
            {
                _percentLabel.text = $"{Mathf.FloorToInt(progress * 100f)} %";
            }

            if (_waveLabel != null)
            {
                _waveLabel.text = _level.WaveNumber > 0 ? $"Vague {_level.WaveNumber}" : string.Empty;
            }

            // Le repère cesse d'avancer quand la charrette est bloquée, mais une jauge qui ne bouge
            // plus se lit aussi bien comme une panne d'affichage. Le dire évite de chercher pourquoi
            // la route n'avance plus, et désigne du même coup ce qu'il faut faire.
            if (_holdLabel != null)
            {
                _holdLabel.gameObject.SetActive(_level.IsHeld);
            }
        }
    }
}
