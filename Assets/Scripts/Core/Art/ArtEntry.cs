using System;
using UnityEngine;

namespace Donjon.Core.Art
{
    /// <summary>
    /// Ce qu'un rôle du jeu porte comme modèle, quand il en porte un.
    ///
    /// Le rôle est celui du matériau — « Rat », « CaveWall », « KrakenArm » —, c'est-à-dire le nom
    /// sous lequel le montage peint déjà chaque morceau. Il n'y a donc pas de second vocabulaire à
    /// tenir : tout ce qui est peint est habillable, et rien d'autre ne l'est.
    ///
    /// Une entrée sans modèle n'est pas une erreur : c'est la ligne d'un rôle qui n'a pas encore
    /// trouvé le sien, et qui garde sa primitive. C'est l'état de départ de tout le catalogue.
    ///
    /// <b>Rien ne s'habille sans que cette ligne le dise.</b> Tant que <see cref="Fit"/> vaut
    /// <see cref="ArtFit.Aucun"/> — sa valeur par défaut —, le rôle garde sa primitive quoi qu'il
    /// traîne sous <c>Assets/Art/Models</c>. C'est ce qui permet d'habiller le jeu un lot à la fois
    /// et de constater chaque lot avant le suivant, au lieu de tout basculer d'un montage.
    /// </summary>
    [Serializable]
    public class ArtEntry
    {
        [Tooltip("Le rôle habillé, tel que le matériau le nomme. Ne pas l'inventer : il vient du montage.")]
        [SerializeField] private string _role;

        [Tooltip("Le modèle qui remplace la primitive. Vide : celui qui porte le nom du rôle sous Assets/Art/Models, s'il y en a un.")]
        [SerializeField] private GameObject _model;

        [Tooltip("Sur quoi le modèle se règle — et s'il est posé du tout. Aucun : la primitive reste.")]
        [SerializeField] private ArtFit _fit = ArtFit.Aucun;

        [Tooltip("Grossissement appliqué après l'ajustement. 1 = la taille de la primitive.")]
        [SerializeField] private float _scale = 1f;

        [Tooltip("Correction d'orientation, en degrés. Pour un modèle qui ne regarde pas devant lui.")]
        [SerializeField] private Vector3 _euler;

        [Tooltip("Correction de position, dans le repère de la primitive. Pour un modèle dont le pivot est aux pieds.")]
        [SerializeField] private Vector3 _offset;

        public ArtEntry()
        {
        }

        public ArtEntry(string role, GameObject model = null, ArtFit fit = ArtFit.Aucun)
        {
            _role = role;
            _model = model;
            _fit = fit;
        }

        public string Role => _role;

        public GameObject Model => _model;

        public ArtFit Fit => _fit;

        /// <summary>
        /// Si ce rôle est habillé. La seule question que pose la fabrique avant de chercher un
        /// modèle : sans elle, un fichier déposé au bon nom s'appliquerait partout sans avoir été
        /// voulu.
        /// </summary>
        public bool IsDressed => _fit != ArtFit.Aucun;

        /// <summary>
        /// Si la ligne porte quelque chose qu'un montage ne saurait pas refaire : un modèle lié à la
        /// main, ou un réglage posé dessus. C'est ce qui décide si une ligne devenue orpheline se
        /// jette ou se garde — un modèle n'est pas la seule chose qui coûte une soirée à retrouver,
        /// une orientation relevée au degré près en est une autre.
        /// </summary>
        public bool IsConfigured => _model != null || _fit != ArtFit.Aucun;

        /// <summary>Jamais nul ni négatif : un modèle à l'échelle zéro serait un objet disparu sans message.</summary>
        public float Scale => _scale > 0f ? _scale : 1f;

        public Vector3 Euler => _euler;

        public Vector3 Offset => _offset;

        /// <summary>
        /// Reprend le modèle et ses corrections d'une autre entrée. C'est ce qui permet à la fabrique
        /// de refaire la liste des rôles sans perdre ce qui a été posé à la main dessus.
        /// </summary>
        public void Adopt(ArtEntry other)
        {
            if (other == null)
            {
                return;
            }

            _model = other._model;
            _fit = other._fit;
            _scale = other._scale;
            _euler = other._euler;
            _offset = other._offset;
        }
    }
}
