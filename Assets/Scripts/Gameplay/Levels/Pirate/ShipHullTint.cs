using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// La couleur de la coque, qui pâlit à mesure qu'elle encaisse : brune à neuf, blanche à bout.
    ///
    /// C'est la seule jauge du niveau, et elle est sur le bateau lui-même. La coque est ce qui
    /// fait perdre la traversée, mais rien à l'écran n'en montrait l'état : on apprenait qu'elle
    /// avait cédé au moment où elle cédait. Une barre en haut de l'écran l'aurait dit aussi, mais
    /// il aurait fallu la regarder — alors qu'on regarde déjà le pont sur lequel on se tient.
    ///
    /// Le blanc n'est pas une couleur d'avarie choisie au hasard : c'est celle qui s'éloigne le
    /// plus du bois et de la mer, les deux seules choses qu'on ait autour de soi. Un bateau qui
    /// blanchit se voit de la barre comme du canon.
    ///
    /// Elle lit la coque du niveau et rien d'autre, y compris là où celle-ci arrive annoncée plutôt
    /// que constatée : la teinte n'a pas à savoir qui a prononcé le coup. C'est ce qui la laisse
    /// juste sur les quatre écrans sans qu'elle ait un mot à dire au réseau.
    /// </summary>
    public class ShipHullTint : MonoBehaviour
    {
        [SerializeField] private PirateLevelController _level;

        [Tooltip("La couleur de la coque intacte : celle du bois.")]
        [SerializeField] private Color _healthyColor = new Color(0.42f, 0.27f, 0.15f);

        [Tooltip("La couleur de la coque à bout, quand il ne reste plus rien à encaisser.")]
        [SerializeField] private Color _brokenColor = Color.white;

        private static readonly int s_baseColor = Shader.PropertyToID("_BaseColor");

        private Renderer _renderer;
        private MaterialPropertyBlock _block;

        private void Awake()
        {
            _renderer = GetComponent<Renderer>();
            _block = new MaterialPropertyBlock();
        }

        private void LateUpdate()
        {
            if (_renderer == null || _level == null)
            {
                return;
            }

            // Teinte sans toucher au matériau : il est partagé, et l'écrire ici blanchirait tout
            // ce qui porte du bois dans la scène, chaloupes ennemies comprises.
            float ratio = _level.IsRunning || _level.IsFinished ? _level.HullRatio : 1f;

            _renderer.GetPropertyBlock(_block);
            _block.SetColor(s_baseColor, Color.Lerp(_brokenColor, _healthyColor, ratio));
            _renderer.SetPropertyBlock(_block);
        }
    }
}
