using System;
using System.Collections.Generic;
using Donjon.Core.Audio;
using Donjon.Core.Combat;
using Donjon.Core.Economy;
using Donjon.Core.Net;
using Donjon.Core.Session;
using Donjon.Gameplay.Audio;
using Donjon.Gameplay.Combat;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// La frappe du joueur. Dégâts, cadence et portée viennent du type d'arme qu'il a équipé,
    /// majorés du palier atteint sur la piste de ce type : améliorer l'épée ne change rien
    /// pour qui porte la massue.
    /// </summary>
    [RequireComponent(typeof(PlayerHealth))]
    public class PlayerWeapon : MonoBehaviour
    {
        [Header("Input Actions")]
        [SerializeField] private InputActionReference _attackAction;

        [Header("Armes disponibles")]
        [Tooltip("Une définition par type d'arme jouable.")]
        [SerializeField] private List<WeaponDefinition> _weaponDefinitions = new List<WeaponDefinition>();

        [Header("Portée")]
        [Tooltip("Origine de la frappe, typiquement à hauteur de torse devant le joueur.")]
        [SerializeField] private Transform _attackOrigin;
        [SerializeField] private LayerMask _targetLayers = ~0;

        private PlayerHealth _health;
        private PlayerMovement _movement;
        private ProgressionState _progression;
        private SessionPlayer _sessionPlayer;
        private WeaponDefinition _levelWeapon;
        private float _bonusDamage;
        private float _nextAttackTime;
        private float _attackInterval;
        private bool _isAttackLocked;

        private readonly Collider[] _hits = new Collider[16];

        /// <summary>
        /// Émis quand un coup part, avec l'arme qui l'a porté. C'est ce à quoi s'accroche
        /// l'animation : l'arme n'a pas à savoir qu'un modèle la représente à l'écran, et une
        /// scène montée sans modèle d'arme reste jouable.
        /// </summary>
        public event Action<WeaponDefinition> Attacked;

        /// <summary>
        /// Le type d'arme actuellement porté : celui que le niveau impose s'il en impose un, sinon
        /// celui que le joueur a choisi à l'armurerie.
        /// </summary>
        public WeaponType EquippedWeapon
        {
            get
            {
                if (_levelWeapon != null)
                {
                    return _levelWeapon.WeaponType;
                }

                AutoBind();
                return _sessionPlayer?.EquippedWeapon ?? WeaponType.Epee;
            }
        }

        public WeaponDefinition EquippedDefinition => _levelWeapon != null ? _levelWeapon : FindDefinition(EquippedWeapon);

        /// <summary>
        /// Met un outil dans les mains du joueur pour la durée d'un niveau, à la place de son arme.
        ///
        /// L'arme choisie n'est pas perdue mais couverte : elle revient d'elle-même à la fin du
        /// niveau, sans que personne ait à se rappeler ce qui était porté avant. C'est ce qui permet
        /// au ménage d'armer l'équipe de balais sans toucher ni à l'armurerie, ni à la session —
        /// deux endroits où une corvée n'a rien à faire.
        ///
        /// L'outil est passé en entier plutôt que par son type : il n'est dans aucun catalogue,
        /// justement parce qu'on ne l'achète pas.
        /// </summary>
        public void SetLevelWeapon(WeaponDefinition definition)
        {
            _levelWeapon = definition;
        }

        /// <summary>Rend au joueur l'arme qu'il avait choisie.</summary>
        public void ClearLevelWeapon()
        {
            _levelWeapon = null;
        }

        /// <summary>
        /// L'avancement du rechargement, de 0 au moment du coup à 1 quand l'arme est de nouveau
        /// prête. Exposé en proportion et non en secondes restantes : le viseur en fait un arc,
        /// et il n'a pas à savoir combien de temps dure la cadence de l'arme portée.
        /// </summary>
        public float CooldownProgress
        {
            get
            {
                if (_attackInterval <= 0f)
                {
                    return 1f;
                }

                float remaining = _nextAttackTime - Time.time;
                return Mathf.Clamp01(1f - remaining / _attackInterval);
            }
        }

        /// <summary>Vrai quand un coup peut partir maintenant.</summary>
        public bool IsAttackReady => !_isAttackLocked && Time.time >= _nextAttackTime;

        /// <summary>
        /// Retire au joueur sa frappe le temps d'un tour.
        ///
        /// Sans cela, une parade tenue ne coûterait rien : on frapperait du clic gauche à couvert,
        /// et se garder cesserait d'être un choix pour devenir un réflexe permanent.
        /// </summary>
        public void SetAttackLocked(bool locked)
        {
            _isAttackLocked = locked;
        }

        /// <summary>Dégâts d'un coup au palier courant, base du type comprise.</summary>
        public float CurrentDamage
        {
            get
            {
                WeaponDefinition definition = EquippedDefinition;

                if (definition == null)
                {
                    return 0f;
                }

                AutoBind();
                float damage = _progression == null ? definition.BaseDamage : _progression.GetWeaponDamage(definition);
                return damage + _bonusDamage;
            }
        }

        /// <summary>
        /// Renforce le coup, quelle que soit l'arme portée. Le bonus s'ajoute après les paliers et
        /// non avant : une trouvaille de niveau ne doit pas valoir davantage à qui a déjà tout
        /// acheté qu'à qui débute.
        /// </summary>
        public void AddDamageBonus(float amount)
        {
            _bonusDamage += amount;
        }

        /// <summary>Cadence au palier courant : c'est elle qui règle le délai entre deux coups.</summary>
        public float CurrentAttacksPerSecond
        {
            get
            {
                WeaponDefinition definition = EquippedDefinition;

                if (definition == null)
                {
                    return 0f;
                }

                AutoBind();
                return _progression == null
                    ? definition.AttacksPerSecond
                    : _progression.GetWeaponAttacksPerSecond(definition);
            }
        }

        /// <summary>Part des dégâts portés que l'arme rend en points de vie au palier courant.</summary>
        public float CurrentLifeSteal
        {
            get
            {
                WeaponDefinition definition = EquippedDefinition;

                if (definition == null)
                {
                    return 0f;
                }

                AutoBind();
                return _progression == null ? 0f : _progression.GetWeaponLifeSteal(definition);
            }
        }

        /// <summary>
        /// Le délai entre deux coups, déduit de la cadence courante et non de celle de l'arme
        /// neuve : sans cela, les paliers de la rapière n'auraient aucun effet.
        /// </summary>
        private float CurrentSecondsBetweenAttacks
        {
            get
            {
                float rate = CurrentAttacksPerSecond;
                return rate <= 0f ? 0f : 1f / rate;
            }
        }

        /// <summary>
        /// Rattache l'arme au joueur local et à la progression de l'équipe quand la boucle tourne,
        /// pour qu'aucune scène n'ait à recâbler ses avatars à la main.
        /// </summary>
        private void AutoBind()
        {
            if (_sessionPlayer == null && GameSession.Instance != null)
            {
                _sessionPlayer = GameSession.Instance.LocalPlayer;
            }

            if (_progression == null && Core.Flow.GameFlowController.Instance != null)
            {
                _progression = Core.Flow.GameFlowController.Instance.Progression;
            }
        }

        private void Awake()
        {
            _health = GetComponent<PlayerHealth>();
            _movement = GetComponent<PlayerMovement>();
        }

        private void OnEnable()
        {
            if (_attackAction != null)
            {
                _attackAction.action.Enable();
                _attackAction.action.performed += OnAttackPerformed;
            }
        }

        private void OnDisable()
        {
            if (_attackAction != null)
            {
                _attackAction.action.performed -= OnAttackPerformed;
            }

            // L'action n'est pas éteinte, et c'est délibéré : elle est partagée par tous les avatars
            // de cette machine. En partie, un coéquipier qui s'en va — ou une scène qui se ferme —
            // emportait avec lui l'attaque de celui qui reste, sans plus rien pour la rallumer.
        }

        /// <summary>
        /// Vrai quand cet avatar est celui qu'on pilote ici.
        ///
        /// Toutes les copies d'une partie vivent sur chaque machine, et toutes écoutent la même
        /// touche : sans cette question, une pression faisait frapper les quatre à la fois, chacune
        /// à l'endroit où se trouve son coéquipier.
        /// </summary>
        private bool IsLocalAvatar()
        {
            return _movement == null || _movement.IsLocalPlayer;
        }

        /// <summary>Rattache l'arme à la progression de l'équipe, d'où viennent les paliers.</summary>
        public void BindProgression(ProgressionState progression)
        {
            _progression = progression;
        }

        /// <summary>Rattache l'arme au joueur de session, d'où vient le type équipé.</summary>
        public void BindSessionPlayer(SessionPlayer sessionPlayer)
        {
            _sessionPlayer = sessionPlayer;
        }

        private void OnAttackPerformed(InputAction.CallbackContext context)
        {
            if (!IsLocalAvatar())
            {
                return;
            }

            TryAttack();
        }

        /// <summary>
        /// Porte un coup si la cadence de l'arme le permet. Rend vrai quand le coup est parti,
        /// que quelque chose ait été touché ou non.
        /// </summary>
        public bool TryAttack()
        {
            if (_health != null && _health.IsDowned)
            {
                return false;
            }

            // Qui tient un poste ne se sert pas de son arme : le pilote donnait des coups d'épée
            // dans le vide en manœuvrant, et le servant du canon en doublait chacun de ses boulets.
            if (_movement != null && _movement.IsControlLocked)
            {
                return false;
            }

            WeaponDefinition definition = EquippedDefinition;

            if (definition == null)
            {
                return false;
            }

            if (_isAttackLocked || Time.time < _nextAttackTime)
            {
                return false;
            }

            _attackInterval = CurrentSecondsBetweenAttacks;
            _nextAttackTime = Time.time + _attackInterval;
            int touched = ApplyDamageInRange(definition, 1f, 1f, 0f);
            Attacked?.Invoke(definition);

            // Personnels aux deux : ni l'un ni l'autre ne voyage vers les coéquipiers — le geste vu
            // de loin passe par AvatarGestureRelay (WeaponAnimator), hors du périmètre de ce
            // chantier, et l'ajouter ouvrirait un canal que la spec interdit. Ce que chaque machine
            // entend déjà de la cible touchée vient d'ailleurs : EnemyHealth, sur le fait répliqué.
            SoundDirector.Instance?.Play(SoundRoles.GesteArme, AttackOrigin.position);

            if (touched > 0)
            {
                SoundDirector.Instance?.Play(SoundRoles.CoupPorte, AttackOrigin.position);
            }

            return true;
        }

        /// <summary>
        /// Porte, chez l'hôte, le coup qu'un coéquipier vient d'annoncer depuis sa machine.
        ///
        /// C'est ce qui manquait pour qu'un client puisse blesser quoi que ce soit. Une créature
        /// n'accepte les dégâts que de la machine qui la simule — sans quoi deux joueurs qui
        /// frappent la même bête la tuent chacun de leur côté — et le coup d'un client tombait donc
        /// dans le vide : il voyait son arme balayer, son coéquipier voyait le geste, et la barre de
        /// vie ne bougeait pas. Le commentaire d'<c>EnemyHealth</c> promettait que son coup était
        /// « porté chez l'hôte par le même geste que le sien » ; il ne l'était pas, seule
        /// l'animation voyageait.
        ///
        /// Le coup est rejoué depuis l'avatar du coéquipier tel que l'hôte le connaît : sa pose est
        /// répliquée, son point de frappe est donc au bon endroit, et les paliers d'amélioration
        /// sont ceux de l'équipe, les mêmes partout. Ce qui vient du fil n'est que la nature de
        /// l'arme — le reste, l'hôte le sait déjà.
        ///
        /// Sans effet ailleurs que chez l'hôte, et sans effet sur son propre avatar : celui-ci a
        /// déjà frappé par le chemin ordinaire, et repasser ici le ferait frapper deux fois.
        /// </summary>
        /// <param name="weaponType">L'arme annoncée, dont on retrouve ici les chiffres.</param>
        /// <returns>Le nombre de cibles touchées, zéro si le coup n'avait pas à être rejoué.</returns>
        public int StrikeFromNetwork(WeaponType weaponType)
        {
            if (!NetworkAuthority.IsHost || IsLocalAvatar())
            {
                return 0;
            }

            if (_health != null && _health.IsDowned)
            {
                return 0;
            }

            // L'arme du niveau l'emporte quand il en impose une — le balai du ménage — exactement
            // comme pour le coup d'ici : sans cela, un coéquipier annonçant l'épée frapperait à la
            // portée de l'épée dans un niveau où personne n'en a.
            WeaponDefinition definition = _levelWeapon != null ? _levelWeapon : FindDefinition(weaponType);

            if (definition == null)
            {
                return 0;
            }

            int touched = ApplyDamageInRange(definition, 1f, 1f, 0f);

            // Entendu chez l'hôte seulement, comme le coup qu'il rejoue : c'est la seule machine où
            // cette méthode s'exécute (voir le garde ci-dessus), et le geste lui-même s'est déjà
            // fait entendre chez l'auteur du coup par le chemin ordinaire.
            if (touched > 0)
            {
                SoundDirector.Instance?.Play(SoundRoles.CoupPorte, AttackOrigin.position);
            }

            return touched;
        }

        /// <summary>
        /// Porte un coup hors cadence, majoré et repoussant, et rend le nombre de cibles touchées.
        /// C'est ce qu'emploie le coup lourd de la massue : il n'attend pas que l'arme soit prête,
        /// il a son propre délai de réemploi, mais il replace la frappe ordinaire sur sa cadence —
        /// sinon un coup lourd s'enchaînerait aussitôt d'un coup normal gratuit.
        /// </summary>
        public int StrikeWithForce(float damageMultiplier, float rangeMultiplier, float knockback)
        {
            if (_health != null && _health.IsDowned)
            {
                return 0;
            }

            WeaponDefinition definition = EquippedDefinition;

            if (definition == null)
            {
                return 0;
            }

            _attackInterval = CurrentSecondsBetweenAttacks;
            _nextAttackTime = Time.time + _attackInterval;
            int touched = ApplyDamageInRange(definition, damageMultiplier, rangeMultiplier, knockback);

            if (touched > 0)
            {
                SoundDirector.Instance?.Play(SoundRoles.CoupPorte, AttackOrigin.position);
            }

            return touched;
        }

        /// <summary>L'origine des coups : à hauteur de torse si réglée, sinon l'avatar lui-même.</summary>
        private Transform AttackOrigin => _attackOrigin != null ? _attackOrigin : transform;

        private int ApplyDamageInRange(WeaponDefinition definition, float damageMultiplier, float rangeMultiplier, float knockback)
        {
            Transform origin = AttackOrigin;
            float range = definition.Range * rangeMultiplier;
            int count = Physics.OverlapSphereNonAlloc(origin.position, range, _hits, _targetLayers, QueryTriggerInteraction.Ignore);
            float damage = CurrentDamage * damageMultiplier;
            int touched = 0;

            Collider nearestHit = null;
            IDamageable nearestTarget = null;
            float nearestDistance = float.MaxValue;

            for (int i = 0; i < count; i++)
            {
                Collider hit = _hits[i];

                if (hit == null || hit.transform.IsChildOf(transform))
                {
                    continue;
                }

                IDamageable target = hit.GetComponentInParent<IDamageable>();

                // Second garde-fou contre le joueur contre joueur : la cible refuse déjà les coups
                // de joueur, on évite en plus de les lui adresser.
                if (target == null || target is PlayerHealth || !target.IsAlive)
                {
                    continue;
                }

                // Une arme d'estoc retient la plus proche et la frappe seule, une fois la sphère
                // entièrement parcourue. Frapper la première rencontrée reviendrait à s'en remettre
                // à l'ordre dans lequel la physique rend ses collisions, qui n'a rien à voir avec
                // ce que le joueur avait devant lui.
                if (definition.SingleTarget)
                {
                    float distance = (hit.transform.position - origin.position).sqrMagnitude;

                    if (distance < nearestDistance)
                    {
                        nearestDistance = distance;
                        nearestTarget = target;
                        nearestHit = hit;
                    }

                    continue;
                }

                Strike(definition, target, hit.transform, origin, damage, knockback);
                touched++;
            }

            if (nearestTarget != null)
            {
                Strike(definition, nearestTarget, nearestHit.transform, origin, damage, knockback);
                touched++;
            }

            // Le vol de vie porte sur ce qui a été touché, et non sur le coup porté : une arme qui
            // rendrait de la vie en fauchant le vide guérirait son porteur en frappant un mur.
            // Une taille qui emporte trois ennemis rend donc trois fois.
            float lifeSteal = CurrentLifeSteal;

            if (touched > 0 && lifeSteal > 0f && _health != null && !_health.IsDowned)
            {
                _health.Heal(damage * lifeSteal * touched);
            }

            return touched;
        }

        private void Strike(WeaponDefinition definition, IDamageable target, Transform hit, Transform origin, float damage, float knockback)
        {
            target.TakeDamage(new DamageInfo(damage, gameObject, true, definition.DamageType));

            if (knockback > 0f)
            {
                // Repoussée dans le sens du coup et à l'horizontale : une poussée qui suivrait
                // la ligne de visée enverrait la cible en l'air ou dans le sol selon l'angle.
                KnockbackReceiver.Push(hit, PushDirection(origin, hit) * knockback);
            }
        }

        /// <summary>
        /// Le sens dans lequel un coup repousse sa cible : de l'origine de la frappe vers elle, à
        /// plat. Une cible parfaitement au-dessus de l'origine part droit devant, faute de mieux.
        /// </summary>
        private static Vector3 PushDirection(Transform origin, Transform target)
        {
            Vector3 delta = target.position - origin.position;
            delta.y = 0f;

            return delta.sqrMagnitude <= 0.0001f ? origin.forward : delta.normalized;
        }

        private WeaponDefinition FindDefinition(WeaponType weaponType)
        {
            foreach (WeaponDefinition definition in _weaponDefinitions)
            {
                if (definition != null && definition.WeaponType == weaponType)
                {
                    return definition;
                }
            }

            return null;
        }
    }
}
