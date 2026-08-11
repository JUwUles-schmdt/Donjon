using UnityEngine;

namespace Donjon.Core.Ai
{
    /// <summary>
    /// L'arithmétique de la marche d'une créature : contourner, s'écarter des siens, aborder de
    /// biais. Rien que des directions — ce qui les emprunte, et ce qui décide qu'un mur est là,
    /// vit dans <c>EnemyNavigator</c>, côté jeu.
    ///
    /// Le partage n'est pas de confort. Toute la difficulté d'un déplacement d'ennemi tient dans
    /// deux questions — « quelle direction essayer ensuite ? » et « de combien mes voisins me
    /// poussent-ils ? » — qui sont de l'algèbre pure et qui, écrites côté <c>MonoBehaviour</c>,
    /// n'auraient jamais pu être vérifiées autrement qu'en jouant. Ici, elles se lisent dans un
    /// test EditMode, et les huit niveaux héritent de la même marche.
    ///
    /// Toutes les directions sont plates : la hauteur ne fait pas partie de ce que décide une
    /// conduite, et un ennemi qui viserait légèrement vers le haut ou vers le bas décollerait ou
    /// s'enfoncerait d'un pas de simulation à l'autre.
    /// </summary>
    public static class Steering
    {
        /// <summary>
        /// Combien de directions l'éventail propose avant d'abandonner : la voulue, puis trois
        /// écarts de chaque côté. Au-delà de cent cinq degrés, on ne contourne plus un obstacle,
        /// on repart d'où l'on vient — et ce demi-tour appartient à la conduite, qui seule sait
        /// s'il a un sens pour elle.
        /// </summary>
        public const int DetourAttempts = 7;

        /// <summary>Écart entre deux essais successifs de l'éventail.</summary>
        private const float DetourStepDegrees = 35f;

        /// <summary>
        /// La direction du n-ième essai de contournement, en partant de celle qu'on voulait
        /// prendre.
        ///
        /// L'éventail alterne d'un côté puis de l'autre — droit devant, puis un peu à droite, puis
        /// un peu à gauche, et ainsi de suite en s'écartant. C'est ce qui donne le longement de
        /// mur : contre une paroi oblique, le premier essai qui passe est celui qui la suit, et la
        /// créature glisse le long au lieu de s'arrêter net ou de repartir au hasard.
        ///
        /// Le côté d'abord essayé se choisit par créature (<paramref name="preferRight"/>) et non
        /// une fois pour toutes. Deux gardes qui se présentent ensemble devant le même pilier le
        /// contournent sinon par le même bord, se poussent l'une l'autre et ressortent en file :
        /// avec des préférences opposées, elles le prennent en tenaille, ce qui est exactement ce
        /// qu'on voudrait leur voir faire.
        /// </summary>
        /// <param name="desired">La direction voulue. Rendue telle quelle si elle est nulle.</param>
        /// <param name="attempt">Rang de l'essai, de 0 à <see cref="DetourAttempts"/> exclu.</param>
        /// <param name="preferRight">Vrai pour tenter la droite avant la gauche.</param>
        public static Vector3 Detour(Vector3 desired, int attempt, bool preferRight)
        {
            Vector3 flat = Flatten(desired);

            if (flat == Vector3.zero)
            {
                return Vector3.zero;
            }

            if (attempt <= 0)
            {
                return flat.normalized;
            }

            // Les essais vont par paires : 1 et 2 au premier écart, 3 et 4 au deuxième. L'impair
            // part du côté préféré, le pair du côté opposé.
            float magnitude = ((attempt + 1) / 2) * DetourStepDegrees;
            bool toTheRight = (attempt % 2 == 1) == preferRight;

            return Turn(flat, toTheRight ? magnitude : -magnitude);
        }

