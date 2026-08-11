using System.Collections.Generic;
using Donjon.Core.Ai;
using UnityEngine;

namespace Donjon.Gameplay.Combat
{
    /// <summary>
    /// La marche commune du bestiaire : contourner ce qui barre, s'écarter des siens, et n'avancer
    /// que là où l'on peut.
    ///
    /// Jusqu'ici, chaque conduite écrivait la même chose : une sonde devant, et si ça bloque, on
    /// n'avance pas. Le résultat se voyait partout — une créature arrêtée net contre l'angle d'un
    /// mur qu'il aurait suffi de longer d'un demi-pas, une vague entière empilée dans un seul corps
    /// parce que toutes visaient le même joueur par la même ligne, et une bête qui poussait contre
    /// la pierre en tremblant jusqu'à ce qu'on l'abatte. Le décor y gagnait des adversaires, l'équipe
    /// n'y gagnait rien.
    ///
    /// Ce qui est décidé ici : un éventail de directions autour de celle qu'on voulait, essayées de
    /// la plus proche à la plus écartée, et la poussée des voisins mêlée à la demande avant même
    /// d'essayer. Ce qui n'y est pas : où l'on veut aller, et pourquoi. Cela reste l'affaire de
    /// chaque conduite — c'est bien ce qui distingue un rat d'un géant.
    ///
    /// Rien n'y touche au réseau, et c'est voulu : ce fichier n'est appelé que depuis un pas de
    /// conduite, lequel s'est déjà demandé s'il était simulé ici. Le faire redemander à chaque essai
    /// de direction n'aurait rien protégé de plus et aurait mis la question à un endroit où on ne la
    /// cherche pas.
    /// </summary>
    public static class EnemyNavigator
    {
        /// <summary>
        /// Poids de la poussée des voisins devant la direction voulue. En dessous d'un : une
        /// créature qui écouterait ses voisins plus que sa cible tournerait le dos au combat dès
        /// qu'elles sont trois.
        /// </summary>
        private const float CrowdWeight = 0.7f;

        /// <summary>
        /// Ce que la poussée des voisins mesure, en largeurs de corps. Deux corps ne se gênent
        /// qu'une fois presque au contact : un rayon plus large ferait s'éviter des créatures qui
        /// n'ont pas encore de raison de se voir, et l'arc d'approche s'ouvrirait sur toute la salle.
        /// </summary>
        private const float CrowdRadiusInBodies = 2.6f;

        /// <summary>
        /// Écart maximal à l'axe d'une approche, pris au loin et refermé à l'arrivée. Quarante
        /// degrés suffisent à sortir de la ligne de tir sans que la créature ait l'air de ne pas
        /// savoir où elle va.
        /// </summary>
        private const float ApproachDegrees = 40f;

        /// <summary>
        /// Avance d'un pas dans la direction voulue, ou dans la plus proche qui soit libre.
        ///
        /// La poussée des voisins est mêlée à la demande avant l'éventail, et non après : une
        /// direction corrigée par ses voisins peut se retrouver dans un mur, et c'est alors à
        /// l'éventail de la rattraper. L'inverse aurait laissé la correction annuler le
        /// contournement qu'on venait de trouver.
        /// </summary>
        /// <returns>Vrai si le pas a pu se faire — faux si tout l'éventail était barré.</returns>
        public static bool Advance(Transform mover, Vector3 desired, float speed, float delta, float bodyRadius)
        {
            Vector3 direction = Choose(mover, desired, speed * delta, bodyRadius);

            if (direction == Vector3.zero)
            {
                return false;
            }

            // La hauteur reste celle où la créature était : une direction est plate, mais un
            // terrain ne l'est pas toujours, et cumuler les pas ferait dériver l'altitude.
            Vector3 step = direction * (speed * delta);
            Vector3 position = mover.position + step;
            mover.position = new Vector3(position.x, mover.position.y, position.z);
            mover.rotation = Quaternion.LookRotation(direction);
            return true;
        }

