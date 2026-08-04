using Donjon.Core.Combat;
using Donjon.Gameplay.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Donjon.UI
{
    /// <summary>
    /// Les points de vie du joueur local, en bas à gauche de l'écran.
    ///
    /// L'état est relu à chaque image plutôt qu'écouté : l'avatar peut disparaître et revenir —
    /// changement de niveau aujourd'hui, création par le réseau demain — et un abonnement pris sur
    /// le précédent laisserait la barre figée sur la vie d'un mort.
    /// </summary>
    public class PlayerVitalsHud : MonoBehaviour
    {
        [SerializeField] private Image _fill;
        [SerializeField] private TMP_Text _label;

        [Header("Couleurs")]
        [SerializeField] private Color _healthyColor = new Color(0.35f, 0.8f, 0.4f, 0.95f);
        [SerializeField] private Color _hurtColor = new Color(0.9f, 0.3f, 0.25f, 0.95f);

        [Tooltip("Part de vie sous laquelle la barre vire à la couleur d'alerte.")]
        [SerializeField, Range(0f, 1f)] private float _hurtThreshold = 0.35f;

        private PlayerHealth _player;

        private void Update()
        {
            if (_player == null)
            {
                GameObject avatar = LocalAvatar.Find();
                _player = avatar == null ? null : avatar.GetComponent<PlayerHealth>();
            }

            // Pas d'avatar : masquer plutôt que d'afficher une barre vide, qui se lirait comme une
            // mort. Le cas se produit sur l'écran de session, où il n'y a personne à incarner.
            if (_player == null)
            {
                Show(false);
                return;
            }

            Show(true);
            Refresh(_player.Health);
        }

        private void Show(bool visible)
        {
            if (_fill != null && _fill.transform.parent != null)
            {
                _fill.transform.parent.gameObject.SetActive(visible);
            }

            if (_label != null)
            {
                _label.gameObject.SetActive(visible);
            }
        }

        private void Refresh(HealthPool health)
        {
            if (health == null)
            {
                return;
            }

            if (_fill != null)
            {
                _fill.fillAmount = health.Ratio;
                _fill.color = _player.IsDowned || health.Ratio <= _hurtThreshold ? _hurtColor : _healthyColor;
            }

            if (_label != null)
            {
                _label.text = _player.IsDowned
                    ? "À TERRE"
                    : $"{Mathf.CeilToInt(health.Current)} / {Mathf.CeilToInt(health.Max)}";
            }
        }
    }
}
