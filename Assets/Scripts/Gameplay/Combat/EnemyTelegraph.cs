using Donjon.Core.Net;
using UnityEngine;

namespace Donjon.Gameplay.Combat
{
    /// <summary>
    /// La couleur que prend un ennemi selon ce qu'il fait : c'est par elle que ses coups s'annoncent.
    ///
    /// Un seul composant pour toute la ménagerie, parce qu'une annonce ne vaut que si elle se lit
    /// partout pareil. L'orange qui bat veut dire « il prépare » chez la pièce d'échecs comme chez
    /// l'alien, et le rouge « le coup part » dans les quatre niveaux. Trois implémentations
    /// séparées auraient dérivé au premier réglage, et l'équipe aurait dû réapprendre à lire chaque
    /// ennemi.
    ///
    /// L'annonce bat au lieu de rester fixe : une teinte immobile se confond avec la couleur propre
    /// de l'ennemi pour qui le voit du coin de l'œil, et c'est précisément à celui-là qu'elle est
    /// destinée — l'autre le regardait déjà.
    ///
    /// En partie, la posture est décidée chez l'hôte et annoncée aux autres. C'est ce qui donne son
    /// prix à l'annonce : elle n'a de sens que si le coup qu'elle promet part bien, et un client qui
    /// déciderait de sa propre couleur montrerait une préparation sans coup au bout — ou pire, un
    /// coup sans préparation. Ce qu'on voit venir doit être ce qui vient.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyTelegraph : MonoBehaviour
    {
        [Tooltip("Il prépare un coup : c'est le temps qu'on a pour s'écarter.")]
        [SerializeField] private Color _announceColor = new Color(1f, 0.45f, 0.1f);

        [Tooltip("Le coup part.")]
        [SerializeField] private Color _strikeColor = new Color(1f, 0.16f, 0.12f);

        [Tooltip("Elle décroche : entamée, elle s'éloigne et ne rend plus de coup.")]
        [SerializeField] private Color _fleeColor = new Color(0.42f, 0.62f, 0.9f);

        [Tooltip("Battements par seconde de l'annonce.")]
        [SerializeField] private float _pulsesPerSecond = 4f;

        /// <summary>
        /// Part de bleu dans la teinte d'une créature qui décroche. Assez pour qu'on la reconnaisse
        /// à distance, pas assez pour qu'elle cesse d'être elle-même.
        /// </summary>
        private const float FleeTint = 0.65f;

        private static readonly int s_baseColor = Shader.PropertyToID("_BaseColor");

        private Renderer _renderer;
        private MaterialPropertyBlock _block;
        private NetworkedEnemy _enemy;
        private Color _restingColor = Color.white;
        private EnemyStance _stance = EnemyStance.Veille;

        /// <summary>L'état annoncé en ce moment.</summary>
        public EnemyStance Stance => _stance;

        /// <summary>
        /// Annonce ce que l'ennemi fait. Appelée à chaque image sans dommage : la teinte n'est
        /// calculée qu'une fois en fin d'image, et le réseau n'entend parler que des changements.
        ///
        /// Chez un client, l'appel est sans effet : sa créature n'est qu'un reflet, et sa posture
        /// vient de celui qui la simule.
        /// </summary>
        public void SetStance(EnemyStance stance)
        {
            if (!NetworkedEnemy.Simulates(_enemy))
            {
                return;
            }

            if (_stance == stance)
            {
                return;
            }

            _stance = stance;
            Announce();
        }

        private void Awake()
        {
            _enemy = GetComponent<NetworkedEnemy>();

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

        private void OnEnable()
        {
            NetMessageRelay.Listen(NetMessageKind.EtatEnnemi, OnStateReceived);
        }

        private void OnDisable()
        {
            NetMessageRelay.Forget(NetMessageKind.EtatEnnemi, OnStateReceived);
        }

        /// <summary>
        /// Teinte en fin d'image, une fois que l'ennemi a décidé de ce qu'il faisait : peinte plus
        /// tôt, l'annonce aurait une image de retard sur le coup qu'elle annonce.
        /// </summary>
        private void LateUpdate()
        {
            Paint(ColorFor(_stance));
        }

        /// <summary>
        /// La posture ne part qu'à ses changements — cinq valeurs, qui tiennent des secondes
        /// chacune. La faire voyager à chaque image coûterait un flux permanent pour une valeur
        /// immobile, ce qui est exactement ce que ce canal ne sait pas porter.
        ///
        /// L'aspect <c>Posture</c> n'appartient qu'à ce composant : le détail de ce que fait la
        /// créature part sous <see cref="NetworkedEnemy.AspectConduite"/>, écrit par sa conduite.
        /// Les deux ont longtemps voyagé sous le même numéro, et chacun lisait donc le message de
        /// l'autre — voir la note qui porte ce second aspect.
        /// </summary>
        private void Announce()
        {
            if (_enemy == null || !_enemy.TryCompose(NetworkedEnemy.AspectPosture, out NetWriter writer))
            {
                return;
            }

            writer.WriteByte((byte)_stance);
            NetMessageRelay.Announce(NetMessageKind.EtatEnnemi, _enemy.NetId, writer);
        }

        private void OnStateReceived(NetMessage message)
        {
            if (_enemy == null || !_enemy.IsAbout(message) || _enemy.IsSimulated)
            {
                return;
            }

            NetReader reader = message.OpenPayload();

            if (reader.ReadByte() != NetworkedEnemy.AspectPosture)
            {
                return;
            }

            byte stance = reader.ReadByte();

            if (reader.IsIntact)
            {
                _stance = (EnemyStance)stance;
            }
        }

        private Color ColorFor(EnemyStance stance)
        {
            switch (stance)
            {
                case EnemyStance.Annonce:
                    return Color.Lerp(_restingColor, _announceColor, Mathf.PingPong(Time.time * _pulsesPerSecond, 1f));

                case EnemyStance.Coup:
                    return _strikeColor;

                case EnemyStance.Fuite:
                    // Froide et fixe, là où l'annonce est chaude et battante. Un battement veut
                    // dire « c'est maintenant » ; une créature qui décroche ne demande rien, elle
                    // laisse le choix — l'achever coûte de la suivre, la laisser partir la fait
                    // revenir. Une couleur immobile est exactement ce qui se dit sans presser.
                    //
                    // Mêlée à la sienne plutôt que posée par-dessus : la couleur propre d'une
                    // créature est ce qui dit *laquelle* elle est, et une cave où tout ce qui
                    // détale devient du même bleu ne se lit plus. On doit voir à la fois qu'elle
                    // décroche et laquelle décroche.
                    return Color.Lerp(_restingColor, _fleeColor, FleeTint);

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
