using Donjon.Core.Economy;
using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using Fusion;
using UnityEngine;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// L'arme dans la main du joueur : le modèle qu'on y voit, et le geste qu'il joue.
    ///
    /// Les gestes sont calculés plutôt que joués depuis des clips d'animation, pour la même raison
    /// que les scènes sont montées par script : un clip se règle à la souris dans une fenêtre, et
    /// se perd à la prochaine régénération. Ici, changer l'ampleur d'un coup d'épée est une valeur
    /// dans une table, relue à chaque compilation.
    ///
    /// Chaque arme a son geste, et ce geste dit ce qu'elle est avant même que les chiffres ne le
    /// disent : l'épée taille en diagonale, la rapière se fend droit devant, la massue s'élève puis
    /// s'abat. On reconnaît ce qu'on porte sans lire l'armurerie.
    ///
    /// En partie, le geste se voit aussi chez les autres. Ce n'est pas la position de l'arme qui
    /// voyage mais son annonce, par <see cref="AvatarGestureRelay"/> : au moment où un coup
    /// s'engage, un message de neuf octets part, et chaque machine rejoue le geste entier chez elle
    /// depuis le même code. Un coup vu de loin a donc sa vraie forme, sa traînée et sa durée, pour
    /// le prix d'un message par coup au lieu d'un flux continu.
    /// </summary>
    public class WeaponAnimator : MonoBehaviour
    {
        [Header("Visée")]
        [Tooltip("Le pivot de caméra, dont l'arme suit l'inclinaison.")]
        [SerializeField] private Transform _aimPivot;

        [Header("Repos")]
        [SerializeField] private float _breathAmplitude = 0.012f;
        [SerializeField] private float _breathSpeed = 1.5f;

        [Header("Effet")]
        [Tooltip("La traînée d'une taille. Facultative : sans elle, le geste se joue seul.")]
        [SerializeField] private RingVfx _sweep;

        [Tooltip("L'effet d'un estoc, dressé face au joueur. Facultatif de la même façon.")]
        [SerializeField] private RingVfx _thrust;

        /// <summary>Le temps que l'arme met à revenir en place après une garde relâchée.</summary>
        private const float ReturnSeconds = 0.18f;

        /// <summary>Ce qui s'ajoute à la préparation du coup lourd pour le laisser se relever.</summary>
        private const float HeavyRecoverySeconds = 0.35f;

        /// <summary>Durée du geste de ruée, indépendante de l'élan qu'elle donne au joueur.</summary>
        private const float DashSeconds = 0.4f;

        private PlayerWeapon _weapon;
        private PlayerSpell _spell;
        private WeaponModel[] _models;

        /// <summary>L'objet réseau de l'avatar, ou null pour un avatar posé par le montage.</summary>
        private NetworkObject _object;

        /// <summary>
        /// L'arme d'un coéquipier, apprise de ses gestes.
        ///
        /// Sans elle, l'arme montrée serait celle du joueur assis devant cet écran : chaque avatar
        /// tire son type d'arme de la session locale, qui ne connaît que son propriétaire. Un
        /// coéquipier à la massue balayait donc de l'épée, sur tous les écrans sauf le sien.
        /// </summary>
        private WeaponType _remoteWeapon;

        private bool _hasRemoteWeapon;

        /// <summary>
        /// Temps entre deux redites de l'arme portée. Assez court pour qu'un arrivant n'attende
        /// pas, assez long pour que quatre joueurs n'en fassent pas un bavardage.
        /// </summary>
        private const float WeaponAnnounceInterval = 2f;

        private float _nextWeaponAnnounceTime;

        /// <summary>Le déplacement du porteur, d'où l'hôte lit la touche d'attaque d'un coéquipier.</summary>
        private PlayerMovement _movement;

        /// <summary>La touche d'attaque du coéquipier au pas précédent, pour ne lever le bras qu'à son enfoncement.</summary>
        private bool _wasRemoteAttackHeld;

        private Vector3 _restPosition;
        private Quaternion _restRotation;
        private Vector3 _eyePosition;

        private Motion _motion = Motion.Repos;
        private float _motionStart;
        private float _motionDuration;
        private float _heavyImpactAt = 0.5f;

        /// <summary>La pose d'où part le geste en cours, pour qu'un geste coupé ne saute pas.</summary>
        private WeaponPose _motionFrom;

        /// <summary>La pose de l'image précédente, dont un geste interrompu reprend le fil.</summary>
        private WeaponPose _pose;

        private Swing _swing;
        private WeaponType _shownWeapon;
        private bool _hasShownWeapon;
        private bool _hasSwept;

        /// <summary>Le geste en cours. Un seul à la fois : l'arme n'a qu'une trajectoire.</summary>
        private enum Motion
        {
            Repos,
            Frappe,
            Garde,
            Retour,
            Dash,
            CoupLourd
        }

        private void Awake()
        {
            _weapon = GetComponentInParent<PlayerWeapon>();
            _spell = GetComponentInParent<PlayerSpell>();
            _object = GetComponentInParent<NetworkObject>();
            _movement = GetComponentInParent<PlayerMovement>();
            _models = GetComponentsInChildren<WeaponModel>(true);

            _restPosition = transform.localPosition;
            _restRotation = transform.localRotation;
            _eyePosition = _aimPivot != null ? _aimPivot.localPosition : Vector3.zero;

            if (_models.Length == 0)
            {
                Debug.LogWarning($"{nameof(WeaponAnimator)} : aucun modèle d'arme sous {name}, la main restera vide.", this);
            }
        }

        private void OnEnable()
        {
            if (_weapon != null)
            {
                _weapon.Attacked += OnAttacked;
            }

            if (_spell != null)
            {
                _spell.SpellStarted += OnSpellStarted;
                _spell.SpellEnded += OnSpellEnded;
            }

            // Tous les avatars écoutent le relais, y compris le sien : chacun ne retient que ce qui
            // porte son identifiant. Tenir la liste à l'envers — un annuaire des avatars chez le
            // relais — demanderait de l'entretenir à chaque naissance, mort et changement de scène.
            AvatarGestureRelay.Received += OnGestureReceived;
        }

        private void OnDisable()
        {
            if (_weapon != null)
            {
                _weapon.Attacked -= OnAttacked;
            }

            if (_spell != null)
            {
                _spell.SpellStarted -= OnSpellStarted;
                _spell.SpellEnded -= OnSpellEnded;
            }

            AvatarGestureRelay.Received -= OnGestureReceived;
        }

        /// <summary>
        /// Place l'arme en fin d'image, une fois la caméra tournée : calculée plus tôt, elle
        /// suivrait le regard avec une image de retard, ce qui se voit sur un mouvement vif.
        /// </summary>
        private void LateUpdate()
        {
            RefreshShownWeapon();
            WatchRemoteAttack();

            _pose = Evaluate();
            Apply(_pose);
        }

        /// <summary>
        /// Chez l'hôte, le coup d'un coéquipier se lit sur ses intentions, sans attendre d'annonce.
        ///
        /// Le geste voyage déjà par <see cref="AvatarGestureRelay"/>, et ce chemin-là est correct de
        /// bout en bout — je l'ai relu maillon par maillon. Mais il n'a jamais été vu fonctionner à
        /// deux, et un coup est instantané : un seul message perdu, et le coup n'a simplement pas eu
        /// lieu à l'écran, sans que rien ne le rattrape jamais. C'est un canal qu'on ne peut pas
        /// éprouver depuis une seule machine.
        ///
        /// La touche d'attaque, elle, arrive chez l'hôte par les intentions — le même chemin que le
        /// déplacement, dont on sait qu'il marche puisque les coéquipiers avancent. La lire ici ne
        /// remplace pas l'annonce : elle la double là où l'hôte a de quoi s'en passer. Le premier
        /// des deux qui arrive lève le bras, le second ne fait rien, la cadence de l'arme s'en
        /// chargeant.
        ///
        /// Ce qui ne change pas : le coup ne <b>porte</b> toujours que par le chemin d'avant. Ce qui
        /// est lu ici est un mouvement, jamais un dégât.
        /// </summary>
        private void WatchRemoteAttack()
        {
            if (_movement == null || !NetworkAuthority.IsHost || _movement.IsLocalPlayer)
            {
                _wasRemoteAttackHeld = false;
                return;
            }

            bool held = _movement.AttackHeld;
            bool started = held && !_wasRemoteAttackHeld;
            _wasRemoteAttackHeld = held;

            // Au seul enfoncement de la touche : une attaque tenue relancerait le geste à chaque
            // image, et le bras ne redescendrait jamais.
            if (!started)
            {
                return;
            }

            WeaponType shown = _hasShownWeapon ? _shownWeapon : EquippedWeapon;
            BeginStrike(shown, SwingFor(shown).Seconds);
        }

        private void RefreshShownWeapon()
        {
            if (_models == null || (_weapon == null && !_hasRemoteWeapon))
            {
                return;
            }

            // Ce qu'un coéquipier a annoncé l'emporte sur ce que la session locale croit : elle ne
            // connaît que l'arme du joueur d'ici, et la donnerait à tout le monde.
            WeaponType equipped = _hasRemoteWeapon ? _remoteWeapon : _weapon.EquippedWeapon;

            // L'avatar d'ici fait savoir ce qu'il porte dès que cela change, sans attendre d'avoir
            // frappé. C'est ce qui manquait : l'arme ne voyageait qu'accrochée à un coup, si bien
            // qu'un coéquipier qui n'avait pas encore frappé portait à l'écran l'arme du joueur
            // d'ici — la seule que la session locale sache nommer. Une équipe entière partait donc
            // avec la même arme en main, et l'armurerie ne se voyait que sur soi.
            // Et il le redit régulièrement, ce qui est le vrai correctif. Annoncée au seul
            // changement, l'arme partait une fois pour toutes à la première image de vie de
            // l'avatar — c'est-à-dire au moment précis où les autres machines n'ont pas encore fait
            // naître leur copie de cet avatar-là, ni parfois chargé la scène. Le message tombait
            // dans le vide, et plus rien ne le rattrapait : chacun continuait de porter aux yeux
            // des autres l'arme du joueur assis devant leur écran, pour tout le niveau.
            //
            // Le redire coûte quelques octets toutes les deux secondes par joueur. C'est le prix
            // d'un état qui se rattrape tout seul, quel que soit l'ordre dans lequel les machines
            // découvrent les avatars — et cet ordre, on ne le tient pas.
            bool timeToRepeat = Time.time >= _nextWeaponAnnounceTime;

            if (!_hasRemoteWeapon && (!_hasShownWeapon || _shownWeapon != equipped || timeToRepeat))
            {
                _nextWeaponAnnounceTime = Time.time + WeaponAnnounceInterval;
                Announce(new AvatarGesture(AvatarGestureKind.ArmeEquipee, equipped, WeaponSpell.Aucun, 0f, AimPitch));
            }

            if (_hasShownWeapon && _shownWeapon == equipped)
            {
                return;
            }

            _hasShownWeapon = true;
            _shownWeapon = equipped;

            foreach (WeaponModel model in _models)
            {
                if (model != null)
                {
                    model.gameObject.SetActive(model.WeaponType == equipped);
                }
            }
        }

        private void OnAttacked(WeaponDefinition definition)
        {
            if (definition == null)
            {
                return;
            }

            // Le geste ne dépasse jamais la cadence de l'arme : une rapière qui pique deux fois par
            // seconde entamerait sinon son coup suivant avant d'avoir fini le précédent, et ne
            // reviendrait jamais à sa position de départ.
            float interval = definition.SecondsBetweenAttacks;
            float natural = SwingFor(definition.WeaponType).Seconds;
            float seconds = interval > 0f ? Mathf.Min(natural, interval) : natural;

            BeginStrike(definition.WeaponType, seconds);

            // La durée part avec le message plutôt que d'être recalculée à l'arrivée : elle dépend
            // de la cadence au palier atteint, que les autres machines ne connaissent pas.
            Announce(new AvatarGesture(AvatarGestureKind.Frappe, definition.WeaponType, WeaponSpell.Aucun, seconds, AimPitch));
        }

        private void OnSpellStarted(WeaponSpell spell, float seconds)
        {
            BeginSpell(spell, seconds);
            Announce(new AvatarGesture(AvatarGestureKind.TourCommence, EquippedWeapon, spell, seconds, AimPitch));
        }

        private void OnSpellEnded(WeaponSpell spell)
        {
            EndSpell(spell);

            // Seule la fin de la garde s'annonce, parce qu'elle seule change quelque chose : les
            // autres gestes s'éteignent d'eux-mêmes, à la même seconde sur toutes les machines.
            if (spell == WeaponSpell.Parade)
            {
                Announce(new AvatarGesture(AvatarGestureKind.TourFini, EquippedWeapon, spell, 0f, AimPitch));
            }
        }

        /// <summary>Engage un coup : la même chose, qu'il vienne de la souris d'ici ou du réseau.</summary>
        private void BeginStrike(WeaponType weaponType, float seconds)
        {
            _swing = SwingFor(weaponType);
            _hasSwept = false;
            Begin(Motion.Frappe, seconds);
        }

        private void BeginSpell(WeaponSpell spell, float seconds)
        {
            switch (spell)
            {
                case WeaponSpell.Parade:
                    Begin(Motion.Garde, ReturnSeconds);
                    break;

                case WeaponSpell.Dash:
                    Begin(Motion.Dash, DashSeconds);
                    break;

                case WeaponSpell.CoupLourd:
                    // Le geste dure la préparation annoncée plus de quoi se relever, et l'impact
                    // tombe exactement à la fin de la préparation : c'est à cet instant-là que le
                    // coup part réellement, et une massue qui frapperait le vide avant ou après
                    // donnerait un coup qu'on ne croit pas.
                    float total = seconds + HeavyRecoverySeconds;
                    _heavyImpactAt = total <= 0f ? 1f : seconds / total;
                    Begin(Motion.CoupLourd, total);
                    break;
            }
        }

        private void EndSpell(WeaponSpell spell)
        {
            // Seule la garde est tenue : les autres gestes se terminent d'eux-mêmes, et les couper
            // ici les arrêterait au milieu de leur trajectoire.
            if (spell == WeaponSpell.Parade)
            {
                Begin(Motion.Retour, ReturnSeconds);
            }
        }

        /// <summary>
        /// Le geste d'un coéquipier vient d'arriver. Chaque avatar présent est prévenu : celui-ci
        /// ne retient que ce qui porte son identifiant, et jamais le sien — il l'a déjà joué au
        /// moment où le joueur l'a demandé, sans attendre le tour du réseau.
        /// </summary>
        private void OnGestureReceived(int playerId, AvatarGesture gesture)
        {
            // La question « cet avatar est-il la copie de ce que joue ce joueur-là ? » a désormais
            // une seule maison, et ce n'est plus l'objet réseau : hors ligne comme en partie, c'est
            // NetworkAuthority qui répond, et il répond la même chose à tout le jeu.
            if (!NetworkAuthority.Mirrors(_object, playerId))
            {
                return;
            }

            // Le souffle passe par le même canal sans être un geste d'arme : le rejouer est
            // l'affaire de PlayerPowerUps, et il ne dit rien de l'arme portée ni du regard.
            if (gesture.Kind == AvatarGestureKind.Souffle)
            {
                return;
            }

            // Le regard du coéquipier au moment du geste. Son pivot de caméra est éteint sur cette
            // machine, mais son orientation reste lisible, et c'est elle qu'Apply incline : sans
            // cela, un coup porté à un rat au sol balaierait l'air à hauteur d'épaule.
            if (_aimPivot != null)
            {
                _aimPivot.localRotation = Quaternion.Euler(gesture.Pitch, 0f, 0f);
            }

            _remoteWeapon = gesture.Weapon;
            _hasRemoteWeapon = true;

            switch (gesture.Kind)
            {
                case AvatarGestureKind.Frappe:
                    BeginStrike(gesture.Weapon, gesture.Seconds);

                    // Et chez l'hôte, le coup porte pour de bon. Une créature n'accepte les dégâts
                    // que de la machine qui la simule : jusqu'ici, le coup d'un client ne faisait
                    // que voyager en image, et sa cible ne perdait pas un point de vie. C'est le
                    // seul endroit du jeu qui sache à la fois qu'un coéquipier vient de frapper et
                    // de quel avatar il s'agit.
                    _weapon?.StrikeFromNetwork(gesture.Weapon);
                    break;

                case AvatarGestureKind.TourCommence:
                    BeginSpell(gesture.Spell, gesture.Seconds);
                    break;

                case AvatarGestureKind.TourFini:
                    EndSpell(gesture.Spell);
                    break;
            }
        }

        private void Announce(AvatarGesture gesture)
        {
            AvatarGestureRelay.Announce(_object, gesture);
        }

        /// <summary>Le type d'arme porté ici, à défaut de quoi l'épée.</summary>
        private WeaponType EquippedWeapon => _weapon != null ? _weapon.EquippedWeapon : WeaponType.Epee;

        /// <summary>
        /// L'inclinaison du regard, ramenée entre -180 et 180 : les angles d'Euler d'Unity montent
        /// jusqu'à 360, et un regard vers le haut y vaut 350 plutôt que -10.
        /// </summary>
        private float AimPitch
        {
            get
            {
                if (_aimPivot == null)
                {
                    return 0f;
                }

                float angle = _aimPivot.localEulerAngles.x;
                return angle > 180f ? angle - 360f : angle;
            }
        }

        private void Begin(Motion motion, float duration)
        {
            _motion = motion;
            _motionFrom = _pose;
            _motionStart = Time.time;
            _motionDuration = duration;
        }

        private WeaponPose Evaluate()
        {
            float progress = _motionDuration <= 0f ? 1f : Mathf.Clamp01((Time.time - _motionStart) / _motionDuration);

            switch (_motion)
            {
                case Motion.Frappe:
                    return Finish(progress, Strike(progress));

                case Motion.Garde:
                    // La garde tient une fois arrivée : sa progression plafonne à 1 et l'arme y
                    // reste, jusqu'à ce que le tour relâché déclenche le retour.
                    return WeaponPose.Blend(_motionFrom, s_guardPose, Smooth(progress));

                case Motion.Retour:
                    return Finish(progress, WeaponPose.Blend(_motionFrom, WeaponPose.Rest, Smooth(progress)));

                case Motion.Dash:
                    return Finish(progress, DashPose(progress));

                case Motion.CoupLourd:
                    return Finish(progress, HeavyPose(progress));

                default:
                    return Breathing();
            }
        }

        /// <summary>Rend la pose voulue, et ramène l'arme au repos quand le geste est joué.</summary>
        private WeaponPose Finish(float progress, WeaponPose pose)
        {
            if (progress >= 1f)
            {
                _motion = Motion.Repos;
            }

            return pose;
        }

        /// <summary>
        /// Le coup, en trois temps : l'arme se lève, s'abat, puis revient. La frappe elle-même
        /// s'accélère au lieu de s'adoucir — un coup qui ralentit à l'arrivée ne frappe pas.
        /// </summary>
        private WeaponPose Strike(float progress)
        {
            if (progress < _swing.WindupAt)
            {
                return WeaponPose.Blend(_motionFrom, _swing.Windup, Smooth(progress / _swing.WindupAt));
            }

            // La traînée part au moment où l'arme se met en mouvement, pas à celui où le coup a été
            // décidé : jouée dès l'appui, elle serait déjà éteinte quand la lame passe.
            if (!_hasSwept)
            {
                _hasSwept = true;

                if (_swing.IsThrust)
                {
                    _thrust?.Play();
                }
                else
                {
                    _sweep?.Play(_swing.ArcRoll);
                }
            }

            if (progress < _swing.StrikeAt)
            {
                float span = (progress - _swing.WindupAt) / (_swing.StrikeAt - _swing.WindupAt);
                return WeaponPose.Blend(_swing.Windup, _swing.Strike, Accelerate(span));
            }

            return WeaponPose.Blend(_swing.Strike, WeaponPose.Rest, Smooth((progress - _swing.StrikeAt) / (1f - _swing.StrikeAt)));
        }

        /// <summary>
        /// Le coup lourd : une longue montée, un abattage sec à l'instant de l'impact, puis le temps
        /// de relever l'arme. C'est la montée qui annonce le coup, et l'annonce fait le poids.
        /// </summary>
        private WeaponPose HeavyPose(float progress)
        {
            float raiseAt = _heavyImpactAt * 0.6f;

            if (progress < raiseAt)
            {
                return WeaponPose.Blend(_motionFrom, s_heavyRaisedPose, Smooth(progress / raiseAt));
            }

            if (progress < _heavyImpactAt)
            {
                float span = (progress - raiseAt) / (_heavyImpactAt - raiseAt);
                return WeaponPose.Blend(s_heavyRaisedPose, s_heavySlamPose, Accelerate(span));
            }

            return WeaponPose.Blend(s_heavySlamPose, WeaponPose.Rest, Smooth((progress - _heavyImpactAt) / (1f - _heavyImpactAt)));
        }

        /// <summary>
        /// La ruée : l'arme est ramenée contre le porteur pendant qu'il s'élance, puis reprend sa
        /// place. Le geste ne porte aucun coup, il accompagne le déplacement.
        /// </summary>
        private WeaponPose DashPose(float progress)
        {
            const float lungeAt = 0.35f;

            if (progress < lungeAt)
            {
                // Partie de la pose du moment et non du repos : une ruée déclenchée au milieu d'un
                // coup reprendrait sinon l'arme d'un cran en arrière, ce qui se voit.
                return WeaponPose.Blend(_motionFrom, s_dashLungePose, Accelerate(progress / lungeAt));
            }

            return WeaponPose.Blend(s_dashLungePose, WeaponPose.Rest, Smooth((progress - lungeAt) / (1f - lungeAt)));
        }

        /// <summary>
        /// Le repos n'est pas l'immobilité : l'arme respire légèrement, sans quoi elle aurait l'air
        /// collée à l'écran plutôt que tenue par quelqu'un.
        /// </summary>
        private WeaponPose Breathing()
        {
            float time = Time.time * _breathSpeed;

            return new WeaponPose(
                new Vector3(0f, Mathf.Sin(time) * _breathAmplitude, 0f),
                new Vector3(Mathf.Sin(time * 0.8f) * 1.2f, Mathf.Cos(time * 0.6f) * 1.5f, 0f));
        }

        /// <summary>
        /// Pose l'arme dans le repère de l'avatar, inclinée comme le regard.
        ///
        /// L'arme pend au corps et non à la caméra, tout en suivant son inclinaison : accrochée à la
        /// caméra, elle disparaîtrait avec elle sur les avatars distants, dont le pivot est éteint —
        /// et un coéquipier ne verrait jamais ce que l'autre porte.
        /// </summary>
        private void Apply(WeaponPose pose)
        {
            Quaternion aim = _aimPivot != null ? _aimPivot.localRotation : Quaternion.identity;
            Vector3 fromEye = _restPosition + pose.Position - _eyePosition;

            transform.localPosition = _eyePosition + aim * fromEye;
            transform.localRotation = aim * _restRotation * Quaternion.Euler(pose.Rotation);
        }

        /// <summary>Adoucit les deux bouts d'un mouvement : un départ et une arrivée sans à-coup.</summary>
        private static float Smooth(float t)
        {
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        }

        /// <summary>Accélère jusqu'au bout : ce qu'il faut à un coup porté, qui ne freine pas.</summary>
        private static float Accelerate(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t;
        }

        // --- Poses de référence ---

        /// <summary>Arme mise en travers devant soi : ce qu'on présente aux coups plutôt que le torse.</summary>
        private static readonly WeaponPose s_guardPose = new WeaponPose(
            new Vector3(-0.24f, 0.07f, -0.06f),
            new Vector3(-8f, -74f, -58f));

        private static readonly WeaponPose s_heavyRaisedPose = new WeaponPose(
            new Vector3(0.06f, 0.34f, -0.34f),
            new Vector3(-95f, 10f, -16f));

        private static readonly WeaponPose s_heavySlamPose = new WeaponPose(
            new Vector3(-0.04f, -0.28f, 0.34f),
            new Vector3(78f, -8f, 14f));

        private static readonly WeaponPose s_dashLungePose = new WeaponPose(
            new Vector3(0.07f, -0.07f, -0.30f),
            new Vector3(12f, 26f, 0f));

        /// <summary>
        /// Le coup de chaque arme. Trois gestes distincts et non un seul rejoué plus vite :
        /// la façon de frapper est ce qui se voit en premier d'une arme, avant ses chiffres.
        /// </summary>
        private static Swing SwingFor(WeaponType weaponType)
        {
            switch (weaponType)
            {
                case WeaponType.Rapiere:
                    // Une fente : l'arme recule à peine, puis part droit devant et revient.
                    return new Swing(
                        new WeaponPose(new Vector3(0.02f, 0.02f, -0.22f), new Vector3(-6f, 12f, 0f)), 0.25f,
                        new WeaponPose(new Vector3(-0.02f, -0.02f, 0.44f), new Vector3(2f, -6f, 0f)), 0.45f,
                        0.3f, 0f, true);

                case WeaponType.Balai:
                    // Un balayage large et à plat, sans élan vers le haut : le balai pousse la
                    // poussière devant lui, il ne la frappe pas.
                    return new Swing(
                        new WeaponPose(new Vector3(0.2f, 0.03f, -0.1f), new Vector3(4f, 30f, -10f)), 0.3f,
                        new WeaponPose(new Vector3(-0.3f, -0.04f, 0.14f), new Vector3(10f, -34f, 12f)), 0.6f,
                        0.5f, 6f);

                case WeaponType.Massue:
                    // Un moulinet : elle monte haut, tombe lourdement, et met du temps à revenir.
                    return new Swing(
                        new WeaponPose(new Vector3(0.04f, 0.24f, -0.26f), new Vector3(-72f, 8f, -12f)), 0.35f,
                        new WeaponPose(new Vector3(-0.02f, -0.22f, 0.26f), new Vector3(64f, -6f, 10f)), 0.62f,
                        0.6f, 82f);

                default:
                    // Une taille en diagonale, du haut à droite vers le bas à gauche.
                    return new Swing(
                        new WeaponPose(new Vector3(0.10f, 0.16f, -0.18f), new Vector3(-30f, 22f, -35f)), 0.28f,
                        new WeaponPose(new Vector3(-0.24f, -0.14f, 0.20f), new Vector3(28f, -40f, 55f)), 0.55f,
                        0.45f, 0f);
            }
        }

        /// <summary>
        /// Une position et une orientation relatives au repos, dans le repère de l'avatar.
        /// Distincte de <see cref="Pose"/>, fournie par Unity : celle-ci porte des angles d'Euler,
        /// qui s'interpolent terme à terme et se lisent dans une table.
        /// </summary>
        private readonly struct WeaponPose
        {
            public WeaponPose(Vector3 position, Vector3 rotation)
            {
                Position = position;
                Rotation = rotation;
            }

            public static readonly WeaponPose Rest = new WeaponPose(Vector3.zero, Vector3.zero);

            public Vector3 Position { get; }

            public Vector3 Rotation { get; }

            public static WeaponPose Blend(WeaponPose from, WeaponPose to, float t)
            {
                return new WeaponPose(
                    Vector3.Lerp(from.Position, to.Position, t),
                    Vector3.Lerp(from.Rotation, to.Rotation, t));
            }
        }

        /// <summary>Un coup : la pose de préparation, celle de la frappe, et quand chacune tombe.</summary>
        private readonly struct Swing
        {
            public Swing(WeaponPose windup, float windupAt, WeaponPose strike, float strikeAt, float seconds, float arcRoll, bool isThrust = false)
            {
                Windup = windup;
                WindupAt = windupAt;
                Strike = strike;
                StrikeAt = strikeAt;
                Seconds = seconds;
                ArcRoll = arcRoll;
                IsThrust = isThrust;
            }

            public WeaponPose Windup { get; }

            /// <summary>Part du geste au terme de laquelle l'arme est armée, entre 0 et 1.</summary>
            public float WindupAt { get; }

            public WeaponPose Strike { get; }

            /// <summary>Part du geste à laquelle le coup touche, entre 0 et 1.</summary>
            public float StrikeAt { get; }

            /// <summary>Durée du geste entier, plafonnée par la cadence de l'arme.</summary>
            public float Seconds { get; }

            /// <summary>
            /// Inclinaison de la traînée laissée par le coup : à plat pour une taille horizontale,
            /// à la verticale pour un moulinet. C'est ce qui fait que l'effet dit la même chose que
            /// le geste, au lieu de flotter à côté de lui. Sans objet pour un estoc.
            /// </summary>
            public float ArcRoll { get; }

            /// <summary>
            /// Vrai quand le coup pousse droit devant plutôt qu'il ne balaie. L'effet change alors
            /// de nature : un anneau qui s'ouvre face au joueur, et non un arc couché — celui-ci
            /// serait vu par la tranche, dans l'axe même où l'arme est partie.
            /// </summary>
            public bool IsThrust { get; }
        }
    }
}
