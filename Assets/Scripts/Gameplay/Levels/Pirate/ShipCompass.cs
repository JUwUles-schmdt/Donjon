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
    /// <b>Son aiguille montre le nord, et rien d'autre.</b> Elle a longtemps montré l'arrivée, ce
    /// qui en faisait moins une boussole qu'une flèche : le pilote n'avait qu'à la suivre, et la
    /// mer entre lui et le bout de la route ne posait aucune question. Un nord ne dit pas où aller,
    /// il dit seulement où l'on regarde — c'est au pilote de faire le reste, et c'est là que la
    /// brume et les virages se paient enfin.
    ///
    /// Ce qui indique le gardien de l'arrivée n'est plus ici mais sur l'eau : les prisonniers
    /// enfermés à bord des bateaux ennemis le disent à qui les délivre. Un renseignement qu'il faut
    /// aller chercher vaut mieux qu'un cadran qui le donne d'office, et c'est ce qui donne une
    /// raison d'aborder une chaloupe plutôt que de la contourner.
    ///
    /// L'aiguille et l'inscription répondent donc à deux questions différentes, et c'est voulu :
    /// l'une dit où est le nord, l'autre ce qu'il reste de traversée. Aucune des deux ne dit la
    /// route à tenir.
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
        [Tooltip("L'aiguille, qui tient le nord quoi que fasse le navire.")]
        [SerializeField] private Transform _needle;

        [Tooltip("Le bout de la route, dont l'inscription donne la distance. Facultatif.")]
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
            if (_needle != null)
            {
                // Le nord, écrit en repère du monde. C'est ce qui la fait tourner sous le pilote
                // quand il vire, au lieu de tourner avec lui — c'est-à-dire de ne rien montrer du
                // tout. Une aiguille de boussole ne bouge pas ; c'est le navire qui tourne autour.
                _needle.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
            }

            if (_distanceLabel == null || _target == null)
            {
                return;
            }

            Vector3 delta = _target.position - transform.position;
            delta.y = 0f;
            _distanceLabel.text = $"{Mathf.RoundToInt(delta.magnitude)} m";
        }
    }
}
