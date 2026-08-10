using TMPro;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// La boussole du bord : une aiguille posée près de la barre, qui montre l'arrivée.
    ///
    /// Elle est devenue nécessaire en même temps que la mer s'est agrandie. Sur une route courte,
    /// le cap se tenait à vue ; sur une traversée de plusieurs centaines d'unités, sous une brume
    /// qui va et vient, une équipe qui vire pour éviter une chaloupe n'a plus rien pour retrouver
    /// sa direction — et une mer vide dans laquelle on erre n'est pas une épreuve, c'est un ennui.
    ///
    /// Elle montre l'arrivée et non le nord. Un nord ne servirait à rien ici : ce que le pilote a
    /// besoin de savoir n'est pas où il est, mais de combien il s'écarte de là où il va.
    ///
    /// Le nom porte son navire, et pas seulement par convention : <c>Compass</c> tout court
    /// désigne déjà la boussole du téléphone dans UnityEngine, et le montage ne savait plus de
    /// laquelle des deux on parlait.
    ///
    /// Elle ne demande rien au réseau et n'a pas à le faire : elle est fille du navire, dont la
    /// pose est répliquée, et elle montre une arrivée qui ne bouge pas. Deux équipiers lisent donc
    /// le même cap et la même distance sans qu'un octet ait circulé pour cela.
    /// </summary>
    public class ShipCompass : MonoBehaviour
    {
        [Tooltip("L'aiguille, qui pivote vers l'arrivée.")]
        [SerializeField] private Transform _needle;

        [Tooltip("Ce que l'aiguille montre : le bout de la route.")]
        [SerializeField] private Transform _target;

        [Tooltip("Ce qui affiche la distance restante. Facultatif.")]
        [SerializeField] private TMP_Text _distanceLabel;

        /// <summary>Désigne l'arrivée. Le montage l'appelle quand elle n'existe qu'à ce moment-là.</summary>
        public void SetTarget(Transform target)
        {
            _target = target;
        }

        private void LateUpdate()
        {
            if (_needle == null || _target == null)
            {
                return;
            }

            Vector3 delta = _target.position - transform.position;
            delta.y = 0f;

            if (delta.sqrMagnitude > 0.0001f)
            {
                // La rotation est écrite en repère du monde : l'aiguille est fille du navire, et
                // c'est ce qui la fait tourner sous le pilote quand il vire, au lieu de tourner
                // avec lui — c'est-à-dire de ne rien montrer du tout.
                _needle.rotation = Quaternion.LookRotation(delta.normalized, Vector3.up);
            }

            if (_distanceLabel != null)
            {
                _distanceLabel.text = $"{Mathf.RoundToInt(delta.magnitude)} m";
            }
        }
    }
}
