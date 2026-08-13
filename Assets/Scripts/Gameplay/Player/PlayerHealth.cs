using System;
using System.Collections.Generic;
using Donjon.Core.Audio;
using Donjon.Core.Combat;
using Donjon.Core.Economy;
using Donjon.Core.Net;
using Donjon.Gameplay.Audio;
using Fusion;
using UnityEngine;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// Les points de vie d'un joueur, son passage à terre et sa relève. Le maximum vient du palier
    /// d'armure de l'équipe, ce qui rend l'achat visible en jeu et pas seulement dans le shop.
    ///
    /// <b>En partie, une seule de ces barres fait foi.</b> C'est celle de l'hôte : il simule les
    /// créatures, c'est donc chez lui que tombent les coups, et c'est chez lui que l'arme d'un
    /// client est rejouée. Tant que rien ne redescendait, un client frappé sur l'écran de l'hôte se
    /// voyait en pleine forme sur le sien — sa barre ne bougeait pas, sa mise à terre n'arrivait
    /// jamais, et l'échec d'équipe se prononçait d'un seul côté. Les autres écrans n'appliquent donc
    /// que ce qu'on leur annonce, exactement comme <see cref="Combat.EnemyHealth"/>, et n'ont jamais
    /// leur mot à dire.
    ///
    /// Deux choses seulement remontent en sens inverse, parce qu'elles se déclenchent à la main de
    /// celui qui les fait et que l'hôte n'a aucun moyen de les apprendre autrement : relever un
    /// coéquipier, et boire sa panacée. Voir <see cref="PlayerVitalsAspect"/>.
    ///
    /// Hors ligne, rien de tout cela ne se voit : <see cref="NetworkAuthority.Simulates"/> rend vrai
    /// pour un avatar sans identité réseau, et le solo garde le chemin qu'il avait.
    /// </summary>
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        /// <summary>Ce par quoi les points de vie sont multipliés pour tenir dans deux octets.</summary>
        private const float HealthScale = 10f;

        /// <summary>Ce par quoi une part de soin demandée est multipliée pour tenir dans deux octets.</summary>
        private const float RatioScale = 1000f;

        private static readonly List<PlayerHealth> s_activePlayers = new List<PlayerHealth>();
        private static bool s_allDownedAnnounced;

        [Header("Points de vie")]
        [SerializeField] private float _baseMaxHealth = 100f;

        [Header("Relève")]
        [Tooltip("Part des points de vie maximum rendue au joueur relevé.")]
        [SerializeField, Range(0.05f, 1f)] private float _reviveHealthRatio = 0.5f;

        [Tooltip("Distance au-delà de laquelle l'hôte refuse une relève demandée par un client.")]
        [SerializeField] private float _reviveReachTolerance = 4f;

        private HealthPool _health;
        private ProgressionState _progression;
        private NetworkObject _object;
        private bool _isDowned;
        private bool _isReady;
        private float _damageReduction;

        /// <summary>
        /// Émis quand tous les joueurs présents sont à terre au même moment. Émis une seule fois
        /// tant qu'aucun joueur n'est relevé, même si plusieurs tombent dans la même image.
        /// </summary>
        public static event Action AllPlayersDowned;

        public static IReadOnlyList<PlayerHealth> ActivePlayers => s_activePlayers;

        public event Action<PlayerHealth> Downed;

        public event Action<PlayerHealth> Revived;

        public HealthPool Health
        {
            get
            {
                EnsureReady();
                return _health;
            }
        }

        /// <summary>Un joueur à terre est immobilisé, ne frappe plus et n'encaisse plus de dégâts.</summary>
        public bool IsDowned => _isDowned;

        /// <summary>
        /// L'identité que le simulateur a donnée à cet avatar, la même sur toutes les machines.
        /// C'est elle qu'un message porte pour désigner de qui il parle. Zéro hors ligne, où il n'y
        /// a personne à qui le dire.
        /// </summary>
        public uint NetId => _object != null && _object.IsValid ? _object.Id.Raw : 0u;

        /// <summary>
        /// Vrai quand c'est ici qu'on décide de cette barre de vie — chez l'hôte, et partout hors
        /// ligne. C'est la seule question que se posent tous les points d'entrée qui la font bouger.
        /// </summary>
        public bool IsSimulated => NetworkAuthority.Simulates(_object);

        /// <summary>
        /// Vrai quand le joueur assis devant cette machine est celui qui pilote cet avatar. La
        /// relève et la panacée s'en servent : ce sont ses gestes à lui, pas ceux de la copie d'un
        /// coéquipier qui écoute les mêmes touches.
        /// </summary>
        public bool IsOwned => NetworkAuthority.Owns(_object);

        /// <summary>Vivant au sens du contrat de dégâts : un joueur à terre n'est plus une cible.</summary>
        public bool IsAlive => !_isDowned;

        /// <summary>
        /// La part des dégâts que le joueur ne subit pas, de 0 à 1. Nulle en temps normal, elle ne
        /// monte que le temps d'une parade.
        /// </summary>
        public float DamageReduction => _damageReduction;

        /// <summary>
        /// Couvre le joueur, ou le découvre en revenant à zéro.
        ///
        /// La réduction est tenue ici plutôt que dans le tour qui la pose : c'est le porteur qui
        /// encaisse, et rien de ce qui le frappe n'a à savoir qu'une parade existe. C'est aussi ce
        /// qui fait qu'une parade couvre contre un boulet de canon comme contre une pièce d'échecs.
        /// </summary>
        public void SetDamageReduction(float ratio)
        {
            _damageReduction = Mathf.Clamp01(ratio);
        }

        private void Awake()
        {
            _object = GetComponent<NetworkObject>();
            EnsureReady();
        }

        private void OnEnable()
        {
            EnsureReady();
            NetMessageRelay.Listen(NetMessageKind.PvJoueur, OnVitalsMessage);

            // L'hôte dit l'état d'un avatar qui vient d'entrer en jeu. Un seul message par
            // naissance, et il évite le seul cas où l'annonce au changement ne suffit pas : un
            // arrivant dont l'équipe a déjà encaissé verrait sinon quatre barres pleines jusqu'au
            // prochain coup reçu par chacun.
            AnnounceVitals();
        }

        private void OnDisable()
        {
            NetMessageRelay.Forget(NetMessageKind.PvJoueur, OnVitalsMessage);
            Unregister();
        }

        private void OnDestroy()
        {
            Unregister();

            if (_health != null)
            {
                _health.Depleted -= OnHealthDepleted;
            }
        }

        /// <summary>
        /// Prépare les points de vie et inscrit le joueur au registre d'équipe. Appelée depuis
        /// <see cref="Awake"/> mais aussi depuis chaque point d'entrée public : Unity n'appelle pas
        /// <see cref="Awake"/> hors mode Play, et l'ordre d'exécution entre composants n'est pas garanti.
        /// </summary>
        private void EnsureReady()
        {
            if (_isReady)
            {
                Register();
                return;
            }

            _isReady = true;
            _health = new HealthPool(_baseMaxHealth);
            _health.Depleted += OnHealthDepleted;
            Register();

            // L'avatar se rattache seul à la progression de l'équipe quand la boucle tourne :
            // sans cela, chaque scène devrait recâbler ses joueurs à la main.
            if (_progression == null && Core.Flow.GameFlowController.Instance != null)
            {
                BindProgression(Core.Flow.GameFlowController.Instance.Progression);
            }
        }

        private void Register()
        {
            if (s_activePlayers.Contains(this))
            {
                return;
            }

            s_activePlayers.Add(this);

            // Un joueur qui rejoint remet le compteur : l'équipe n'est plus entièrement à terre.
            s_allDownedAnnounced = false;
        }

        private void Unregister()
        {
            s_activePlayers.Remove(this);
        }

        /// <summary>
        /// Rattache ce joueur à la progression de l'équipe, d'où vient son plafond de points de vie.
        /// Sans progression, le joueur garde son maximum de base : la scène reste jouable au montage.
        /// </summary>
        public void BindProgression(ProgressionState progression)
        {
            EnsureReady();

            if (_progression != null)
            {
                _progression.UpgradePurchased -= OnUpgradePurchased;
            }

            _progression = progression;

            if (_progression != null)
            {
                _progression.UpgradePurchased += OnUpgradePurchased;
            }

            RefreshMaxHealth();
        }

        public void TakeDamage(DamageInfo damage)
        {
            // Le jeu est strictement joueurs contre environnement : un coup venant d'un joueur
            // n'atteint jamais un autre joueur, quelle que soit la portée de l'arme.
            if (damage.FromPlayer)
            {
                return;
            }

            // Un client ne retranche rien, pas même sur son propre avatar. Ce qui le frappe est
            // simulé chez l'hôte — les créatures, le venin qu'elles posent, la mer — et retrancher
            // ici en plus donnerait une barre qui descend deux fois : une chez lui, une à
            // l'annonce. Il ne perd rien à attendre : le coup est déjà porté là où il compte.
            if (!IsSimulated || _isDowned)
            {
                return;
            }

            EnsureReady();
            _health.TakeDamage(damage.Amount * (1f - _damageReduction));
            SoundDirector.Instance?.Play(SoundRoles.CoupEncaisseJoueur, transform.position);
            AnnounceVitals();
        }

        /// <summary>
        /// Rend des points de vie, sans jamais dépasser le maximum. Un joueur à terre n'en reçoit
        /// pas : il attend qu'un coéquipier vienne le relever, et rien d'autre ne doit le remettre
        /// debout — surtout pas une arme qui continuerait de frapper.
        ///
        /// Décidée chez l'hôte comme le reste, et sans demande à prévoir : le vol de vie d'une arme
        /// est déjà calculé là-bas — <c>PlayerWeapon.StrikeFromNetwork</c> rejoue le coup d'un
        /// client sur sa copie de l'avatar, vol de vie compris. Le seul soin qu'il faille faire
        /// remonter est celui qu'on boit, et il passe par <see cref="RequestHeal"/>.
        /// </summary>
        public void Heal(float amount)
        {
            if (!IsSimulated || _isDowned || amount <= 0f)
            {
                return;
            }

            EnsureReady();
            _health.Heal(amount);
            AnnounceVitals();
        }

        /// <summary>
        /// Demande à rendre une part du maximum. C'est la porte de la panacée, seul soin qui parte
        /// d'une touche et non d'un coup : l'hôte n'a aucun moyen de l'apprendre autrement.
        ///
        /// Chez qui décide, elle est appliquée sur place — l'hôte est son propre demandeur, et le
        /// solo garde ainsi un chemin direct. Chez un client, elle part et rien n'est appliqué
        /// localement : c'est l'état que l'hôte redira qui fera monter la barre.
        /// </summary>
        public void RequestHeal(float ratio)
        {
            ratio = Mathf.Clamp01(ratio);

            if (_isDowned || ratio <= 0f)
            {
                return;
            }

            if (IsSimulated)
            {
                Heal(Health.Max * ratio);
                return;
            }

            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)PlayerVitalsAspect.DemandeDeSoin);
            writer.WriteQuantized(ratio, RatioScale);
            NetMessageRelay.Request(NetMessageKind.PvJoueur, NetId, writer);
        }

        /// <summary>
        /// Demande à relever ce joueur-ci. Appelée par <see cref="ReviveInteraction"/> au bout de sa
        /// jauge, sur la machine de celui qui relève.
        /// </summary>
        public void RequestRevive()
        {
            if (IsSimulated)
            {
                Revive();
                return;
            }

            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)PlayerVitalsAspect.DemandeDeReleve);
            NetMessageRelay.Request(NetMessageKind.PvJoueur, NetId, writer);
        }

        /// <summary>
        /// Ajoute des points de vie maximum, et les rend dans la foulée.
        ///
        /// Rendus, parce qu'un bonus de vie qui ne remplirait pas ce qu'il ajoute ne se sentirait
        /// qu'au prochain soin : on l'aurait ramassé sans rien voir changer.
        /// </summary>
        public void AddMaxHealthBonus(float amount)
        {
            // Le coffre s'ouvre sur chaque machine qui voit un joueur à sa portée, celle de l'hôte
            // comprise : sans cette garde le bonus se poserait deux fois pour un seul coffre, et le
            // maximum d'un client partirait au-dessus de celui que l'hôte lui compte.
            if (!IsSimulated || amount <= 0f)
            {
                return;
            }

            EnsureReady();
            _baseMaxHealth += amount;
            RefreshMaxHealth();
            _health.Heal(amount);
            AnnounceVitals();
        }

        /// <summary>Remet le joueur debout avec une fraction de ses points de vie maximum.</summary>
        public void Revive()
        {
            EnsureReady();

            if (!IsSimulated || !_isDowned)
            {
                return;
            }

            _isDowned = false;
            _health.SetToRatio(_reviveHealthRatio);
            s_allDownedAnnounced = false;
            Revived?.Invoke(this);
            AnnounceVitals();
        }

        /// <summary>
        /// Remet le joueur debout et en pleine vie, ce que fait le retour au hub.
        ///
        /// Volontairement sans garde d'hôte : c'est une remise à un état connu, identique sur toutes
        /// les machines, et non une décision qui pourrait diverger. Chacune peut donc la jouer chez
        /// elle sans attendre — ce qui évite qu'un client passe la traversée du hub avec la barre
        /// vide sur laquelle le niveau s'est terminé. L'hôte l'annonce quand même : cela ne coûte
        /// qu'un message par retour, et cela retire l'hypothèse que tout le monde soit bien passé
        /// par ici.
        /// </summary>
        public void ResetForHub()
        {
            EnsureReady();
            _isDowned = false;
            RefreshMaxHealth();
            _health.Refill();
            s_allDownedAnnounced = false;
            Revived?.Invoke(this);
            AnnounceVitals();
        }

        private void OnUpgradePurchased(UpgradeKey key)
        {
            if (key == UpgradeKey.Armor)
            {
                RefreshMaxHealth();
                AnnounceVitals();
            }
        }

        /// <summary>
        /// Recalcule le plafond depuis le palier d'armure de l'équipe.
        ///
        /// Chez qui décide, et là seulement : sur un client, la réserve est celle que l'hôte a
        /// annoncée, et la recalculer depuis un <c>_baseMaxHealth</c> local — que les bonus de
        /// vigueur ne majorent plus, puisqu'ils se posent chez l'hôte — écraserait le bon plafond
        /// par un plafond de départ à chaque achat d'armure.
        /// </summary>
        private void RefreshMaxHealth()
        {
            if (!IsSimulated)
            {
                return;
            }

            float max = _progression == null ? _baseMaxHealth : _progression.GetMaxHealth(_baseMaxHealth);
            _health.SetMax(max);
        }

        private void OnHealthDepleted()
        {
            if (_isDowned)
            {
                return;
            }

            _isDowned = true;
            Downed?.Invoke(this);
            AnnounceIfEveryoneIsDown();
        }

        private static void AnnounceIfEveryoneIsDown()
        {
            // Une entrée détruite reste dans la liste si OnDisable n'a pas été joué ; la purger ici
            // évite qu'un avatar disparu compte comme un coéquipier encore debout.
            s_activePlayers.RemoveAll(player => player == null);

            if (s_allDownedAnnounced || s_activePlayers.Count == 0)
            {
                return;
            }

            foreach (PlayerHealth player in s_activePlayers)
            {
                if (!player._isDowned)
                {
                    return;
                }
            }

            s_allDownedAnnounced = true;
            AllPlayersDowned?.Invoke();
        }

        // --- Le réseau ------------------------------------------------------------------------

        /// <summary>
        /// Dit la barre telle que l'hôte la tient : ce qu'il en reste, son plafond, et si le joueur
        /// est à terre. Un état complet et non une variation — une variation perdue ne se rattrape
        /// jamais, et un joueur resterait debout d'un côté et couché de l'autre.
        ///
        /// Annoncée à chaque changement et non à chaque image : une barre de vie ne bouge que quand
        /// on la frappe, et un flux permanent pour une valeur immobile est précisément ce que ce
        /// canal ne peut pas porter.
        /// </summary>
        private void AnnounceVitals()
        {
            if (NetworkAuthority.IsOffline || !IsSimulated || NetId == 0u)
            {
                return;
            }

            EnsureReady();

            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)PlayerVitalsAspect.Etat);
            writer.WriteQuantized(_health.Current, HealthScale);
            writer.WriteQuantized(_health.Max, HealthScale);
            writer.WriteBool(_isDowned);
            NetMessageRelay.Announce(NetMessageKind.PvJoueur, NetId, writer);
        }

        /// <summary>
        /// Trie ce qui arrive sur le canal des barres de vie. Chaque avatar présent sur la machine
        /// écoute tout et ne retient que ce qui le désigne, comme les créatures.
        /// </summary>
        private void OnVitalsMessage(NetMessage message)
        {
            uint id = NetId;

            if (id == 0u || message.TargetId != id)
            {
                return;
            }

            NetReader reader = message.OpenPayload();

            switch ((PlayerVitalsAspect)reader.ReadByte())
            {
                case PlayerVitalsAspect.Etat:
                    ReceiveState(ref reader);
                    return;

                case PlayerVitalsAspect.DemandeDeReleve:
                    ReceiveReviveRequest(message.AuthorId);
                    return;

                case PlayerVitalsAspect.DemandeDeSoin:
                    ReceiveHealRequest(ref reader);
                    return;
            }
        }

        /// <summary>
        /// Adopte la barre de l'hôte. La réserve est refaite plutôt que corrigée : c'est sa valeur
        /// qui a raison, et un client qui rattraperait l'écart par soustraction accumulerait ses
        /// erreurs jusqu'à tomber pour rien.
        /// </summary>
        private void ReceiveState(ref NetReader reader)
        {
            // L'hôte reçoit ses propres annonces : il vient de les appliquer en les décidant.
            if (IsSimulated)
            {
                return;
            }

            float current = reader.ReadQuantized(HealthScale);
            float max = reader.ReadQuantized(HealthScale);
            bool isDowned = reader.ReadBool();

            if (!reader.IsIntact || max <= 0f)
            {
                return;
            }

            EnsureReady();

            // Relevé avant d'écraser la réserve : c'est en comparant à l'ancienne valeur qu'on sait
            // ici si ce message dit un coup encaissé plutôt qu'une simple remise à niveau.
            float previous = _health.Current;

            _health.Depleted -= OnHealthDepleted;
            _health = new HealthPool(max);
            _health.TakeDamage(max - current);
            _health.Depleted += OnHealthDepleted;

            if (current < previous)
            {
                SoundDirector.Instance?.Play(SoundRoles.CoupEncaisseJoueur, transform.position);
            }

            ApplyDowned(isDowned);
        }

        /// <summary>
        /// Joue la mise à terre ou la relève telle qu'elle est annoncée, sans rien décider : les
        /// deux événements doivent partir ici comme ils partent chez l'hôte, sans quoi ce qui les
        /// écoute — le mouvement qui s'immobilise, l'arme qui se tait, l'affichage — resterait sur
        /// l'état d'avant.
        /// </summary>
        private void ApplyDowned(bool isDowned)
        {
            if (isDowned == _isDowned)
            {
                return;
            }

            _isDowned = isDowned;

            if (isDowned)
            {
                Downed?.Invoke(this);

                // Sans reprononcer l'échec : c'est l'hôte qui le prononce, et son issue redescend
                // par son propre canal. Ce compte ne sert ici qu'à tenir l'affichage d'accord.
                AnnounceIfEveryoneIsDown();
                return;
            }

            s_allDownedAnnounced = false;
            Revived?.Invoke(this);
        }

        /// <summary>
        /// Un coéquipier dit qu'il vient de relever celui-ci. L'hôte vérifie qu'il est bien à
        /// portée avant de le remettre debout : la jauge court chez le demandeur, et rien de ce qui
        /// court chez un client ne fait foi ici. La tolérance est large — la portée de la relève
        /// plus la marge de ce que la réplication de pose peut décaler entre deux machines.
        /// </summary>
        private void ReceiveReviveRequest(int authorId)
        {
            if (!IsSimulated || !_isDowned)
            {
                return;
            }

            PlayerHealth reviver = OwnedBy(authorId);

            if (reviver == null || reviver._isDowned)
            {
                return;
            }

            if (Vector3.Distance(reviver.transform.position, transform.position) > _reviveReachTolerance)
            {
                return;
            }

            Revive();
        }

        private void ReceiveHealRequest(ref NetReader reader)
        {
            float ratio = reader.ReadQuantized(RatioScale);

            if (!IsSimulated || !reader.IsIntact || ratio <= 0f)
            {
                return;
            }

            Heal(Health.Max * Mathf.Clamp01(ratio));
        }

        /// <summary>
        /// L'avatar que ce joueur pilote, parmi ceux présents sur cette machine. Rend null pour un
        /// joueur parti entre sa demande et son arrivée.
        /// </summary>
        private static PlayerHealth OwnedBy(int playerId)
        {
            foreach (PlayerHealth player in s_activePlayers)
            {
                if (player != null && NetworkAuthority.PlayerIdOf(player._object) == playerId)
                {
                    return player;
                }
            }

            return null;
        }
    }
}
