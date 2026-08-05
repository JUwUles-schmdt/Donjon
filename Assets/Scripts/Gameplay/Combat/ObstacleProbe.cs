using Donjon.Core.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Combat
{
    /// <summary>
    /// Le coup de sonde que donne un ennemi avant d'avancer.
    ///
    /// Tout le bestiaire se déplace en écrivant sa position à chaque image, sans passer par la
    /// physique : c'est ce qui le rend simple à écrire et prévisible à jouer, mais rien ne l'arrête
    /// devant un mur. Les pièces d'échecs traversaient les cloisons de leur salle, les rats la
    /// paroi de la cave, l'alien la muraille de son arène — tous poursuivaient l'équipe à travers
    /// le décor comme s'il n'existait pas.
    ///
    /// Ce qui porte des points de vie ne barre pas la route : joueurs, autres ennemis, charrette à
    /// escorter. Sans cette règle, une bête acculée par l'équipe se croirait bloquée de tous les
    /// côtés et s'arrêterait au moment précis où elle devrait fuir, et deux gardes côte à côte se
    /// coinceraient l'un l'autre. Ne barre la route que ce qui n'a pas de vie à perdre : les murs.
    /// </summary>
    public static class ObstacleProbe
    {
        /// <summary>Hauteur du rayon : au ras du sol, il rencontrerait le plancher au premier faux plat.</summary>
        private const float ProbeHeight = 0.4f;

        /// <summary>
        /// Le tampon des sondes, partagé : elles sont tirées les unes après les autres dans la
        /// même image, et un tableau par ennemi serait autant d'allocations pour rien.
        /// </summary>
        private static readonly RaycastHit[] s_hits = new RaycastHit[8];

        /// <summary>
        /// Vrai quand du décor barre le pas suivant. La largeur du corps s'ajoute à la distance :
        /// un ennemi doit s'arrêter avant de toucher le mur, pas au moment où il entre dedans.
        /// </summary>
        public static bool IsBlocked(Transform mover, Vector3 direction, float distance, float bodyRadius = 0.5f)
        {
            if (mover == null || direction.sqrMagnitude <= 0.0001f)
            {
                return false;
            }

            Vector3 origin = mover.position + Vector3.up * ProbeHeight;
            int count = Physics.RaycastNonAlloc(
                origin,
                direction.normalized,
                s_hits,
                distance + bodyRadius,
                ~0,
                QueryTriggerInteraction.Ignore);

            for (int i = 0; i < count; i++)
            {
                Collider hit = s_hits[i].collider;

                if (hit == null || hit.transform.IsChildOf(mover))
                {
                    continue;
                }

                // Ce qui peut être blessé est vivant, ou bien c'est ce qu'on vient casser : dans
                // les deux cas, on ne s'arrête pas devant.
                if (hit.GetComponentInParent<IDamageable>() != null)
                {
                    continue;
                }

                return true;
            }

            return false;
        }
    }
}
