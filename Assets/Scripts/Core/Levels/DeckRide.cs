using UnityEngine;

namespace Donjon.Core.Levels
{
    /// <summary>
    /// Ce qu'un plancher mobile fait à ceux qui se trouvent dessus, et à ceux qu'il rattrape.
    ///
    /// Trois questions, et rien d'autre : qui se tient sur le pont, où ce pont l'a emmené une fois
    /// qu'il a bougé, et où repousser celui que la coque est en train d'avaler. Elles vivent ici,
    /// en logique pure, pour la même raison que <see cref="HullBounds"/> : un défaut de plancher
    /// mobile ne se voit qu'en jouant tant que le calcul reste enfermé dans un <c>MonoBehaviour</c>,
    /// et celui-ci s'est déjà payé trois corrections successives sans qu'aucune ne soit éprouvée
    /// ailleurs que sur l'écran de celui qui la testait.
    ///
    /// <b>Le transport se dit en déplacement, pas en vitesse.</b> La version précédente donnait au
    /// passager la vitesse du navire, à charge pour lui de l'intégrer de son côté. Cela ne pouvait
    /// pas être juste : une vitesse ne dit rien d'un virage, et un joueur planté au milieu d'un pont
    /// qui pivote doit décrire le même arc que lui — la vitesse, elle, l'envoyait tout droit et le
    /// faisait sortir par le bordé. Le déplacement réel entre deux poses dit les deux d'un coup, la
    /// route et le virage, et il ne dépend d'aucune cadence.
    /// </summary>
    public static class DeckRide
    {
        /// <summary>
        /// Vrai quand ce point du monde se trouve dans le volume du pont.
        ///
        /// Le volume est donné dans le repère local du plancher — centre et côtés — parce que c'est
        /// ainsi qu'une boîte de collision est écrite, et que le navire n'a pas une échelle
        /// uniforme : une taille exprimée en unités du monde y serait déformée dès qu'on la
        /// rabattrait. Le rabattement se fait donc dans son repère à lui, ce qui fait qu'un bateau
        /// qui vire emporte son volume avec lui — une boîte alignée sur le monde ne saurait pas.
        /// </summary>
        public static bool Contains(
            Vector3 deckPosition,
            Quaternion deckRotation,
            Vector3 deckScale,
            Vector3 volumeCenter,
            Vector3 volumeSize,
            Vector3 world)
        {
            Vector3 local = Conjugate(deckRotation) * (world - deckPosition);

            local = new Vector3(
                Divide(local.x, deckScale.x),
                Divide(local.y, deckScale.y),
                Divide(local.z, deckScale.z)) - volumeCenter;

            return Mathf.Abs(local.x) <= Mathf.Abs(volumeSize.x) * 0.5f
                   && Mathf.Abs(local.y) <= Mathf.Abs(volumeSize.y) * 0.5f
                   && Mathf.Abs(local.z) <= Mathf.Abs(volumeSize.z) * 0.5f;
        }

        /// <summary>
        /// Où le plancher a emmené un point, entre la pose qu'il avait et celle qu'il a.
        ///
        /// C'est un transport rigide : le point est lu dans l'ancien repère et relu dans le nouveau.
        /// Il en sort la translation <b>et</b> l'arc du virage, ce qui est exactement ce que subit
        /// quelqu'un qui se tient debout sans bouger sur un pont qui manœuvre.
        ///
        /// Ce que le passager fait de ses jambes ne passe pas par ici et n'a pas à en tenir compte :
        /// son pas s'ajoute à ce transport, il ne le remplace pas.
        /// </summary>
        public static Vector3 Carry(
            Vector3 previousPosition,
            Quaternion previousRotation,
            Vector3 currentPosition,
            Quaternion currentRotation,
            Vector3 world)
        {
            Vector3 local = Conjugate(previousRotation) * (world - previousPosition);

            return currentPosition + currentRotation * local;
        }

