using System;
using System.Collections.Generic;
using Donjon.Core.Economy;
using Fusion;

namespace Donjon.Core.Net
{
    /// <summary>
    /// Ce qui met les deux machines d'accord sur l'argent : la cagnotte et les paliers de l'hôte
    /// descendent vers les autres, les envies d'achat des autres remontent vers lui.
    ///
    /// L'économie est commune à l'équipe — une seule bourse, des paliers acquis pour tous — et elle
    /// ne peut donc pas se tenir en double. <see cref="ProgressionState"/> refuse déjà tout gain et
    /// tout achat à qui n'héberge pas ; ce qui manquait était le chemin inverse, sans quoi la
    /// cagnotte d'un client restait à zéro pour la partie entière et le shop lui refusait tout.
    ///
    /// Ce qui descend est un <b>état complet</b> et non une variation : quatre octets de solde et
    /// trois par piste, dits à chaque changement. Une variation perdue se rattrape au message
    /// suivant ; une variation appliquée deux fois ne se rattrape jamais, et c'est de l'argent
    /// inventé.
    ///
    /// Ce qui remonte est une <b>demande</b>, jamais une décision : le canal ne répète pas cette
    /// famille, et un achat annoncé par un client s'arrête donc chez l'hôte, où il vaut ce que vaut
    /// une envie. C'est lui qui débite, et l'état qu'il redit ensuite est la seule preuve d'achat.
    /// </summary>
    public sealed class ProgressionRelay : IDisposable
    {
        private readonly ProgressionState _progression;
        private readonly UpgradeCatalog _catalog;

        /// <summary>
        /// Ce qu'un état en cours de lecture a déjà livré, retenu le temps de savoir s'il est
        /// arrivé entier. Deux listes gardées d'un message sur l'autre plutôt qu'un tableau neuf :
        /// l'état repart à chaque gain et à chaque achat, et il n'a aucune raison de faire
        /// travailler le ramasse-miettes.
        /// </summary>
        private readonly List<UpgradeKey> _pendingKeys = new List<UpgradeKey>();

        private readonly List<int> _pendingTiers = new List<int>();

        public ProgressionRelay(ProgressionState progression, UpgradeCatalog catalog)
        {
            _progression = progression;
            _catalog = catalog;

            if (_progression == null)
            {
                return;
            }

            NetMessageRelay.Listen(NetMessageKind.Economie, OnMessage);

            // L'hôte redit son état à chaque fois qu'il change, et à ces deux moments seulement :
            // ce sont exactement les deux qui font bouger la cagnotte ou un palier.
            _progression.UpgradePurchased += OnUpgradePurchased;
            _progression.RewardGranted += OnRewardGranted;
        }

        /// <summary>Émis chez un client quand l'état de l'hôte vient d'être adopté.</summary>
        public event Action StateAdopted;

        /// <summary>Émis chez le demandeur quand l'hôte refuse son achat, avec la piste et la raison.</summary>
        public event Action<UpgradeKey, PurchaseRefusal> PurchaseRefused;

        public void Dispose()
        {
            if (_progression == null)
            {
                return;
            }

            NetMessageRelay.Forget(NetMessageKind.Economie, OnMessage);
            _progression.UpgradePurchased -= OnUpgradePurchased;
            _progression.RewardGranted -= OnRewardGranted;
        }

        /// <summary>
        /// Dit l'état à un seul joueur — celui qui vient d'arriver. Sans cela il jouerait avec la
        /// cagnotte de sa dernière partie solo jusqu'au premier niveau réussi.
        /// </summary>
        public void AnnounceStateTo(PlayerRef player)
        {
            Announce(player);
        }

