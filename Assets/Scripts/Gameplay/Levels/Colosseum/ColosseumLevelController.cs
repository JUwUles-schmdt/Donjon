using Donjon.Core.Flow;
using Donjon.Core.Levels;
using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Levels.Alien;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Colosseum
{
    /// <summary>
    /// Niveau du pool difficile : tenir un nombre de vagues dans l'arène, puis abattre ce qui entre
    /// à la fin.
    ///
    /// Les assaillants viennent des autres niveaux, mélangés et tirés au hasard : une pièce
    /// d'échecs, un pirate, un rat, dans un ordre que rien n'annonce. C'est le seul niveau qui
    /// demande de reconnaître un adversaire au lieu de l'apprendre — ailleurs, on sait ce qu'on va
    /// affronter avant d'entrer, et l'on choisit son arme en conséquence. Ici, la même arme devra
    /// servir contre ce qui charge et contre ce qui détale.
    ///
    /// Il n'a ni minuteur ni objectif à ramasser. Ce qu'il demande tient en une phrase — rester
    /// debout — et c'est ce qui en fait le niveau où l'on va mesurer ce que valent ses paliers.
    ///
    /// C'est le seul des trois niveaux de sa phase à devoir annoncer quoi que ce soit, et la raison
    /// est structurelle : chez un client, la liste du lâcher de vagues est vide par construction —
    /// il ne fait naître personne — si bien que la fin d'une vague n'y est jamais constatée et que
    /// le compte n'avance pas tout seul. Là où le ménage et la chasse aux rats comptent des objets
    /// répliqués et tombent d'accord sans échanger un octet, l'arène doit dire où elle en est.
    /// </summary>
    public class ColosseumLevelController : LevelController
    {
        /// <summary>Le répit en cours, dans les fanions d'une annonce de vague.</summary>
        private const byte BreathingFlag = 1;

        /// <summary>Le gardien est entré, dans ces mêmes fanions.</summary>
        private const byte BossFlag = 2;

        [Header("Vagues")]
        [SerializeField] private WaveSpawner _spawner;

        [Tooltip("Nombre de vagues avant que le gardien n'entre.")]
        [SerializeField] private int _waveCount = 5;

        [SerializeField] private int _firstWaveSize = 3;

        [Tooltip("Ce que chaque vague ajoute à la précédente.")]
        [SerializeField] private int _waveGrowth = 2;

        [Tooltip("Répit entre deux vagues : de quoi souffler, pas de quoi se remettre.")]
        [SerializeField] private float _breathSeconds = 4f;

        [Header("Gardien")]
        [Tooltip("Ce qui entre quand les vagues sont passées. Éteint jusque-là.")]
        [SerializeField] private AdaptiveAlien _boss;

        private int _wavesDone;
        private float _nextWaveTime;
        private bool _isBossFight;
        private bool _isWaitingForWave;

        /// <summary>L'effectif tel qu'on l'a annoncé, pour ne reparler qu'aux changements.</summary>
        private int _announcedStanding = -1;

        /// <summary>L'effectif reçu de l'hôte, chez qui ne compte rien.</summary>
        private int _reportedStanding;

        /// <summary>
        /// L'entrée du gardien, telle qu'elle a été annoncée.
        ///
        /// Gardée parce que l'annonce peut précéder le démarrage du niveau chez celui qui la
        /// reçoit : le canal écoute dès le chargement de la scène, alors que le contrôleur n'ouvre
        /// son arène qu'une fois l'équipe au complet — et son démarrage éteint le gardien. Sans
        /// cette mémoire, un client arrivé en retard le verrait s'éteindre pour de bon.
        /// </summary>
        private bool _announcedBossAwake;

        /// <summary>Vagues déjà repoussées.</summary>
        public int WavesDone => _wavesDone;

        public int WaveCount => _waveCount;

        /// <summary>
        /// Vagues qu'il reste à repousser avant le gardien, celle en cours comprise. C'est le seul
        /// chiffre que l'arène doive à l'équipe : elle n'a ni minuteur ni objectif à ramasser, et
        /// sans lui rien ne dit si l'on est au début d'une épreuve ou à la fin.
        /// </summary>
        public int WavesRemaining => Mathf.Max(0, _waveCount - _wavesDone);

        /// <summary>
        /// Assaillants encore debout dans la piste. Chez l'hôte, ce que son lâcher de vagues tient ;
        /// ailleurs, ce qu'il a annoncé — la liste locale d'un client est vide, et compter dessus
        /// afficherait « zéro debout » au milieu d'une mêlée.
        /// </summary>
        public int EnemiesStanding
        {
            get
            {
                if (!NetworkAuthority.IsHost)
                {
                    return _reportedStanding;
                }

                return _spawner == null ? 0 : _spawner.AliveCount;
            }
        }

        /// <summary>Vrai pendant le répit qui sépare deux vagues.</summary>
        public bool IsBreathing => _isWaitingForWave;

        /// <summary>Vrai une fois le gardien entré.</summary>
        public bool IsBossFight => _isBossFight;

        protected override void OnEnable()
        {
            base.OnEnable();
            NetMessageRelay.Listen(NetMessageKind.EtatNiveau, OnLevelStateReceived);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            NetMessageRelay.Forget(NetMessageKind.EtatNiveau, OnLevelStateReceived);
        }

        protected override void OnLevelStarted()
        {
            if (_spawner == null)
            {
                Debug.LogWarning($"{nameof(ColosseumLevelController)} : aucun lâcher de vagues monté.");
                ReportFailure();
                return;
            }

            _wavesDone = 0;
            _isBossFight = false;
            _announcedStanding = -1;

            // La suite de hasard du niveau est ouverte avant tout tirage, pour qu'un niveau rejoué
            // ne relâche pas exactement les mêmes vagues aux mêmes places.
            SessionRandom.BeginLevel(Definition != null ? Definition.Id : gameObject.scene.name);

            _spawner.WaveCleared += OnWaveCleared;

            // Le gardien attend hors jeu : posé éveillé, il traverserait les cinq vagues avec
            // l'équipe et le dernier temps n'aurait plus rien à annoncer.
            if (_boss != null)
            {
                _boss.gameObject.SetActive(false);
                _boss.Defeated += OnBossDefeated;
            }

            // Un client dont le gardien était déjà annoncé le remet debout : son démarrage vient de
            // l'éteindre, et plus rien d'autre ne le rallumerait.
            if (!NetworkAuthority.IsHost && _announcedBossAwake)
            {
                WakeBoss();
            }

            ScheduleWave();
        }

        protected override void OnLevelFinished(LevelOutcome outcome)
        {
            if (_spawner != null)
            {
                _spawner.WaveCleared -= OnWaveCleared;
                _spawner.Clear();
            }

            if (_boss != null)
            {
                _boss.Defeated -= OnBossDefeated;
            }
        }

        private void Update()
        {
            if (!IsRunning)
            {
                return;
            }

            // L'enchaînement appartient à l'hôte, et à lui seul. Un client qui lâcherait aussi sa
            // vague ne ferait naître personne — le service de naissance ne crée que chez celui qui
            // décide — mais il puiserait dans la suite de hasard du niveau, et la décalerait de
            // celle de l'hôte pour tout le reste de la partie.
            if (!NetworkAuthority.IsHost)
            {
                return;
            }

            AnnounceStandingIfChanged();

            if (!_isWaitingForWave || Time.time < _nextWaveTime)
            {
                return;
            }

            _isWaitingForWave = false;

            if (_wavesDone >= _waveCount)
            {
                BeginBossFight();
                return;
            }

            _spawner.SpawnWave(_firstWaveSize + _wavesDone * _waveGrowth);
            AnnounceWave();
        }

        /// <summary>
        /// Ouvre le dernier temps. Les points de vie du gardien suivent l'effectif, comme partout
        /// ailleurs, et se fixent à son entrée : c'est le moment où l'on sait combien d'équipiers
        /// sont encore debout pour l'accueillir.
        /// </summary>
        private void BeginBossFight()
        {
            if (_boss == null)
            {
                _isBossFight = true;

                // Une arène sans gardien se gagne aux vagues plutôt que de rester ouverte : mieux
                // vaut un niveau qui s'achève trop tôt qu'un niveau dont on ne sort pas.
                Debug.LogWarning($"{nameof(ColosseumLevelController)} : aucun gardien monté, l'arène se gagne aux vagues.");

                if (NetworkAuthority.IsHost)
                {
                    ReportSuccess();
                }

                return;
            }

            WakeBoss();
            AnnounceWave();
            AnnounceBossAwake();
        }

        /// <summary>
        /// Met le gardien debout. Écrite pour être jouée aussi bien par celui qui décide que par
        /// celui qui l'apprend, et rejouable sans dommage : c'est le seul moyen que les deux
        /// équipiers voient entrer la même créature, plutôt qu'un seul se battre contre elle.
        ///
        /// Le gardien n'est pas déraciné en prefab pour autant. Il est référencé depuis la scène
        /// par ce contrôleur, et le faire naître de l'hôte casserait cette liaison pour ne rien
        /// gagner : ce qui est déjà là n'a pas à naître, il n'a qu'à être réveillé au même instant.
        /// </summary>
        private void WakeBoss()
        {
            _isBossFight = true;

            if (_boss == null)
            {
                return;
            }

            _boss.gameObject.SetActive(true);

            // Sans effet au second appel : l'effectif ne majore les points de vie qu'une fois, et
            // les siens reviendront de toute façon annoncés par celui qui les retranche.
            _boss.ApplyTeamScaling();
        }

        /// <summary>
        /// Dit que le gardien est entré. Un fanion de plus sur l'annonce de vague aurait suffi à le
        /// signaler, mais pas à le réveiller : le réveil est un instant, et un aspect qui ne dit que
        /// cela se lit chez qui n'a pas encore démarré son niveau, et se rejoue à son démarrage.
        /// </summary>
        private void AnnounceBossAwake()
        {
            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)LevelStateAspect.PatronEveille);
            NetMessageRelay.Announce(NetMessageKind.EtatNiveau, 0u, writer);
        }

        private void OnWaveCleared()
        {
            if (!IsRunning || _isBossFight)
            {
                return;
            }

            _wavesDone++;
            ScheduleWave();
            AnnounceWave();
        }

        private void ScheduleWave()
        {
            _isWaitingForWave = true;
            _nextWaveTime = Time.time + _breathSeconds;
        }

        /// <summary>
        /// Où en est l'arène : la vague faite, et ce qui la qualifie. Annoncée à ses changements et
        /// non à chaque image — une vague dure des dizaines de secondes, et un flux permanent pour
        /// une valeur immobile est précisément ce que ce canal ne sait pas porter.
        /// </summary>
        private void AnnounceWave()
        {
            byte flags = 0;

            if (_isWaitingForWave)
            {
                flags |= BreathingFlag;
            }

            if (_isBossFight)
            {
                flags |= BossFlag;
            }

            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)LevelStateAspect.NumeroDeVague);
            writer.WriteByte((byte)Mathf.Clamp(_wavesDone, 0, 255));
            writer.WriteByte(flags);
            NetMessageRelay.Announce(NetMessageKind.EtatNiveau, 0u, writer);
        }

        /// <summary>
        /// L'effectif debout, annoncé quand il change. C'est le seul des deux chiffres de l'arène
        /// qui bouge à la cadence des morts, d'où un aspect à lui plutôt qu'un renvoi complet de
        /// l'état à chaque créature abattue.
        /// </summary>
        private void AnnounceStandingIfChanged()
        {
            int standing = _spawner == null ? 0 : _spawner.AliveCount;

            if (standing == _announcedStanding)
            {
                return;
            }

            _announcedStanding = standing;

            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)LevelStateAspect.EffectifRestant);
            writer.WriteUShort((ushort)Mathf.Max(0, standing));
            NetMessageRelay.Announce(NetMessageKind.EtatNiveau, 0u, writer);
        }

        /// <summary>
        /// Ce que l'hôte annonce de son arène. Un aspect qu'on ne connaît pas est simplement passé :
        /// sa longueur est écrite devant lui par le canal, et l'ignorer ne décale rien des messages
        /// qui le suivent dans le même paquet.
        /// </summary>
        private void OnLevelStateReceived(NetMessage message)
        {
            if (NetworkAuthority.IsHost)
            {
                return;
            }

            NetReader reader = message.OpenPayload();

            switch ((LevelStateAspect)reader.ReadByte())
            {
                case LevelStateAspect.NumeroDeVague:
                    int done = reader.ReadByte();
                    byte flags = reader.ReadByte();

                    if (reader.IsIntact)
                    {
                        _wavesDone = done;
                        _isWaitingForWave = (flags & BreathingFlag) != 0;
                        _isBossFight = (flags & BossFlag) != 0;
                    }

                    break;

                case LevelStateAspect.EffectifRestant:
                    int standing = reader.ReadUShort();

                    if (reader.IsIntact)
                    {
                        _reportedStanding = standing;
                    }

                    break;

                case LevelStateAspect.PatronEveille:
                    _announcedBossAwake = true;

                    // Le niveau peut n'avoir pas encore démarré ici : la mémoire ci-dessus suffira
                    // alors, et le réveil aura lieu au démarrage.
                    if (IsRunning)
                    {
                        WakeBoss();
                    }

                    break;
            }
        }

        private void OnBossDefeated(AdaptiveAlien boss)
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
