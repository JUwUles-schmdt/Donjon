using Donjon.Core.Ai;
using UnityEngine;

namespace Donjon.Gameplay.Combat
{
    /// <summary>
    /// Ce qui donne à une créature le droit de renoncer : le composant à poser sur celles qui
    /// rompent le combat quand elles sont à bout, et qui reviennent ensuite.
    ///
    /// La décision elle-même est ailleurs, dans <see cref="Morale"/>, en C# pur — elle se lit dans
    /// un test EditMode plutôt qu'en jouant. Ce composant n'apporte que les trois choses qu'un
    /// objet de scène peut apporter : des chiffres réglables au montage, une allure de course
    /// distincte de l'allure de marche, et le fait d'exister ou non sur telle créature.
    ///
    /// <b>Sa seule présence est la décision de conception.</b> On ne le pose pas sur tout ce qui
    /// bouge : le géant du dédale est une masse qui avance et fuir le contredirait, le spectre du
    /// vaisseau fantôme tombe au premier coup et n'a pas le temps d'avoir peur, la tache du ménage
    /// n'a pas d'avis. On le pose sur ce qui a une vie à sauver — un homme d'abordage, un brigand,
    /// un spadassin — et sur le pion, la seule pièce d'échecs qu'on puisse imaginer céder.
    ///
    /// Rien n'en part sur le fil, et c'est voulu. Une fuite se voit de deux façons chez les autres
    /// joueurs : la créature s'éloigne, ce que la réplication de sa pose montre déjà, et elle prend
    /// la couleur de la dérobade, ce que la posture annoncée par sa conduite porte déjà
    /// (<see cref="EnemyStance.Fuite"/>). Un troisième message n'aurait rien dit de plus, et aurait
    /// donné une deuxième version de la même chose — donc, tôt ou tard, deux versions différentes.
    ///
    /// Le pas n'est pas joué par la pompe mais demandé par la conduite, au début du sien. La pompe
    /// joue les conduites dans l'ordre où leurs composants ont été posés, et une créature dont le
    /// moral se serait trouvé recensé après sa conduite aurait décidé de fuir avec un pas de
    /// retard sur ce qu'elle vient d'encaisser — un décalage invisible au montage, et qu'aucune
    /// relecture de ce fichier n'aurait expliqué.
    /// </summary>
    [DisallowMultipleComponent]
    public class EnemyMorale : MonoBehaviour
    {
        [Header("Rupture")]
        [Tooltip("Part de points de vie restants sous laquelle la créature rompt le combat.")]
        [SerializeField, Range(0.05f, 0.9f)] private float _breakBelow = 0.3f;

        [Tooltip("Durée d'une fuite, au bout de laquelle elle revient d'elle-même.")]
        [SerializeField] private float _fleeSeconds = 3.5f;

        [Tooltip("Temps qu'elle doit tenir, revenue, avant de pouvoir rompre à nouveau.")]
        [SerializeField] private float _regroupSeconds = 6f;

        [Tooltip("Nombre de ruptures qu'elle s'autorise. Au-delà, elle reste et se bat.")]
        [SerializeField] private int _breakLimit = 2;

        [Header("Allure")]
        [Tooltip("Ce par quoi sa vitesse est multipliée pendant qu'elle fuit.")]
        [SerializeField, Range(1f, 3f)] private float _fleeSpeedFactor = 1.4f;

        [Tooltip("Distance à laquelle elle cherche à se tenir de ce qu'elle fuit.")]
        [SerializeField] private float _safeDistance = 14f;

        private Morale _morale;

        /// <summary>Vrai tant qu'elle décroche.</summary>
        public bool IsFleeing => Resolve.IsFleeing;

        /// <summary>Ce par quoi multiplier sa vitesse pendant la fuite : on ne détale pas au pas.</summary>
        public float FleeSpeedFactor => _fleeSpeedFactor;

        /// <summary>
        /// Distance au-delà de laquelle elle se juge tirée d'affaire. Une fuite sans borne
        /// emmènerait la créature hors du niveau, où plus rien ne la ferait revenir ; passé cette
        /// distance, elle se retourne sans attendre la fin de son délai.
        /// </summary>
        public float SafeDistance => _safeDistance;

        /// <summary>
        /// Avance le moral d'un pas et rend l'état qui en résulte.
        ///
        /// Appelée par la conduite qui la porte, au début de son propre pas, et seulement là où
        /// cette conduite décide — chez un client, elle rend la main avant d'arriver ici, et le
        /// moral n'y avance jamais. C'est la même règle que partout : ce qui se décide se décide
        /// une fois, chez celui qui simule.
        /// </summary>
        /// <param name="delta">Durée du pas de simulation.</param>
        /// <param name="healthFraction">Points de vie restants, de 0 à 1.</param>
        public bool Step(float delta, float healthFraction)
        {
            return Resolve.Step(delta, healthFraction);
        }

        /// <summary>
        /// La fait revenir tout de suite. Appelée quand la fuite n'a plus de sens : coincée contre
        /// un mur, ou déjà assez loin.
        /// </summary>
        public void Rally()
        {
            Resolve.Rally();
        }

        /// <summary>
        /// Vrai quand cette créature est en train de rompre. Tolérante au composant absent, et
        /// c'est tout son intérêt : une conduite l'interroge sans savoir si la créature qui la
        /// porte a le droit de renoncer, et celle qui ne l'a pas se bat comme avant.
        /// </summary>
        public static bool Flees(EnemyMorale morale)
        {
            return morale != null && morale.IsFleeing;
        }

        /// <summary>
        /// La décision, construite au premier accès plutôt qu'à l'éveil : Unity n'appelle pas
        /// <c>Awake</c> hors mode Lecture, et un test EditMode qui poserait le composant sans le
        /// jouer travaillerait sinon sur une référence nulle.
        /// </summary>
        private Morale Resolve
        {
            get
            {
                if (_morale == null)
                {
                    _morale = new Morale(_breakBelow, _fleeSeconds, _regroupSeconds, _breakLimit);
                }

                return _morale;
            }
        }
    }
}
