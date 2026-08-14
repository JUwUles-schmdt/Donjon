using UnityEngine;

namespace Donjon.Core.Ai
{
    /// <summary>
    /// Le moral d'une créature : à partir de quand elle rompt le combat, et au bout de combien de
    /// temps elle revient.
    ///
    /// Tout le bestiaire marchait jusqu'ici vers l'équipe jusqu'à tomber. Cela ne se joue pas :
    /// une bête qui avance quoi qu'il arrive ne demande qu'à être visée, et l'équipe apprend en
    /// deux salles qu'il n'y a jamais rien d'autre à décider que l'ordre dans lequel elle abat ce
    /// qui vient. Une bête qui décroche à bout de forces rend au contraire chaque coup lisible :
    /// l'achever coûte de la poursuivre, la laisser partir la fait revenir.
    ///
    /// Trois règles, et elles tiennent ensemble :
    ///
    /// <list type="number">
    /// <item>Elle ne rompt qu'une fois vraiment entamée, et elle revient au bout d'un temps fixe.
    /// Une fuite qui durerait tant que la blessure dure ne finirait jamais — rien ne soigne un
    /// ennemi dans ce jeu.</item>
    /// <item>Elle ne peut pas rompre deux fois de suite : il lui faut d'abord tenir un moment.
    /// Sans ce délai, une créature au seuil repartirait à la seconde où elle revient, et
    /// passerait le combat entier à faire l'aller-retour au bord du champ de vision.</item>
    /// <item>Elle n'a qu'un nombre fini de ruptures. La dernière fois, elle reste et se bat. C'est
    /// ce qui empêche le combat de se gagner en attendant, et ce qui fait qu'une créature acculée
    /// devient plus dangereuse au lieu de devenir plus lâche.</item>
    /// </list>
    ///
    /// Le temps s'accumule ici, pas de pas de simulation en pas de simulation, exactement comme
    /// les délais des conduites : <c>Time.time</c> ne bouge pas entre deux pas rejoués dans la
    /// même image de rattrapage, et un moral qui s'y fierait tiendrait ses comptes à la mauvaise
    /// cadence dès que le simulateur rattrape un retard.
    ///
    /// Rien ici ne connaît Unity au-delà de l'arithmétique : c'est une décision, pas un
    /// déplacement. Ce qu'on en fait — vers où l'on part, jusqu'où l'on va — appartient à la
    /// conduite qui la porte.
    /// </summary>
    public sealed class Morale
    {
        /// <summary>
        /// Marge sous laquelle une échéance est tenue pour atteinte, bien plus petite qu'un pas de
        /// simulation ordinaire.
        ///
        /// <see cref="_time"/> s'accumule pas à pas par additions successives de 0,1 f en général,
        /// alors que <see cref="_rallyAt"/> et <see cref="_canBreakAt"/> se calculent en une seule
        /// addition au moment de la rupture. 0,1 n'a pas de représentation exacte en virgule
        /// flottante : les deux calculs n'arrondissent pas forcément vers le même bit, et deux
        /// compilateurs différents — celui d'Unity en partie, un autre hors éditeur — n'arrondissent
        /// pas non plus forcément de la même façon la même suite d'additions. Le seuil franchissait
        /// donc un pas en avance ou en retard selon l'endroit où le test tournait, pour une durée
        /// simulée strictement identique. Cette marge absorbe cet écart sans en introduire un
        /// nouveau : elle vaut un millième de pas, très en dessous de ce qu'une dérive de quelques
        /// dizaines d'additions peut produire.
        /// </summary>
        private const float Epsilon = 0.0001f;

        private readonly float _breakBelow;
        private readonly float _fleeSeconds;
        private readonly float _regroupSeconds;
        private readonly int _breakLimit;

        private float _time;
        private float _rallyAt;
        private float _canBreakAt;
        private int _breaksUsed;
        private bool _isFleeing;

        /// <param name="breakBelow">Part de points de vie restants sous laquelle elle rompt, de 0 à 1.</param>
        /// <param name="fleeSeconds">Durée d'une fuite, au bout de laquelle elle revient d'elle-même.</param>
        /// <param name="regroupSeconds">Temps qu'elle doit tenir, revenue, avant de pouvoir rompre à nouveau.</param>
        /// <param name="breakLimit">Nombre de ruptures qu'elle s'autorise. Au-delà, elle reste et se bat.</param>
        public Morale(float breakBelow, float fleeSeconds, float regroupSeconds, int breakLimit)
        {
            _breakBelow = Mathf.Clamp01(breakBelow);
            _fleeSeconds = Mathf.Max(0f, fleeSeconds);
            _regroupSeconds = Mathf.Max(0f, regroupSeconds);
            _breakLimit = Mathf.Max(0, breakLimit);
        }

        /// <summary>Vrai tant qu'elle décroche : la conduite qui la porte doit alors s'éloigner.</summary>
        public bool IsFleeing => _isFleeing;

        /// <summary>Combien de ruptures il lui reste. Zéro veut dire qu'elle ne partira plus.</summary>
        public int BreaksLeft => _breakLimit - _breaksUsed;

        /// <summary>Le seuil de rupture, pour qui veut le montrer ou le régler.</summary>
        public float BreakBelow => _breakBelow;

        /// <summary>
        /// Avance d'un pas et rend l'état qui en résulte.
        ///
        /// La part de points de vie est passée à chaque pas plutôt que retenue : le moral ne tient
        /// pas de compte des dégâts, il constate une situation. C'est ce qui lui permet de valoir
        /// pour une créature qui porte ses points de vie elle-même comme pour une autre qui les
        /// délègue, sans rien savoir ni de l'une ni de l'autre.
        /// </summary>
        /// <param name="delta">Durée du pas de simulation qui vient de s'écouler.</param>
        /// <param name="healthFraction">Points de vie restants, de 0 à 1.</param>
        /// <returns>Vrai si elle est en fuite à l'issue de ce pas.</returns>
        public bool Step(float delta, float healthFraction)
        {
            _time += Mathf.Max(0f, delta);

            if (_isFleeing)
            {
                if (_time >= _rallyAt - Epsilon)
                {
                    Rally();
                }

                return _isFleeing;
            }

            // Une créature abattue ne rompt pas : elle est déjà partie. Le cas se présente pendant
            // l'image où ses points de vie tombent à zéro et où sa chute n'a pas encore été jouée.
            if (healthFraction <= 0f || healthFraction > _breakBelow)
            {
                return false;
            }

            if (BreaksLeft <= 0 || _time < _canBreakAt - Epsilon)
            {
                return false;
            }

            _breaksUsed++;
            _isFleeing = true;
            _rallyAt = _time + _fleeSeconds;
            return true;
        }

        /// <summary>
        /// La fait revenir tout de suite, et referme le délai avant sa prochaine rupture.
        ///
        /// Appelée quand la fuite n'a plus de sens : une créature coincée dans un cul-de-sac
        /// continuerait sinon de pousser contre la pierre en tournant le dos à ce qui la frappe,
        /// ce qui est la seule façon de rendre une fuite ridicule.
        /// </summary>
        public void Rally()
        {
            if (!_isFleeing)
            {
                return;
            }

            _isFleeing = false;
            _canBreakAt = _time + _regroupSeconds;
        }
    }
}