        /// <summary>
        /// La direction libre la plus proche de celle qu'on voulait, une fois les voisins pris en
        /// compte. Rend la direction nulle quand tout l'éventail est barré — un cul-de-sac, ou un
        /// coin de salle : à la conduite de décider ce que cela veut dire pour elle.
        /// </summary>
        public static Vector3 Choose(Transform mover, Vector3 desired, float step, float bodyRadius)
        {
            if (mover == null)
            {
                return Vector3.zero;
            }

            Vector3 wanted = Steering.Blend(desired, CrowdPush(mover, bodyRadius * CrowdRadiusInBodies), CrowdWeight);

            if (wanted == Vector3.zero)
            {
                return Vector3.zero;
            }

            bool preferRight = PrefersRight(mover);

            for (int attempt = 0; attempt < Steering.DetourAttempts; attempt++)
            {
                Vector3 candidate = Steering.Detour(wanted, attempt, preferRight);

                if (!ObstacleProbe.IsBlocked(mover, candidate, step, bodyRadius))
                {
                    return candidate;
                }
            }

            return Vector3.zero;
        }

        /// <summary>
        /// La direction d'approche d'une cible : de biais tant qu'on est loin, droite en arrivant.
        /// Le biais est propre à la créature, ce qui fait qu'une vague se présente en arc plutôt
        /// qu'en file.
        /// </summary>
        public static Vector3 Approach(Transform mover, Vector3 target, float closeRange)
        {
            if (mover == null)
            {
                return Vector3.zero;
            }

            return Steering.Approach(mover.position, target, FlankBias(mover), closeRange, ApproachDegrees);
        }

        /// <summary>
        /// De combien les autres créatures repoussent celle-ci. La somme n'est pas normalisée :
        /// c'est ce qui fait qu'un corps isolé gêne à peine et que trois corps serrés écartent
        /// vraiment.
        /// </summary>
        public static Vector3 CrowdPush(Transform mover, float radius)
        {
            Vector3 push = Vector3.zero;
            IReadOnlyList<NetworkedEnemy> all = NetworkedEnemy.All;

            for (int i = 0; i < all.Count; i++)
            {
                NetworkedEnemy other = all[i];

                if (other == null || other.transform == mover || other.transform.IsChildOf(mover))
                {
                    continue;
                }

                push += Steering.Push(mover.position, other.transform.position, radius);
            }

            return push;
        }

        /// <summary>
        /// Le côté par lequel cette créature contourne d'abord. Deux voisines n'ayant pas le même
        /// numéro d'objet, elles ne prennent pas le même bord, et c'est tout ce qu'on demande.
        /// </summary>
        public static bool PrefersRight(Transform mover)
        {
            return (Fingerprint(mover) & 1) == 0;
        }

        /// <summary>Le biais d'approche de cette créature : par la gauche, ou par la droite.</summary>
        public static float FlankBias(Transform mover)
        {
            // Quatre valeurs plutôt que deux : deux créatures du même bord ne prennent pas
            // exactement le même arc, et une vague s'ouvre en éventail au lieu de se scinder en
            // deux colonnes.
            switch (Fingerprint(mover) & 3)
            {
                case 0:
                    return 1f;
                case 1:
                    return -1f;
                case 2:
                    return 0.5f;
                default:
                    return -0.5f;
            }
        }

        /// <summary>
        /// Le chiffre stable dont se déduisent les préférences de cette créature : son numéro
        /// d'objet, et rien de plus savant.
        ///
        /// Ce numéro est local à la machine, et l'identité réseau ne ferait pas mieux ici : elle
        /// n'est attribuée qu'à la naissance de l'objet chez le simulateur, donc après l'éveil du
        /// composant, et elle vaut zéro tant qu'on n'est pas en partie. Cela n'a de toute façon
        /// aucune portée sur le fil — seule la machine qui simule la créature emprunte cette
        /// marche, et ce qui en sort voyage sous forme de pose répliquée, pas de décision rejouée.
        /// </summary>
        private static int Fingerprint(Transform mover)
        {
            return mover == null ? 0 : mover.GetInstanceID() & int.MaxValue;
        }
    }
}
