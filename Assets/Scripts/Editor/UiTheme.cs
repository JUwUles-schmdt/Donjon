using UnityEngine;

namespace Donjon.Editor
{
    /// <summary>
    /// Le langage visuel de l'interface : ses couleurs, ses tailles de texte et ses écarts.
    ///
    /// <b>Pourquoi rassembler cela.</b> Les couleurs de l'interface étaient écrites en clair sur
    /// place, une trentaine de fois — <c>new Color(1f, 1f, 1f, 0.2f)</c> pour un fond de bouton,
    /// <c>0.55f</c> pour un texte discret, <c>0.45f</c> pour un autre. Rien n'y était faux, mais
    /// rien n'y était décidé non plus : deux gris voisins servaient la même intention à deux
    /// endroits, et changer le ton de l'interface demandait de relire quatre-vingt-sept kilo-octets
    /// de fabrique. Une interface se reconnaît à ce que les mêmes choses s'y ressemblent.
    ///
    /// <b>Trois sortes de boutons, et pas une de plus.</b> C'est le seul point qui change vraiment
    /// la lecture d'un écran : tant que « Jouer », « Quitter » et « Effacer » ont exactement la même
    /// apparence, l'œil doit lire les trois pour trouver celui qu'il cherche. Un accent sur l'action
    /// qu'on vient faire, un ton sourd sur celle qui détruit, et le neutre pour le reste.
    /// </summary>
    public static class UiTheme
    {
        // ------------------------------------------------------------------ couleurs

        /// <summary>Le voile posé sur le monde derrière un écran. Assez sombre pour que le texte
        /// porte, assez clair pour qu'on voie qu'il y a un jeu dessous.</summary>
        public static readonly Color Voile = new Color(0.04f, 0.04f, 0.06f, 0.82f);

        /// <summary>Le fond d'un panneau. Bleuté plutôt que gris : un noir pur paraît un trou.</summary>
        public static readonly Color Panneau = new Color(0.09f, 0.10f, 0.14f, 0.94f);

        /// <summary>Le fond d'un bloc à l'intérieur d'un panneau — une ligne de sauvegarde.</summary>
        public static readonly Color Bloc = new Color(1f, 1f, 1f, 0.06f);

        /// <summary>L'action qu'on vient faire. Un or chaud, qui est déjà la couleur du butin.</summary>
        public static readonly Color Accent = new Color(0.93f, 0.74f, 0.32f, 1f);

        /// <summary>Ce qui détruit. Sourd et non vif : il doit se distinguer, pas attirer.</summary>
        public static readonly Color Danger = new Color(0.55f, 0.22f, 0.20f, 1f);

        /// <summary>Le neutre, pour tout le reste.</summary>
        public static readonly Color Neutre = new Color(1f, 1f, 1f, 0.14f);

        /// <summary>Le texte ordinaire.</summary>
        public static readonly Color Texte = new Color(0.94f, 0.94f, 0.96f, 1f);

        /// <summary>Ce qui accompagne sans être lu : une version, un rappel de touche.</summary>
        public static readonly Color TexteDiscret = new Color(0.94f, 0.94f, 0.96f, 0.55f);

        /// <summary>Le texte posé sur l'accent. Sombre, parce que l'or est clair.</summary>
        public static readonly Color TexteSurAccent = new Color(0.10f, 0.08f, 0.04f, 1f);

        /// <summary>L'intitulé d'une section. Discret et espacé, il sépare sans se faire lire.</summary>
        public static readonly Color Section = new Color(0.93f, 0.74f, 0.32f, 0.75f);

        // ------------------------------------------------------------------ textes

        /// <summary>Le titre du jeu, et lui seul.</summary>
        public const int TailleTitre = 72;

        /// <summary>Le titre d'un écran : ÉQUIPE, PAUSE, BOUTIQUE.</summary>
        public const int TailleEcran = 34;

        /// <summary>L'intitulé d'une section, en capitales.</summary>
        public const int TailleSection = 18;

        /// <summary>Le texte courant, et celui des boutons.</summary>
        public const int TailleCorps = 21;

        /// <summary>Ce qui accompagne : version, rappel de touche, message d'erreur d'un champ.</summary>
        public const int TailleNote = 15;

        // ------------------------------------------------------------------ écarts

        /// <summary>Entre deux choses d'un même groupe.</summary>
        public const float EcartSerre = 8f;

        /// <summary>Entre deux groupes.</summary>
        public const float EcartLarge = 22f;

        /// <summary>La marge intérieure d'un panneau.</summary>
        public const int Marge = 28;

        /// <summary>
        /// Ce qu'un bouton fait, ce dont dépend sa couleur. Trois valeurs, et le reste du montage
        /// n'a jamais à écrire une couleur de bouton lui-même.
        /// </summary>
        public enum Bouton
        {
            /// <summary>Le geste ordinaire.</summary>
            Neutre = 0,

            /// <summary>Celui qu'on vient faire : jouer, valider, acheter.</summary>
            Principal = 1,

            /// <summary>Celui qui détruit et ne se rattrape pas : effacer une sauvegarde.</summary>
            Danger = 2,
        }

        /// <summary>Le fond d'un bouton selon ce qu'il fait.</summary>
        public static Color Fond(Bouton kind)
        {
            switch (kind)
            {
                case Bouton.Principal: return Accent;
                case Bouton.Danger: return Danger;
                default: return Neutre;
            }
        }

        /// <summary>
        /// L'intitulé d'un bouton. Sombre sur l'accent, clair partout ailleurs : un texte blanc sur
        /// or ne se lit pas, et c'est le genre de détail qu'on ne voit qu'une fois le jeu lancé.
        /// </summary>
        public static Color Intitule(Bouton kind)
        {
            return kind == Bouton.Principal ? TexteSurAccent : Texte;
        }
    }
}
