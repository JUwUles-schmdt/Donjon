using UnityEngine;

namespace Donjon.Gameplay.Combat
{
    /// <summary>
    /// Un arc qui apparaît, s'ouvre et s'efface : la traînée d'une lame, ou l'onde d'un impact.
    ///
    /// Un seul composant pour les deux, parce que ce sont la même forme à deux ouvertures près :
    /// cent dix degrés devant une arme font un coup, trois cent soixante autour d'un point font une
    /// onde. En écrire deux les aurait fait diverger au premier réglage.
    ///
    /// Le maillage est fabriqué au démarrage plutôt que rangé dans un asset. Un arc est une poignée
    /// de sommets calculés depuis trois nombres : en faire un fichier obligerait à le régénérer à la
    /// main chaque fois qu'on change son ouverture, et à le retrouver dans un dossier pour le voir.
    ///
    /// La couleur passe par un bloc de propriétés et non par le matériau : celui-ci est partagé par
    /// tous les effets du jeu, et y écrire une opacité les ferait tous disparaître ensemble.
    /// </summary>
    [RequireComponent(typeof(MeshFilter))]
    [RequireComponent(typeof(MeshRenderer))]
    public class RingVfx : MonoBehaviour
    {
        [Header("Forme")]
        [Tooltip("Ouverture de l'arc, en degrés. 360 donne un anneau complet.")]
        [SerializeField, Range(10f, 360f)] private float _degrees = 110f;

        [SerializeField] private float _innerRadius = 0.6f;
        [SerializeField] private float _outerRadius = 2f;

        [Tooltip("Nombre de tronçons. Au-delà d'une vingtaine, on ne voit plus la différence.")]
        [SerializeField, Range(3, 64)] private int _segments = 20;

        [Header("Geste")]
        [SerializeField] private float _seconds = 0.22f;
        [SerializeField] private float _scaleFrom = 0.9f;
        [SerializeField] private float _scaleTo = 1.15f;
        [SerializeField] private Color _color = new Color(1f, 0.97f, 0.85f, 0.8f);

        private static readonly int s_baseColor = Shader.PropertyToID("_BaseColor");

        private MeshRenderer _renderer;
        private MaterialPropertyBlock _block;
        private float _startTime = float.NegativeInfinity;
        private bool _isPlaying;

        /// <summary>Vrai tant que l'effet se joue.</summary>
        public bool IsPlaying => _isPlaying;

        /// <summary>
        /// Joue l'effet, orienté du roulis demandé. Le roulis incline le plan du geste : à zéro
        /// l'arc balaie à l'horizontale, à quatre-vingt-dix il tombe à la verticale, entre les deux
        /// il taille en diagonale — ce qui suffit à distinguer les trois armes.
        /// </summary>
        public void Play(float roll)
        {
            transform.localRotation = Quaternion.Euler(0f, 0f, roll);
            Play();
        }

        /// <summary>Joue l'effet dans l'orientation où il se trouve.</summary>
        public void Play()
        {
            _startTime = Time.time;
            _isPlaying = true;

            if (_renderer != null)
            {
                _renderer.enabled = true;
            }
        }

        private void Awake()
        {
            _renderer = GetComponent<MeshRenderer>();
            _block = new MaterialPropertyBlock();

            GetComponent<MeshFilter>().sharedMesh = BuildMesh();

            // Éteint tant que rien ne l'a joué : un arc laissé visible resterait planté devant
            // l'arme pendant toute la partie.
            _renderer.enabled = false;
        }

        private void LateUpdate()
        {
            if (!_isPlaying)
            {
                return;
            }

            float progress = _seconds <= 0f ? 1f : Mathf.Clamp01((Time.time - _startTime) / _seconds);

            transform.localScale = Vector3.one * Mathf.Lerp(_scaleFrom, _scaleTo, progress);

            // L'opacité s'éteint en accélérant : une disparition linéaire laisse une trace grise
            // qui traîne, là où un coup doit claquer et ne plus être là.
            Color color = _color;
            color.a = _color.a * (1f - progress) * (1f - progress);
            Paint(color);

            if (progress < 1f)
            {
                return;
            }

            _isPlaying = false;
            _renderer.enabled = false;
        }

        private void Paint(Color color)
        {
            _renderer.GetPropertyBlock(_block);
            _block.SetColor(s_baseColor, color);
            _renderer.SetPropertyBlock(_block);
        }

        /// <summary>
        /// Fabrique l'arc : deux couronnes de sommets, reliées par deux triangles par tronçon.
        /// Il est posé à plat dans le plan de l'objet et centré sur son axe avant, si bien que le
        /// tourner suffit à orienter le geste.
        /// </summary>
        private Mesh BuildMesh()
        {
            int steps = Mathf.Max(3, _segments);
            Vector3[] vertices = new Vector3[(steps + 1) * 2];
            int[] triangles = new int[steps * 6];

            float half = _degrees * 0.5f;

            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.Lerp(-half, half, i / (float)steps) * Mathf.Deg2Rad;
                float sin = Mathf.Sin(angle);
                float cos = Mathf.Cos(angle);

                vertices[i * 2] = new Vector3(sin * _innerRadius, 0f, cos * _innerRadius);
                vertices[i * 2 + 1] = new Vector3(sin * _outerRadius, 0f, cos * _outerRadius);
            }

            for (int i = 0; i < steps; i++)
            {
                int v = i * 2;
                int t = i * 6;

                triangles[t] = v;
                triangles[t + 1] = v + 1;
                triangles[t + 2] = v + 2;

                triangles[t + 3] = v + 1;
                triangles[t + 4] = v + 3;
                triangles[t + 5] = v + 2;
            }

            Mesh mesh = new Mesh { name = "RingVfx" };
            mesh.vertices = vertices;
            mesh.triangles = triangles;
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
