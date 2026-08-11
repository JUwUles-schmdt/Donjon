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
    /// </summary>
    [Serializable]
    public class ArtEntry
    {
        [Tooltip("Le rôle habillé, tel que le matériau le nomme. Ne pas l'inventer : il vient du montage.")]
        [SerializeField] private string _role;

        [Tooltip("Le modèle qui remplace la primitive. Vide : la primitive reste.")]
        [SerializeField] private GameObject _model;

        [Tooltip("Ajuster le modèle au volume de la primitive. Décocher pour le poser à sa taille d'origine.")]
        [SerializeField] private bool _fitToShape = true;

        [Tooltip("Grossissement appliqué après l'ajustement. 1 = la taille de la primitive.")]
        [SerializeField] private float _scale = 1f;

        [Tooltip("Correction d'orientation, en degrés. Pour un modèle qui ne regarde pas devant lui.")]
        [SerializeField] private Vector3 _euler;

        [Tooltip("Correction de position, dans le repère de la primitive. Pour un modèle dont le pivot est aux pieds.")]
        [SerializeField] private Vector3 _offset;

        public ArtEntry()
        {
        }

        public ArtEntry(string role, GameObject model = null)
        {
            _role = role;
            _model = model;
        }

        public string Role => _role;

        public GameObject Model => _model;

        public bool FitToShape => _fitToShape;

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
            _fitToShape = other._fitToShape;
            _scale = other._scale;
            _euler = other._euler;
            _offset = other._offset;
        }
    }
}
