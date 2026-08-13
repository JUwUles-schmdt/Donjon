using Donjon.Core.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// Le venin que porte un joueur : des dégâts qui continuent de tomber après le coup qui les a
    /// posés.
    ///
    /// C'est le premier mal du jeu qu'on ne règle pas en reculant. Tout ce qui frappe jusqu'ici — un
    /// pirate, une pièce d'échecs, un boulet — se traite en n'étant plus là au moment du coup, et
    /// c'est la leçon que le télégraphe enseigne. Le venin dit l'inverse : le coup est passé, il est
    /// trop tard, et il reste à décider si l'on continue ou si l'on prend le temps de se retirer.
    /// Sans cela, le rat toxique ne serait qu'un rat enragé qui mord moins fort.
    ///
    /// Le venin ne s'empile pas en durée mais en intensité, et sa durée se recharge. Deux morsures
    /// coup sur coup font donc mal deux fois plus vite plutôt que deux fois plus longtemps : c'est
    /// ce qui rend une nuée de rats toxiques dangereuse sur le moment, sans qu'un joueur mordu six
    /// fois passe la minute suivante à regarder sa barre descendre sans rien pouvoir y faire.
    ///
    /// Il descend par petits coups réguliers plutôt qu'en continu : une barre de vie qui s'effrite
    /// image par image ne se lit pas, alors qu'un cran toutes les demi-secondes se compte. Ce qui
    /// tombe passe par le contrat de dégâts ordinaire — la parade couvre donc contre le venin comme
    /// contre le reste, ce qui est le seul comportement qu'un joueur puisse déduire tout seul.
    ///
    /// À plusieurs, il vaut ce que valent tous les dégâts d'ennemi : il tombe là où la créature est
    /// simulée, c'est-à-dire chez l'hôte, et ce qu'il retranche redescend avec le reste de la barre
    /// — <see cref="PlayerHealth.TakeDamage"/> porte la garde pour tout ce qui frappe, le venin
    /// compris. Il n'a donc rien à répliquer pour son compte : le mal se compte chez celui qui le
    /// pose, et seul son résultat voyage.
    /// </summary>
    [DisallowMultipleComponent]
    public class PlayerPoison : MonoBehaviour
    {
        [Tooltip("Temps entre deux crans de venin. Assez espacé pour qu'on les compte.")]
        [SerializeField] private float _secondsBetweenTicks = 0.5f;

        private PlayerHealth _health;
        private float _damagePerSecond;
        private float _secondsLeft;
        private float _nextTickTime;

        /// <summary>
        /// Le temps écoulé pour ce venin, accumulé pas après pas plutôt que lu sur <c>Time.time</c>.
        /// C'est la convention de tout ce qui compte des délais dans ce jeu, et elle vaut ici pour
        /// la même raison qu'ailleurs : une horloge globale ne se remet pas à zéro entre deux
        /// niveaux, et un cran de venin qui s'y fierait tomberait au mauvais moment à la reprise.
        /// </summary>
        private float _elapsed;

        /// <summary>Vrai tant qu'il reste du venin à subir. Ce dont l'ATH se sert pour le montrer.</summary>
        public bool IsPoisoned => _secondsLeft > 0f;

        /// <summary>Ce que le venin retire par seconde en ce moment, tous cumuls confondus.</summary>
        public float DamagePerSecond => _damagePerSecond;

        /// <summary>Temps qu'il reste à courir.</summary>
        public float SecondsLeft => _secondsLeft;

        /// <summary>
        /// Empoisonne, ou aggrave un empoisonnement en cours.
        ///
        /// La durée n'est pas ajoutée mais remise à son plein : une morsure de plus ne prolonge pas
        /// l'agonie, elle la rend plus vive. C'est aussi ce qui borne le pire cas — quel que soit le
        /// nombre de rats, le venin s'arrête au plus tard une durée après la dernière morsure.
        /// </summary>
        /// <param name="totalDamage">Ce que cette morsure retirera en tout si on la laisse courir.</param>
        /// <param name="seconds">Durée sur laquelle elle le retire.</param>
        public void Apply(float totalDamage, float seconds)
        {
            if (totalDamage <= 0f || seconds <= 0f)
            {
                return;
            }

            _damagePerSecond += totalDamage / seconds;
            _secondsLeft = Mathf.Max(_secondsLeft, seconds);
        }

        /// <summary>
        /// Dissipe tout le venin. Employée par la relève : un joueur qu'on vient de remettre debout
        /// retomberait sinon dans les secondes qui suivent, sans que personne ne l'ait touché — et
        /// le geste de son coéquipier n'aurait servi à rien.
        /// </summary>
        public void Clear()
        {
            _damagePerSecond = 0f;
            _secondsLeft = 0f;
        }

        /// <summary>
        /// Fait courir le venin d'un pas. Appelée par <see cref="Update"/> à la cadence de l'image,
        /// et par un test EditMode, qui n'a pas d'image pour l'appeler à sa place. Publique pour
        /// cette seule raison : rien d'autre dans le jeu n'a de raison légitime de forcer un pas.
        /// </summary>
        public void Tick(float delta)
        {
            if (_secondsLeft <= 0f)
            {
                return;
            }

            _elapsed += delta;
            _secondsLeft -= delta;

            if (_secondsLeft <= 0f)
            {
                Clear();
                return;
            }

            // Un joueur à terre ne s'empoisonne pas davantage : il n'encaisse plus rien, et le venin
            // continuerait de courir en silence jusqu'à sa relève, où il le retuerait aussitôt.
            if (Health == null || Health.IsDowned || _elapsed < _nextTickTime)
            {
                return;
            }

            _nextTickTime = _elapsed + _secondsBetweenTicks;
            Health.TakeDamage(new DamageInfo(_damagePerSecond * _secondsBetweenTicks, gameObject, false));
        }

        /// <summary>
        /// Les points de vie du porteur, résolus au premier accès : Unity n'appelle pas
        /// <see cref="Awake"/> hors mode Lecture, et l'ordre d'exécution entre composants n'est de
        /// toute façon pas garanti.
        /// </summary>
        private PlayerHealth Health
        {
            get
            {
                if (_health == null)
                {
                    _health = GetComponent<PlayerHealth>();
                }

                return _health;
            }
        }

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
        }

        private void OnEnable()
        {
            Clear();

            if (Health != null)
            {
                Health.Revived += OnRevived;
            }
        }

        private void OnDisable()
        {
            if (_health != null)
            {
                _health.Revived -= OnRevived;
            }
        }

        private void Update()
        {
            Tick(Time.deltaTime);
        }

        private void OnRevived(PlayerHealth health)
        {
            Clear();
        }
    }
}