        /// <summary>
        /// Où repousser quelqu'un que la coque est en train d'avaler, ou <c>false</c> s'il n'y est
        /// pas. Rend le point où le sortir, au ras du bordé qu'il traversait.
        ///
        /// Un navire et une charrette écrivent leur position sans rien demander à la physique — ils
        /// sont menés au pas de simulation, et une requête de collision y donnerait un résultat qui
        /// dépend de l'ordre des images. Ce qu'ils rattrapent n'est donc jamais poussé : ils passent
        /// au travers, et le passager se retrouve enfermé dans la coque, coincé pour de bon puisque
        /// son propre déplacement le fait glisser contre les parois de l'intérieur.
        ///
        /// La sortie se cherche <b>à plat</b>, sur l'axe qui demande le moins de chemin. Quelqu'un
        /// rattrapé par l'étrave est repoussé droit devant, quelqu'un pris par le travers est
        /// repoussé sur le côté — chacun du côté par lequel il entrait. Jamais par le haut : un
        /// joueur éjecté sur le pont depuis dessous arriverait à travers le plancher.
        /// </summary>
        public static bool TryPushOut(
            Vector3 hullPosition,
            Quaternion hullRotation,
            Vector3 hullScale,
            Vector3 world,
            float radius,
            float halfHeight,
            out Vector3 pushed)
        {
            pushed = world;

            Vector3 local = Conjugate(hullRotation) * (world - hullPosition);
            Vector3 half = new Vector3(
                Mathf.Abs(hullScale.x) * 0.5f,
                Mathf.Abs(hullScale.y) * 0.5f,
                Mathf.Abs(hullScale.z) * 0.5f);

            // La hauteur départage d'abord, et sans marge de sécurité vers le haut : celui qui se
            // tient sur le pont affleure le sommet de la coque, et une borne trop généreuse le
            // prendrait pour un intrus à repousser. Le passager, lui, est déjà emmené par ailleurs.
            float verticalReach = half.y + halfHeight - StandingClearance;

            if (verticalReach <= 0f || Mathf.Abs(local.y) >= verticalReach)
            {
                return false;
            }

            float outX = half.x + radius - Mathf.Abs(local.x);
            float outZ = half.z + radius - Mathf.Abs(local.z);

            if (outX <= 0f || outZ <= 0f)
            {
                return false;
            }

            // Le moins de chemin l'emporte. À égalité on sort par le travers plutôt que par
            // l'étrave : une coque est plus longue que large, et l'égalité ne se produit qu'aux
            // quatre coins, où pousser vers l'avant remettrait l'intrus sur la route.
            if (outX <= outZ)
            {
                local.x = Sign(local.x) * (half.x + radius);
            }
            else
            {
                local.z = Sign(local.z) * (half.z + radius);
            }

            pushed = hullPosition + hullRotation * local;
            return true;
        }

        /// <summary>
        /// Le jeu laissé au sommet de la coque, pour que se tenir debout sur le pont ne compte pas
        /// comme être dedans. Cinq centimètres : de quoi absorber l'adhérence qui plaque l'avatar
        /// sur son plancher, pas assez pour laisser passer une jambe.
        /// </summary>
        private const float StandingClearance = 0.05f;

        /// <summary>
        /// La rotation inverse, écrite à la main plutôt que prise à <c>Quaternion.Inverse</c> — un
        /// appel au moteur rendrait ce fichier injouable hors de l'éditeur, c'est-à-dire
        /// intestable. Voir la même remarque dans <see cref="HullBounds"/>.
        /// </summary>
        private static Quaternion Conjugate(Quaternion rotation)
        {
            return new Quaternion(-rotation.x, -rotation.y, -rotation.z, rotation.w);
        }

        /// <summary>
        /// La division d'un rabattement par une échelle. Une échelle nulle rend zéro plutôt qu'un
        /// infini : un plancher aplati n'emmène personne, il ne doit pas empoisonner le calcul.
        /// </summary>
        private static float Divide(float value, float scale)
        {
            return Mathf.Approximately(scale, 0f) ? 0f : value / scale;
        }

        /// <summary>
        /// Le côté par lequel sortir. Zéro compte comme positif : quelqu'un pile sur l'axe de la
        /// coque n'a pas de bord à préférer, et il en faut bien un.
        /// </summary>
        private static float Sign(float value)
        {
            return value < 0f ? -1f : 1f;
        }
    }
}