        /// <summary>
        /// De combien un voisin pousse celui qui l'approche : une direction plate qui s'en éloigne,
        /// d'autant plus forte qu'il est près, nulle au-delà du rayon.
        ///
        /// Sans cette poussée, une vague entière converge vers le même joueur par la même ligne et
        /// finit empilée dans un seul corps : on ne voit plus qu'une créature, on n'en frappe
        /// qu'une, et le nombre — la seule chose qu'une vague oppose — ne compte plus. Avec elle,
        /// les créatures s'ouvrent en arc et arrivent par plusieurs côtés à la fois.
        ///
        /// Deux corps exactement au même point ne se poussent pas : il n'y a pas de direction à
        /// rendre, et en inventer une reviendrait à choisir un côté au hasard, donc à faire diverger
        /// deux machines qui rejoueraient le calcul. Le cas se dénoue de lui-même au pas suivant,
        /// les deux corps n'ayant aucune raison d'avancer à la même vitesse.
        /// </summary>
        /// <param name="self">Position de celui qui subit la poussée.</param>
        /// <param name="neighbour">Position du voisin qui pousse.</param>
        /// <param name="radius">Distance au-delà de laquelle le voisin ne gêne plus.</param>
        /// <returns>Une direction plate de longueur 0 à 1.</returns>
        public static Vector3 Push(Vector3 self, Vector3 neighbour, float radius)
        {
            if (radius <= 0f)
            {
                return Vector3.zero;
            }

            Vector3 away = Flatten(self - neighbour);
            float distance = away.magnitude;

            if (distance <= 0.0001f || distance >= radius)
            {
                return Vector3.zero;
            }

            return (away / distance) * (1f - distance / radius);
        }

        /// <summary>
        /// Mêle la direction voulue et la poussée des voisins, et rend une direction unitaire.
        ///
        /// La poussée pèse, elle ne commande pas : une créature qui suivrait ses voisins plus que
        /// sa cible tournerait le dos au combat dès qu'elles sont trois. Le poids reste donc
        /// inférieur à un, et la direction voulue l'emporte toujours à distance égale.
        /// </summary>
        public static Vector3 Blend(Vector3 desired, Vector3 push, float pushWeight)
        {
            Vector3 flat = Flatten(desired);
            Vector3 mixed = flat + Flatten(push) * Mathf.Max(0f, pushWeight);

            if (mixed.sqrMagnitude <= 0.0001f)
            {
                return flat == Vector3.zero ? Vector3.zero : flat.normalized;
            }

            return mixed.normalized;
        }

        /// <summary>
        /// La direction d'approche d'une cible, prise de biais tant qu'on est loin et redressée en
        /// arrivant.
        ///
        /// Une créature qui va droit sur un joueur se combat en reculant : elle reste dans l'axe du
        /// coup, image après image, et viser revient à ne pas bouger la souris. Une approche
        /// oblique oblige à suivre, et deux créatures aux biais opposés se présentent des deux
        /// côtés au lieu de faire la queue dans le même couloir de tir.
        ///
        /// Le biais se referme à l'approche : arrivée au contact, une créature qui contournerait
        /// encore tournerait indéfiniment autour de sa cible sans jamais la frapper.
        /// </summary>
        /// <param name="self">Position de la créature.</param>
        /// <param name="target">Position de ce qu'elle rejoint.</param>
        /// <param name="bias">Biais propre à la créature, de -1 (par la gauche) à +1 (par la droite).</param>
        /// <param name="closeRange">Distance en deçà de laquelle elle va droit au but.</param>
        /// <param name="maxDegrees">Écart maximal à l'axe, atteint au loin.</param>
        public static Vector3 Approach(Vector3 self, Vector3 target, float bias, float closeRange, float maxDegrees)
        {
            Vector3 toTarget = Flatten(target - self);
            float distance = toTarget.magnitude;

            if (distance <= 0.0001f)
            {
                return Vector3.zero;
            }

            Vector3 direction = toTarget / distance;

            if (distance <= closeRange || closeRange <= 0f)
            {
                return direction;
            }

            // L'écart s'ouvre sur la longueur du secteur d'approche, puis plafonne : c'est ce qui
            // fait un arc et non un virage sec quand la cible s'éloigne d'un pas.
            float openness = Mathf.Clamp01((distance - closeRange) / closeRange);
            return Turn(direction, maxDegrees * Mathf.Clamp(bias, -1f, 1f) * openness);
        }

        /// <summary>
        /// Fait tourner une direction plate autour de la verticale. Un angle positif tourne vers la
        /// droite de la direction donnée, comme le ferait celui qui la suit.
        /// </summary>
        public static Vector3 Turn(Vector3 direction, float degrees)
        {
            Vector3 flat = Flatten(direction);

            if (flat == Vector3.zero)
            {
                return Vector3.zero;
            }

            float radians = degrees * Mathf.Deg2Rad;
            float cos = Mathf.Cos(radians);
            float sin = Mathf.Sin(radians);

            // La droite d'une direction plate, la verticale étant l'axe : (x, 0, z) donne (z, 0, -x).
            Vector3 right = new Vector3(flat.z, 0f, -flat.x);
            return (flat * cos + right * sin).normalized;
        }

        /// <summary>Ramène une direction au plan du sol, sans la normaliser.</summary>
        private static Vector3 Flatten(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude <= 0.000001f ? Vector3.zero : direction;
        }
    }
}