        /// <summary>
        /// Demande à l'hôte le palier suivant d'une piste. Rien n'est débité ici : le shop attend
        /// l'état que l'hôte redira, ou son refus.
        /// </summary>
        public void RequestPurchase(UpgradeKey key)
        {
            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)EconomyAspect.Demande);
            WriteKey(ref writer, key);
            NetMessageRelay.Request(NetMessageKind.Economie, 0u, writer);
        }

        private void OnUpgradePurchased(UpgradeKey key) => Announce(PlayerRef.None);

        private void OnRewardGranted(int amount) => Announce(PlayerRef.None);

        /// <summary>
        /// Écrit l'état complet : la cagnotte, puis un palier par piste du catalogue. Les pistes
        /// sont nommées par leur clé et non par leur rang dans le catalogue — deux montages dont les
        /// pistes ne sont pas rangées pareil s'accorderaient sinon sur des paliers échangés.
        /// </summary>
        private void Announce(PlayerRef player)
        {
            if (_progression == null || !_progression.HasHostAuthority)
            {
                return;
            }

            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)EconomyAspect.Etat);
            writer.WriteInt(_progression.Wallet.Balance);
            writer.WriteByte((byte)TrackCount());

            if (_catalog != null)
            {
                foreach (UpgradeTrack track in _catalog.Tracks)
                {
                    if (track == null)
                    {
                        continue;
                    }

                    WriteKey(ref writer, track.Key);
                    writer.WriteByte((byte)_progression.Upgrades.GetTier(track.Key));
                }
            }

            if (player == PlayerRef.None)
            {
                NetMessageRelay.Announce(NetMessageKind.Economie, 0u, writer);
                return;
            }

            NetMessageRelay.SendTo(player, NetMessageKind.Economie, 0u, writer);
        }

        private int TrackCount()
        {
            int count = 0;

            if (_catalog == null)
            {
                return count;
            }

            foreach (UpgradeTrack track in _catalog.Tracks)
            {
                if (track != null)
                {
                    count++;
                }
            }

            return count;
        }

        private void OnMessage(NetMessage message)
        {
            NetReader reader = message.OpenPayload();

            switch ((EconomyAspect)reader.ReadByte())
            {
                case EconomyAspect.Etat:
                    ReceiveState(ref reader);
                    return;

                case EconomyAspect.Demande:
                    ReceiveRequest(ref reader, message.AuthorId);
                    return;

                case EconomyAspect.Refus:
                    ReceiveRefusal(ref reader);
                    return;
            }
        }

        private void ReceiveState(ref NetReader reader)
        {
            // L'hôte est la source de cet état : se l'appliquer serait au mieux sans effet, au pire
            // écraser un achat que le message précède.
            if (_progression.HasHostAuthority)
            {
                return;
            }

            int balance = reader.ReadInt();
            int count = reader.ReadByte();

            // Rien n'est appliqué avant d'avoir tout relu : un message tronqué laisserait sinon la
            // moitié des paliers de l'hôte et la moitié des siens, état qu'aucune machine ne tient.
            _pendingKeys.Clear();
            _pendingTiers.Clear();

            for (int i = 0; i < count; i++)
            {
                bool known = TryReadKey(ref reader, out UpgradeKey key);
                int tier = reader.ReadByte();

                if (known)
                {
                    _pendingKeys.Add(key);
                    _pendingTiers.Add(tier);
                }
            }

            if (!reader.IsIntact)
            {
                return;
            }

            _progression.AdoptHostBalance(balance);

            for (int i = 0; i < _pendingKeys.Count; i++)
            {
                _progression.AdoptHostTier(_pendingKeys[i], _pendingTiers[i]);
            }

            StateAdopted?.Invoke();
        }

        private void ReceiveRequest(ref NetReader reader, int authorId)
        {
            // Une demande n'a de sens que chez qui décide. Le canal ne la répète à personne, si bien
            // qu'elle ne devrait arriver que chez l'hôte ; la garde est là pour que ce soit vrai par
            // construction et non par confiance en ce que le canal fait des familles de messages.
            if (!_progression.HasHostAuthority)
            {
                return;
            }

            bool known = TryReadKey(ref reader, out UpgradeKey key);

            if (!reader.IsIntact)
            {
                return;
            }

            PurchaseRefusal refusal = PurchaseRefusal.PisteInconnue;

            if (known && _progression.TryPurchaseNextTier(key, out refusal))
            {
                // L'achat abouti se dit tout seul : le palier acquis fait partir un nouvel état.
                return;
            }

            Refuse(authorId, key, refusal);
        }

        /// <summary>
        /// Répond son refus au seul demandeur. Les autres n'ont pas à savoir qu'un coéquipier a
        /// voulu quelque chose qu'il n'avait pas les moyens de s'offrir.
        /// </summary>
        private void Refuse(int authorId, UpgradeKey key, PurchaseRefusal refusal)
        {
            PlayerRef author = NetworkAuthority.PlayerWithId(authorId);

            if (author == PlayerRef.None)
            {
                return;
            }

            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)EconomyAspect.Refus);
            WriteKey(ref writer, key);
            writer.WriteByte((byte)refusal);
            NetMessageRelay.SendTo(author, NetMessageKind.Economie, 0u, writer);
        }

        private void ReceiveRefusal(ref NetReader reader)
        {
            TryReadKey(ref reader, out UpgradeKey key);
            byte refusal = reader.ReadByte();

            if (!reader.IsIntact || !Enum.IsDefined(typeof(PurchaseRefusal), refusal))
            {
                return;
            }

            PurchaseRefused?.Invoke(key, (PurchaseRefusal)refusal);
        }

        /// <summary>
        /// Une piste tient en deux octets : est-ce l'armure, et sinon quel type d'arme. La clé
        /// voyage ainsi plutôt qu'en toutes lettres — son identifiant textuel sert la sauvegarde,
        /// qui n'a pas de paquet à remplir.
        /// </summary>
        private static void WriteKey(ref NetWriter writer, UpgradeKey key)
        {
            writer.WriteBool(key.IsArmor);
            writer.WriteByte((byte)key.WeaponType);
        }

        /// <summary>
        /// Relit une piste. Rend faux pour un type d'arme que cette version du jeu ne connaît pas :
        /// la lecture reste alignée — les deux octets ont bien été consommés — mais la clé ne
        /// désigne rien, et l'appelant la laisse de côté au lieu d'improviser une piste.
        /// </summary>
        private static bool TryReadKey(ref NetReader reader, out UpgradeKey key)
        {
            bool isArmor = reader.ReadBool();
            byte weapon = reader.ReadByte();

            if (isArmor)
            {
                key = UpgradeKey.Armor;
                return true;
            }

            if (!Enum.IsDefined(typeof(WeaponType), (int)weapon))
            {
                key = default;
                return false;
            }

            key = UpgradeKey.ForWeapon((WeaponType)weapon);
            return true;
        }
    }
}
