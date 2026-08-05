using Donjon.Core.Combat;
using UnityEngine;

namespace Donjon.Core.Economy
{
    /// <summary>
    /// Les caractéristiques de base d'un type d'arme, avant application des paliers.
    /// C'est ce qui fait qu'épée, rapière et massue ne se jouent pas de la même façon.
    /// </summary>
    [CreateAssetMenu(fileName = "WeaponDefinition", menuName = "Donjon/Weapon Definition")]
    public class WeaponDefinition : ScriptableObject
    {
        [SerializeField] private WeaponType _weaponType;
        [SerializeField] private DamageType _damageType;
        [SerializeField] private string _displayName;
        [SerializeField] private float _baseDamage = 10f;
        [SerializeField] private float _attacksPerSecond = 1f;
        [SerializeField] private float _range = 2f;

        [Tooltip("Ne touche que la cible la plus proche, au lieu de tout ce qui est à portée.")]
        [SerializeField] private bool _singleTarget;

        [Header("Tour de l'arme")]
        [SerializeField] private WeaponSpell _spell;
        [SerializeField] private float _spellCooldownSeconds = 6f;
        [SerializeField] private float _spellSeconds = 0.5f;
        [SerializeField] private float _spellPower = 1f;
        [SerializeField] private float _spellKnockback;

        public WeaponType WeaponType => _weaponType;

        /// <summary>La nature des coups portés : l'épée tranche, la rapière perce, la massue assomme.</summary>
        public DamageType DamageType => _damageType;

        public string DisplayName => _displayName;

        /// <summary>Dégâts du premier palier, auxquels s'ajoute la valeur du palier atteint.</summary>
        public float BaseDamage => _baseDamage;

        public float AttacksPerSecond => _attacksPerSecond;

        /// <summary>Délai minimal entre deux frappes, déduit de la cadence.</summary>
        public float SecondsBetweenAttacks => _attacksPerSecond <= 0f ? 0f : 1f / _attacksPerSecond;

        public float Range => _range;

        /// <summary>
        /// Vrai quand le coup ne porte que sur une seule cible, la plus proche.
        ///
        /// C'est ce qui distingue une pointe d'une lame : une arme d'estoc perce ce qu'elle vise et
        /// rien d'autre, là où une taille emporte tout ce qui passe dans son arc. Sans cette
        /// distinction, les trois armes frappaient une foule de la même façon, et il ne restait
        /// entre elles qu'une différence de chiffres.
        /// </summary>
        public bool SingleTarget => _singleTarget;

        /// <summary>Le tour que porte l'arme, employé au clic droit.</summary>
        public WeaponSpell Spell => _spell;

        /// <summary>
        /// Délai de réemploi du tour. Décompté à la fin du tour et non à son déclenchement :
        /// une parade tenue trois secondes ne doit pas revenir aussitôt relâchée.
        /// </summary>
        public float SpellCooldownSeconds => _spellCooldownSeconds;

        /// <summary>
        /// La durée que le tour occupe, dans le sens de ce tour : le temps maximum pendant lequel
        /// la parade tient, la préparation du coup lourd avant qu'il ne parte, l'élan de la ruée.
        /// </summary>
        public float SpellSeconds => _spellSeconds;

        /// <summary>
        /// Ce que vaut le tour, dans l'unité du tour : la part des dégâts que la parade retire,
        /// la vitesse de la ruée, le facteur appliqué aux dégâts du coup lourd.
        ///
        /// Une valeur unique plutôt qu'un champ par tour : trois champs dont deux vides sur chaque
        /// arme se rempliraient de travers un jour ou l'autre, et rien ne le signalerait.
        /// </summary>
        public float SpellPower => _spellPower;

        /// <summary>Force avec laquelle le tour repousse ce qu'il touche, nulle pour qui ne repousse rien.</summary>
        public float SpellKnockback => _spellKnockback;

        /// <summary>
        /// Renseigne la définition par code. Utilisé par le générateur de montage et par les tests.
        /// </summary>
        public void Configure(
            WeaponType weaponType,
            DamageType damageType,
            string displayName,
            float baseDamage,
            float attacksPerSecond,
            float range,
            bool singleTarget = false)
        {
            _weaponType = weaponType;
            _damageType = damageType;
            _displayName = displayName;
            _baseDamage = baseDamage;
            _attacksPerSecond = attacksPerSecond;
            _range = range;
            _singleTarget = singleTarget;
        }

        /// <summary>
        /// Renseigne le tour de l'arme. Séparé de <see cref="Configure"/> parce que ce sont deux
        /// sujets : ce que l'arme fait au clic gauche ne dit rien de ce qu'elle fait au clic droit.
        /// </summary>
        public void ConfigureSpell(
            WeaponSpell spell,
            float cooldownSeconds,
            float spellSeconds,
            float power,
            float knockback)
        {
            _spell = spell;
            _spellCooldownSeconds = cooldownSeconds;
            _spellSeconds = spellSeconds;
            _spellPower = power;
            _spellKnockback = knockback;
        }
    }
}
