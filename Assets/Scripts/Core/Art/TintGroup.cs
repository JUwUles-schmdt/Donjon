using System.Collections.Generic;
using UnityEngine;

namespace Donjon.Core.Art
{
    /// <summary>
    /// Ce qu'un objet montre, et de quoi le teindre sans toucher à ses matériaux.
    ///
    /// Née de l'habillage : tant que tout le jeu était fait de primitives, teindre voulait dire
    /// teindre un rendu, et chercher le premier venu suffisait. Un modèle importé, lui, arrive en
    /// morceaux — corps, tête, arme — et son maillage est souvent animé, donc d'un autre type que
    /// celui qu'on cherchait. Une annonce de coup qui ne teindrait qu'un morceau, ou rien du tout,
    /// serait pire que pas d'annonce : le joueur apprendrait à ne plus la regarder.
    ///
    /// Ce qui est retenu, dans cet ordre :
    /// <list type="number">
    /// <item>le rendu de l'objet lui-même, s'il s'affiche ;</item>
    /// <item>sinon, tout ce que porte le modèle qui l'habille ;</item>
    /// <item>sinon, le premier rendu trouvé dessous — ce que le jeu faisait avant.</item>
    /// </list>
    ///
    /// L'ordre compte : il laisse dehors ce qui se peint tout seul, ondes de choc et traînées de
    /// lame, qui vivent aussi sous l'objet et n'ont rien à voir avec sa couleur propre.
    /// </summary>
    public sealed class TintGroup
    {
        private static readonly int s_baseColor = Shader.PropertyToID("_BaseColor");

        private readonly List<Renderer> _renderers = new List<Renderer>();
        private readonly List<Color> _restingColors = new List<Color>();
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        public TintGroup(GameObject root, string modelChildName = ModelChildName)
        {
            Collect(root, modelChildName);
        }

        /// <summary>
        /// Le nom de l'enfant que pose l'habillage. Écrit ici et dans la fabrique : c'est le seul
        /// mot que les deux ont à partager, et il ne voyage pas — il ne sert qu'à se reconnaître.
        /// </summary>
        public const string ModelChildName = "Modele";

        /// <summary>Vrai quand il n'y a rien à teindre : l'objet ne montre rien.</summary>
        public bool IsEmpty => _renderers.Count == 0;

        /// <summary>
        /// La couleur propre du premier morceau. Ce que veut savoir un affichage qui doit écrire
        /// « telle créature » ailleurs qu'à l'écran, et rien d'autre — la teinte, elle, respecte la
        /// couleur de chaque morceau.
        /// </summary>
        public Color RestingColor => _restingColors.Count > 0 ? _restingColors[0] : Color.white;

        /// <summary>Pose la même couleur sur tous les morceaux.</summary>
        public void Paint(Color color)
        {
            for (int i = 0; i < _renderers.Count; i++)
            {
                Apply(i, color);
            }
        }

        /// <summary>
        /// Mêle une couleur à celle de chaque morceau, chacun gardant la sienne pour base.
        ///
        /// Mêlée et non posée : la couleur propre d'une créature est ce qui dit <b>laquelle</b> elle
        /// est, et une cave où tout ce qui décroche devient du même bleu ne se lit plus. On doit
        /// voir à la fois qu'elle décroche et laquelle décroche.
        /// </summary>
        public void Blend(Color color, float amount)
        {
            for (int i = 0; i < _renderers.Count; i++)
            {
                Apply(i, Color.Lerp(_restingColors[i], color, amount));
            }
        }

        /// <summary>Rend à chaque morceau sa propre couleur.</summary>
        public void Reset()
        {
            for (int i = 0; i < _renderers.Count; i++)
            {
                Apply(i, _restingColors[i]);
            }
        }

        private void Apply(int index, Color color)
        {
            Renderer renderer = _renderers[index];

            if (renderer == null)
            {
                return;
            }

            // Par bloc de propriétés et jamais sur le matériau : celui-ci est partagé par tous ceux
            // qui portent le même rôle, et l'écrire repeindrait toute la salle — jusque dans les
            // autres scènes, l'asset étant commun.
            renderer.GetPropertyBlock(_block);
            _block.SetColor(s_baseColor, color);
            renderer.SetPropertyBlock(_block);
        }

        private void Collect(GameObject root, string modelChildName)
        {
            if (root == null)
            {
                return;
            }

            Renderer own = root.GetComponent<Renderer>();

            if (Draws(own))
            {
                Remember(own);
                return;
            }

            Transform model = string.IsNullOrEmpty(modelChildName) ? null : root.transform.Find(modelChildName);

            if (model != null)
            {
                foreach (Renderer renderer in model.GetComponentsInChildren<Renderer>())
                {
                    if (Draws(renderer))
                    {
                        Remember(renderer);
                    }
                }

                if (_renderers.Count > 0)
                {
                    return;
                }
            }

            // Le repli d'avant l'habillage : un ennemi en plusieurs morceaux porte son comportement
            // sur un nœud vide, et c'est sa première forme qu'on teintait.
            MeshRenderer first = root.GetComponentInChildren<MeshRenderer>();

            if (Draws(first))
            {
                Remember(first);
            }
        }

        /// <summary>
        /// Vrai pour un rendu qui montre quelque chose. Un rendu éteint est celui d'une primitive
        /// qu'un modèle a remplacée : le teindre reviendrait à peindre sous le tapis.
        /// </summary>
        private static bool Draws(Renderer renderer)
        {
            return renderer != null && renderer.enabled && !(renderer is ParticleSystemRenderer);
        }

        private void Remember(Renderer renderer)
        {
            _renderers.Add(renderer);
            _restingColors.Add(renderer.sharedMaterial != null
                ? renderer.sharedMaterial.GetColor(s_baseColor)
                : Color.white);
        }
    }
}
