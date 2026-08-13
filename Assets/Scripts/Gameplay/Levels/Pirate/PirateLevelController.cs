using System.Collections.Generic;
using Donjon.Core.Flow;
using Donjon.Core.Levels;
using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Niveau du pool moyen : rallier la zone d'arrivée en mer avant que la coque ne cède, puis
    /// abattre ce qui la garde.
    ///
    /// Il porte sa propre condition d'échec, distincte de la mise à terre de l'équipe, qui reste
    /// gérée par le contrat commun : la coque cède, et la traversée est perdue même si tout le monde
    /// est debout.
    ///
    /// Arriver ne gagne plus rien par soi-même. Un niveau qui s'achevait au moment où le navire
    /// entrait dans un cercle récompensait la route et rien d'autre ; l'équipe qui avait tenu la
    /// barre sans jamais servir le canon finissait comme celle qui avait coulé toutes ses
    /// poursuivantes. Le gardien de l'arrivée est ce qui départage les deux.
    ///
    /// Deux choses de ce niveau ne se déduisent pas et sont donc annoncées : ce qui reste de la
    /// coque, et le gardien tiré au sort à l'arrivée. Tout le reste — les chaloupes, leurs boulets,
    /// les assaillants montés à bord, la pose du navire — est fait d'objets répliqués, que les deux
    /// machines comptent et voient à l'identique sans avoir à échanger un mot.
    /// </summary>
    public class PirateLevelController : LevelController
    {
        /// <summary>L'étape annoncée : la route.</summary>
        private const byte StepRoute = 0;

        /// <summary>L'étape annoncée : le gardien de l'arrivée est éveillé.</summary>
        private const byte StepBoss = 1;

        /// <summary>Aucun gardien désigné, dans l'annonce d'étape.</summary>
        private const byte NoBoss = 255;

        /// <summary>Ce par quoi les points de coque sont multipliés pour tenir dans deux octets.</summary>
        private const float HullScale = 10f;

        [Header("Bateau")]
        [SerializeField] private Transform _ship;
        [SerializeField] private float _hullPoints = 100f;

        [Header("Arrivée")]
        [SerializeField] private Transform _finishZone;
        [SerializeField] private float _finishRadius = 5f;

        [Header("Gardiens")]
        [Tooltip("Les gardiens possibles de l'arrivée. Un seul est réveillé, tiré au sort.")]
        [SerializeField] private List<PirateBoss> _bosses = new List<PirateBoss>();

        [Header("Tracé de la mer")]
        [Tooltip("Les chaloupes d'abordage, replacées à chaque traversée. Semées dans la scène, jamais instanciées.")]
        [SerializeField] private List<Transform> _skiffs = new List<Transform>();

        /// <summary>
        /// La graine du tracé, ou zéro tant qu'elle n'est pas connue.
        ///
        /// Chez l'hôte elle est tirée au démarrage ; chez un client elle arrive par le canal, et
        /// peut arriver <b>avant</b> le démarrage — le canal écoute dès le chargement de la scène.
        /// D'où la mémoire : le tracé s'applique dès qu'on a les deux, dans l'ordre où ils viennent.
        /// </summary>
        private int _routeSeed;

        private bool _routeApplied;

        private float _hullLeft;
        private PirateBoss _boss;
        private ShipController _shipController;

        /// <summary>
        /// Le gardien annoncé, gardé pour le cas où l'annonce précède le démarrage du niveau.
        ///
        /// Le canal écoute dès le chargement de la scène, alors que le contrôleur n'ouvre sa
        /// traversée qu'une fois l'équipe au complet — et son démarrage rendort les trois gardiens.
        /// Sans cette mémoire, un client entré tard resterait devant une arrivée déserte.
        /// </summary>
        private byte _announcedBoss = NoBoss;

        /// <summary>Ce que la coque a de dernier annoncé, pour ne reparler qu'à ses changements.</summary>
        private float _announcedHull = -1f;

        /// <summary>
        /// Ce que la coque a de dernier reçu, ou moins un tant que rien n'est venu. Gardé pour la
        /// même raison que le gardien : le démarrage du niveau remet la coque à neuf, et un client
        /// qui démarre après le premier coup encaissé l'aurait vue se réparer toute seule.
        /// </summary>
        private float _reportedHull = -1f;

        public float HullLeft => _hullLeft;

        public float HullRatio => _hullPoints <= 0f ? 0f : Mathf.Clamp01(_hullLeft / _hullPoints);

        /// <summary>Le gardien en cours, ou null tant que le navire n'est pas arrivé.</summary>
        public PirateBoss Boss => _boss;

        /// <summary>Vrai une fois l'arrivée atteinte, pendant que le gardien tient encore.</summary>
        public bool IsBossFight => _boss != null && _boss.IsFighting;

        protected override void OnEnable()
        {
            base.OnEnable();

            NetMessageRelay.Listen(NetMessageKind.EtatNiveau, OnLevelStateReceived);

            // Assaillants et spectres naissent chez l'hôte et arrivent chez les autres par le
            // simulateur : les raccorder au navire au moment où ils paraissent, des deux côtés, est
            // le seul moyen qu'un prefab — qui ne peut porter aucune référence à un objet de scène —
            // sache sur quel pont il vient de mettre le pied.
            NetworkedEnemy.Appeared += OnEnemyAppeared;
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            NetMessageRelay.Forget(NetMessageKind.EtatNiveau, OnLevelStateReceived);
            NetworkedEnemy.Appeared -= OnEnemyAppeared;
        }

        protected override void OnLevelStarted()
        {
            _hullLeft = _hullPoints;
            _announcedHull = -1f;
            _boss = null;

            if (_ship == null || _finishZone == null)
            {
                Debug.LogWarning($"{nameof(PirateLevelController)} : bateau ou zone d'arrivée non assigné.");
            }

            _shipController = _ship == null ? null : _ship.GetComponent<ShipController>();

            // La suite de hasard du niveau est ouverte ici comme dans les autres niveaux, pour
            // qu'une traversée reprise ne parte pas sur la suite de celle d'avant.
            SessionRandom.BeginLevel(Definition != null ? Definition.Id : gameObject.scene.name);

            // Le tracé repart de zéro : une traversée reprise ne garde pas la mer de la précédente.
            _routeApplied = false;

            // Les trois gardiens dorment jusqu'au tirage : monté éveillé, celui du fond de carte
            // canonnerait le navire depuis le départ.
            foreach (PirateBoss boss in _bosses)
            {
                if (boss != null)
                {
                    boss.gameObject.SetActive(false);
                }
            }

            if (NetworkAuthority.IsHost)
            {
                // L'hôte tire la mer et la dit avant tout le reste : le gardien qu'il annoncera
                // ensuite se tient à l'arrivée, dont la place vient d'être décidée.
                //
                // Tiré à partir de un, jamais zéro : zéro est ici le mot pour « je ne connais pas
                // encore le tracé », et une graine nulle serait donc une mer que personne ne pose —
                // l'hôte n'appliquant rien, les clients attendant une annonce déjà passée, et
                // l'arrivée restant là où le montage l'avait laissée. Une chance sur deux
                // milliards, mais qui ne se reproduirait jamais et ne se diagnostiquerait pas.
                _routeSeed = 1 + SessionRandom.Level.Next(int.MaxValue - 1);
                ApplyRoute();
                AnnounceRoute();
                return;
            }

            // Un client dont la graine est déjà arrivée pose sa mer maintenant : le canal écoute
            // depuis le chargement de la scène, et l'annonce a pu précéder le démarrage.
            if (_routeSeed != 0)
            {
                ApplyRoute();
            }

            if (_reportedHull >= 0f)
            {
                _hullLeft = _reportedHull;
            }

            // Un client dont le gardien était déjà annoncé le remet debout : son démarrage vient de
            // le rendormir, et plus rien d'autre ne le réveillerait.
            if (_announcedBoss != NoBoss)
            {
                WakeBoss(_announcedBoss);
            }
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            if (_boss != null)
            {
                _boss.Defeated -= OnBossDefeated;
            }
        }

        /// <summary>
        /// Retire des points de structure au bateau. Appelé par les ennemis du niveau, qui ne
        /// frappent que là où on les fait agir : la garde d'autorité est ici en second rideau,
        /// pour que l'oubli d'une seule ne coule pas le navire d'un seul joueur.
        /// </summary>
        public void DamageHull(float amount)
        {
            if (!IsRunning || amount <= 0f || !NetworkAuthority.IsHost)
            {
                return;
            }

            _hullLeft = Mathf.Max(0f, _hullLeft - amount);
            AnnounceHull();

            if (_hullLeft <= 0f)
            {
                ReportFailure();
            }
        }

        private void Update()
        {
            if (!IsRunning || _ship == null || _finishZone == null)
            {
                return;
            }

            // L'arrivée se constate là où l'on décide, et le gardien s'y tire au sort. Deux machines
            // qui tireraient chacune le leur mettraient les deux équipiers devant deux adversaires
            // différents, et l'un des deux se battrait contre ce que l'autre ne voit pas.
            if (!NetworkAuthority.IsHost)
            {
                return;
            }

            // Le gardien réveillé, la zone d'arrivée n'a plus rien à dire : c'est sa chute qui
            // termine le niveau, et repasser dans le cercle ne doit pas le gagner à sa place.
            if (_boss != null)
            {
                return;
            }

            if (Vector3.Distance(_ship.position, _finishZone.position) <= _finishRadius)
            {
                BeginBossFight();
            }
        }

        /// <summary>
        /// Réveille un gardien au hasard. Au hasard et non selon la difficulté ou l'ordre : les
        /// trois se combattent de trois façons différentes, et savoir lequel attend enlèverait à
        /// l'équipe la seule raison qu'elle a d'arriver prête à tout.
        /// </summary>
        private void BeginBossFight()
        {
            int index = PickBossIndex();

            if (index < 0)
            {
                // Une arrivée sans gardien reste une arrivée : le niveau se gagne comme avant
                // plutôt que de rester en course indéfiniment sur un défaut de montage.
                Debug.LogWarning($"{nameof(PirateLevelController)} : aucun gardien monté à l'arrivée.");
                ReportSuccess();
                return;
            }

            WakeBoss((byte)index);
            AnnounceStep();
        }

        /// <summary>
        /// Met debout le gardien de ce rang. Écrite pour être jouée aussi bien par celui qui tire
        /// que par celui qui l'apprend : c'est ce qui met les deux équipiers devant la même bête.
        /// </summary>
        private void WakeBoss(byte index)
        {
            if (index >= _bosses.Count || _bosses[index] == null)
            {
                return;
            }

            _boss = _bosses[index];
            _boss.Defeated += OnBossDefeated;
            _boss.BeginFight(this, _shipController);
        }

        /// <summary>
        /// Le rang du gardien tiré, ou moins un s'il n'y en a aucun.
        ///
        /// Le tirage reste celui du moteur, et non la suite commune du niveau : il n'a lieu que
        /// chez celui qui décide, et son résultat repart annoncé. Puiser dans la suite commune d'un
        /// seul côté la décalerait pour tout ce que le niveau y tirerait ensuite.
        /// </summary>
        private int PickBossIndex()
        {
            List<int> candidates = new List<int>();

            for (int i = 0; i < _bosses.Count; i++)
            {
                if (_bosses[i] != null)
                {
                    candidates.Add(i);
                }
            }

            return candidates.Count == 0 ? -1 : candidates[Random.Range(0, candidates.Count)];
        }

        /// <summary>
        /// Raccorde au navire ce qui vient d'y débarquer. Vaut chez l'hôte comme chez ceux qui le
        /// reçoivent : sans navire, un assaillant reste planté là où la chaloupe l'a posé pendant
        /// que le pont file sous lui.
        /// </summary>
        private void OnEnemyAppeared(NetworkedEnemy enemy)
        {
            PirateBoarder boarder = enemy == null ? null : enemy.GetComponent<PirateBoarder>();

            if (boarder == null || _shipController == null)
            {
                return;
            }

            boarder.Board(_shipController);
        }

        /// <summary>
        /// Ce qui reste de la coque, annoncé à chaque coup encaissé et non à chaque image : une
        /// coque ne perd de points que quand on la touche, et un flux permanent pour une valeur
        /// immobile est précisément ce que ce canal ne sait pas porter.
        /// </summary>
        private void AnnounceHull()
        {
            if (Mathf.Approximately(_hullLeft, _announcedHull))
            {
                return;
            }

            _announcedHull = _hullLeft;

            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)LevelStateAspect.PvCoque);
            writer.WriteQuantized(_hullLeft, HullScale);
            NetMessageRelay.Announce(NetMessageKind.EtatNiveau, 0u, writer);
        }

        /// <summary>Dit où en est la traversée, et lequel des trois gardiens attend l'équipe.</summary>
        private void AnnounceStep()
        {
            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)LevelStateAspect.EtapeDeLaTraversee);
            writer.WriteByte(_boss == null ? StepRoute : StepBoss);
            writer.WriteByte((byte)_bosses.IndexOf(_boss));
            NetMessageRelay.Announce(NetMessageKind.EtatNiveau, 0u, writer);
        }

        /// <summary>Dit la graine du tracé. Quatre octets, d'où six chaloupes et une arrivée.</summary>
        private void AnnounceRoute()
        {
            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)LevelStateAspect.TraceDeLaMer);
            writer.WriteInt(_routeSeed);
            NetMessageRelay.Announce(NetMessageKind.EtatNiveau, 0u, writer);
        }

        /// <summary>
        /// Pose la mer : l'arrivée là où le tirage la met, les chaloupes semées autour de la route
        /// et d'autant plus serrées qu'on approche du bout.
        ///
        /// Rejouable sans dommage, et c'est voulu : l'hôte l'applique en tirant, un client en
        /// recevant, et l'ordre des deux n'est pas garanti. Le tracé ne dépend que de la graine,
        /// donc l'appliquer deux fois donne deux fois la même mer.
        ///
        /// Les hauteurs ne sont pas touchées. Tout flotte, et c'est le montage qui a décidé à
        /// quelle altitude — le tracé n'a d'avis que sur le plan d'eau.
        /// </summary>
        private void ApplyRoute()
        {
            if (_routeApplied || _routeSeed == 0)
            {
                return;
            }

            PirateRoute route = PirateRoute.Draw(_routeSeed, PirateRouteSettings.Default);
            _routeApplied = true;

            if (_finishZone != null)
            {
                Vector3 place = _finishZone.position;
                _finishZone.position = new Vector3(route.Finish.X, place.y, route.Finish.Z);
            }

            int count = Mathf.Min(_skiffs.Count, route.Skiffs.Count);

            for (int i = 0; i < count; i++)
            {
                if (_skiffs[i] == null)
                {
                    continue;
                }

                Vector3 place = _skiffs[i].position;
                _skiffs[i].position = new Vector3(route.Skiffs[i].X, place.y, route.Skiffs[i].Z);
            }
        }

        private void OnLevelStateReceived(NetMessage message)
        {
            // L'hôte reçoit ses propres annonces : il vient de les appliquer en les décidant.
            if (NetworkAuthority.IsHost)
            {
                return;
            }

            NetReader reader = message.OpenPayload();

            switch ((LevelStateAspect)reader.ReadByte())
            {
                case LevelStateAspect.TraceDeLaMer:
                    int seed = reader.ReadInt();

                    if (!reader.IsIntact || seed == 0)
                    {
                        break;
                    }

                    _routeSeed = seed;

                    // Posée tout de suite si le niveau tourne déjà, gardée sinon : le démarrage la
                    // reprendra. C'est le même soin que pour le gardien, et pour la même raison —
                    // le canal parle avant que la traversée s'ouvre.
                    if (IsRunning)
                    {
                        ApplyRoute();
                    }

                    break;

                case LevelStateAspect.PvCoque:
                    float hull = reader.ReadQuantized(HullScale);

                    if (reader.IsIntact)
                    {
                        _reportedHull = hull;
                        _hullLeft = hull;
                    }

                    break;

                case LevelStateAspect.EtapeDeLaTraversee:
                    byte step = reader.ReadByte();
                    byte index = reader.ReadByte();

                    if (!reader.IsIntact || step != StepBoss)
                    {
                        break;
                    }

                    _announcedBoss = index;

                    // Le niveau peut n'avoir pas encore démarré ici : la mémoire ci-dessus suffira
                    // alors, et le réveil aura lieu au démarrage.
                    if (IsRunning && _boss == null)
                    {
                        WakeBoss(index);
                    }

                    break;
            }
        }

        private void OnBossDefeated(PirateBoss boss)
        {
            // Un client voit tomber le même gardien mais ne conclut rien : l'issue d'un niveau se
            // prononce une seule fois pour toute l'équipe, et c'est l'hôte qui la prononce.
            if (NetworkAuthority.IsHost)
            {
                ReportSuccess();
            }
        }
    }
}
