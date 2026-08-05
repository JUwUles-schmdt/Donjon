using UnityEngine;

namespace Donjon.Gameplay.Combat
{
    /// <summary>
    /// La couleur que prend un ennemi selon ce qu'il fait : c'est par elle que ses coups s'annoncent.
    ///
    /// Un seul composant pour toute la ménagerie, parce qu'une annonce ne vaut que si elle se lit
    /// partout pareil. L'orange qui bat veut dire « il prépare » chez la pièce d'échecs comme chez
    /// l'alien ; le bleu pâle veut dire « il est à découvert » dans les quatre niveaux. Trois
    /// implémentations séparées auraient dérivé au premier réglage, et l'équipe aurait dû
    /// réapprendre à lire chaque ennemi.
    ///
    /// L'annonce bat au lieu de rester fixe : une teinte immobile se confond avec la couleur propre
    /// de l'ennemi pour qui le voit du coin de l'œil, et c'est précisément à celui-là qu'elle est
    /// destinée — l'autre le regardait déjà.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyTelegraph : MonoBehaviour
    {
        [Tooltip("Il prépare un coup : c'est le temps qu'on a pour s'écarter.")]
        [SerializeField] private Color _announceColor = new Color(1f, 0.45f, 0.1f);

        [Tooltip("Le coup part.")]
        [SerializeField] private Color _strikeColor = new Color(1f, 0.16f, 0.12f);

        [Tooltip("Il est à découvert : c'est là qu'on frappe.")]
        [SerializeField] private Color _openingColor = new Color(0.5f, 0.85f, 1f);

        [Tooltip("Battements par seconde de l'annonce.")]
        [SerializeField] private float _pulsesPerSecond = 4f;

        private static readonly int s_baseColor = Shader.PropertyToID("_BaseColor");

        private Renderer _renderer;
        private MaterialPropertyBlock _block;
        private Color _restingColor = Color.white;
        private EnemyStance _stance = EnemyStance.Veille;

        /// <summary>L'état annoncé en ce moment.</summary>
        public EnemyStance Stance => _stance;

        /// <summary>
        /// Annonce ce que l'ennemi fait. Appelée à chaque image sans dommage : la teinte n'est
        /// calculée qu'une fois, en fin d'image.
        /// </summary>
        public void SetStance(EnemyStance stance)
        {
            _stance = stance;
        }

        private void Awake()
        {
            // Le sien d'abord, celui d'un enfant à défaut : un ennemi en plusieurs morceaux porte
            // son comportement sur un nœud vide, et c'est sa forme qu'il faut teinter.
            _renderer = GetComponent<Renderer>();

            if (_renderer == null)
            {
                _renderer = GetComponentInChildren<MeshRenderer>();
            }

            _block = new MaterialPropertyBlock();

            if (_renderer == null)
            {
                Debug.LogWarning($"{nameof(EnemyTelegraph)} : {name} n'a rien à montrer, ses coups ne s'annonceront que par le texte.", this);
                return;
            }

            if (_renderer.sharedMaterial != null)
            {
                _restingColor = _renderer.sharedMaterial.GetColor(s_baseColor);
            }
        }

        /// <summary>
        /// Teinte en fin d'image, une fois que l'ennemi a décidé de ce qu'il faisait : peinte plus
        /// tôt, l'annonce aurait une image de retard sur le coup qu'elle annonce.
        /// </summary>
        private void LateUpdate()
        {
            Paint(ColorFor(_stance));
        }

        private Color ColorFor(EnemyStance stance)
        {
            switch (stance)
            {
                case EnemyStance.Annonce:
                    return Color.Lerp(_restingColor, _announceColor, Mathf.PingPong(Time.time * _pulsesPerSecond, 1f));

                case EnemyStance.Coup:
                    return _strikeColor;

                case EnemyStance.Repos:
                    return _openingColor;

                default:
                    return _restingColor;
            }
        }

        /// <summary>
        /// Teinte sans toucher au matériau : celui-ci est partagé par tous ceux qui portent le même
        /// rôle, et l'écrire ici repeindrait toute la salle — jusque dans les autres scènes,
        /// l'asset étant commun.
        /// </summary>
        private void Paint(Color color)
        {
            if (_renderer == null)
            {
                return;
            }

            _renderer.GetPropertyBlock(_block);
            _block.SetColor(s_baseColor, color);
            _renderer.SetPropertyBlock(_block);
        }
    }
}
