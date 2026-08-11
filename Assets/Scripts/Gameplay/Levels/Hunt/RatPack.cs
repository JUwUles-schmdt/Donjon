using System.Collections.Generic;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Hunt
{
    /// <summary>
    /// Le registre des alphas en jeu : ce par quoi un rat commun sait s'il est mené.
    ///
    /// Un registre plutôt qu'une recherche. Sans lui, chaque rat devrait parcourir toutes les
    /// créatures de la cave à chaque pas de simulation pour y chercher un alpha — dix-huit bêtes
    /// qui en interrogent dix-huit, soixante fois par seconde, pour une réponse qui est « non »
    /// dans les deux tiers des visites. Les alphas se comptent sur les doigts d'une main, et c'est
    /// eux qu'il faut tenir, pas la meute.
    ///
    /// L'ascendant est une portée et non une consigne : l'alpha n'ordonne rien à personne et ne
    /// tient aucune liste de ses sujets. Chaque rat regarde s'il en a un assez près, et se décide
    /// seul. C'est ce qui fait qu'un alpha qui tombe désarme la cave sans qu'il faille prévenir
    /// quiconque — il quitte le registre, et la question suivante trouve « non ».
    ///
    /// Rien ici ne traverse le réseau, et rien n'a à le faire : la question n'est posée que dans un
    /// pas de conduite, lequel ne s'exécute que là où l'on simule la bête. Ce qui en sort — une
    /// bête qui vient au lieu de fuir — se voit ailleurs par sa pose et par sa posture, comme tout
    /// le reste du bestiaire.
    /// </summary>
    public static class RatPack
    {
        private static readonly List<Rat> s_alphas = new List<Rat>();

        /// <summary>Les alphas en jeu. Vide dans la plupart des visites, et c'est voulu.</summary>
        public static IReadOnlyList<Rat> Alphas => s_alphas;

        /// <summary>Inscrit un alpha. Appelé par le rat lui-même à son entrée en jeu.</summary>
        public static void Register(Rat alpha)
        {
            if (alpha != null && !s_alphas.Contains(alpha))
            {
                s_alphas.Add(alpha);
            }
        }

        /// <summary>
        /// Retire un alpha, qu'il soit tombé ou emporté par un changement de scène. Les deux se
        /// valent ici : ce qui compte est qu'un alpha qui n'est plus là ne mène plus personne.
        /// </summary>
        public static void Forget(Rat alpha)
        {
            s_alphas.Remove(alpha);
        }

        /// <summary>
        /// Vrai si un alpha vivant se trouve assez près de ce point pour y entraîner les communs.
        ///
        /// La portée est celle de l'alpha et non celle du rat qui interroge : c'est l'ascendant
        /// d'une bête sur les autres, et il n'y a aucune raison qu'il vaille moins pour un rat
        /// timide que pour un rat téméraire. Un seul chiffre à régler, sur la seule bête qui le
        /// porte.
        /// </summary>
        public static bool IsLed(Vector3 position)
        {
            for (int i = 0; i < s_alphas.Count; i++)
            {
                Rat alpha = s_alphas[i];

                if (alpha == null || !alpha.IsAlive)
                {
                    continue;
                }

                Vector3 delta = alpha.transform.position - position;
                delta.y = 0f;

                if (delta.sqrMagnitude <= alpha.RallyRadius * alpha.RallyRadius)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
