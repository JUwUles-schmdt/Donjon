using System;
using System.Collections.Generic;
using Fusion;
using Fusion.Sockets;
using UnityEngine;

namespace Donjon.Core.Net
{
    /// <summary>
    /// Le canal par lequel tout ce qui se décide chez l'hôte parvient aux autres machines.
    ///
    /// Il tient lieu, à lui seul, d'état répliqué et d'appels distants — les deux mécanismes que
    /// Fusion offre d'ordinaire et qu'aucune assembly de ce jeu n'a le droit d'employer : le tisseur
    /// leur fait écrire des champs internes de <c>NetworkBehaviour</c>, et l'accès échoue à
    /// l'exécution. Les données fiables, elles, sont de l'API publique ordinaire.
    ///
    /// <b>Le groupement est la raison d'être de ce fichier.</b> Ce canal a été conçu pour envoyer
    /// des morceaux de fichier, pas pour de la messagerie à cadence de jeu : chaque envoi porte sa
    /// propre clé, sa propre mise en ordre et son propre accusé. Un envoi par événement — vingt
    /// ennemis touchés dans la même image, vingt envois — l'étrangle en quelques secondes de combat.
    /// Tout ce qui est produit pendant une image est donc accumulé, et part <b>en un seul envoi par
    /// destinataire</b>, dans l'ordre où il a été produit. C'est la différence entre une solution
    /// tenable et une démonstration.
    ///
    /// L'hôte relaie plutôt que chacun ne parle à chacun, parce que c'est la seule topologie que le
    /// mode hôte offre : un client n'a de connexion qu'avec lui. Il en profite pour réécrire l'auteur
    /// de tout message venu d'un client avec son expéditeur réel, et pour ne répéter que les familles
    /// qu'un client a le droit d'annoncer. Le reste de ce qu'un client envoie s'arrête chez l'hôte,
    /// où cela vaut une demande et non une décision.
    /// </summary>
    public static class NetMessageRelay
    {
        /// <summary>
        /// Ce qui marque nos paquets dans le flux de données fiables, écrit dans le premier entier
        /// de la clé. Le canal est partagé avec tout ce que Fusion peut y faire passer, et chacun
        /// doit pouvoir ignorer ce qui ne le concerne pas.
        /// </summary>
        private const int ChannelId = 0x444A4E54;

        /// <summary>
        /// La taille d'un envoi groupé, tenue sous ce qu'un datagramme porte sans être découpé : un
        /// paquet fragmenté n'arrive qu'une fois son dernier morceau reçu, ce qui rendrait le canal
        /// d'autant plus lent qu'on lui parle plus.
        /// </summary>
        private const int PacketByteCount = 1200;

        /// <summary>
        /// Le tampon où se compose le message en cours d'écriture. Un seul, réemployé : un message
        /// est écrit puis remis au canal dans la foulée, jamais gardé.
        /// </summary>
        private static readonly byte[] s_scratch = new byte[NetMessage.MaxPayloadByteCount];

        /// <summary>Un tampon d'accumulation par destinataire, vidé à la fin de chaque image.</summary>
        private static readonly List<Outbox> s_outboxes = new List<Outbox>();

        /// <summary>
        /// Les abonnés, rangés par genre : chaque famille de jeu n'entend que ses propres messages.
        /// Indexé sur l'octet du genre plutôt que sur un dictionnaire — la distribution a lieu des
        /// dizaines de fois par image, et un octet est déjà un index.
        /// </summary>
        private static readonly Action<NetMessage>[] s_listeners = new Action<NetMessage>[256];

        private static readonly bool[] s_knownKinds = BuildKnownKinds();

        /// <summary>Les genres déjà signalés comme inconnus, pour ne le dire qu'une fois chacun.</summary>
        private static readonly HashSet<byte> s_reportedKinds = new HashSet<byte>();

        /// <summary>
        /// Numéro d'ordre glissé dans la clé, pour que deux envois rapprochés soient deux paquets
        /// distincts plutôt que deux morceaux d'un même flux qui se recouvriraient.
        /// </summary>
        private static int s_sequence;

        /// <summary>
        /// Prend la plume pour un nouveau message. Le tampon est partagé : ce qui est écrit ici doit
        /// être remis au canal avant d'en commencer un autre.
        /// </summary>
        public static NetWriter Compose()
        {
            return new NetWriter(s_scratch);
        }

        /// <summary>
        /// S'abonne à une famille de messages. À défaire dans le <c>OnDisable</c> correspondant :
        /// ces abonnements survivent aux changements de scène, et un composant détruit qui écoute
        /// encore fait lever une exception au premier message reçu.
        /// </summary>
        public static void Listen(NetMessageKind kind, Action<NetMessage> handler)
        {
            s_listeners[(byte)kind] += handler;
        }

        public static void Forget(NetMessageKind kind, Action<NetMessage> handler)
        {
            s_listeners[(byte)kind] -= handler;
        }

        /// <summary>
        /// Annonce quelque chose à toute la table.
        ///
        /// Chez l'hôte, le message est aussi remis aux abonnés d'ici : ce qu'il annonce, il doit le
        /// voir sans passer par le réseau, et cela laisse un seul chemin d'application au lieu d'un
        /// chez celui qui décide et d'un chez ceux qui suivent. À charge pour un abonné qui vient
        /// lui-même de décider de ne pas s'appliquer sa propre annonce deux fois.
        ///
        /// Hors ligne, rien ne part et rien n'est remis : le solo garde exactement le chemin qu'il
        /// avait avant ce chantier, ce qui est la seule façon de garantir qu'il n'a pas changé.
        /// </summary>
        public static void Announce(NetMessageKind kind, uint targetId, in NetWriter payload)
        {
            NetworkRunner runner = NetworkAuthority.Runner;

            if (runner == null || !TryPack(kind, targetId, payload, out NetMessage message))
            {
                return;
            }

            if (!runner.IsServer)
            {
                // Un client annonce à l'hôte, qui décidera de répéter ou non. Rien n'est remis
                // localement : ce qu'il annonce, il vient de le jouer chez lui. L'auteur qu'il
                // inscrit n'engage personne — l'hôte le réécrira avec l'expéditeur du paquet.
                Enqueue(runner, ToServerOutbox(), message.SignedBy(runner.LocalPlayer.PlayerId));
                return;
            }

            // L'hôte signe de son identifiant de joueur, et non de la sentinelle.
            //
            // Il est un joueur autant qu'un serveur, et ce que ses avatars annoncent — un coup, une
            // arme qu'on vient d'équiper, un pseudo — est le fait du joueur, pas de l'autorité. Signé
            // « hôte », l'auteur ne désignait personne : chez un client, Mirrors comparait cet
            // identifiant à celui du propriétaire de l'avatar et ne trouvait jamais d'accord, si
            // bien qu'aucun geste de l'hôte n'était rejoué, et que son nom s'inscrivait sous un
            // identifiant que la composition ne portait pas.
            //
            // Rien ne lit la sentinelle pour en déduire quoi que ce soit : elle ne servait qu'à
            // dire « ça vient d'en haut », ce que le destinataire sait déjà par ailleurs.
            message = message.SignedBy(runner.LocalPlayer.PlayerId);
            Broadcast(runner, message, PlayerRef.None);
            Deliver(message);
        }

        /// <summary>
        /// Adresse un message à un seul joueur. C'est par là que l'hôte répond à qui l'a interrogé —
        /// un refus d'achat, la graine remise à celui qui vient d'arriver — sans en informer la
        /// table entière.
        /// </summary>
        public static void SendTo(PlayerRef player, NetMessageKind kind, uint targetId, in NetWriter payload)
        {
            NetworkRunner runner = NetworkAuthority.Runner;

            if (runner == null || !TryPack(kind, targetId, payload, out NetMessage message))
            {
                return;
            }

            message = message.SignedBy(runner.IsServer ? NetMessage.HostAuthor : runner.LocalPlayer.PlayerId);

            if (player == runner.LocalPlayer)
            {
                Deliver(message);
                return;
            }

            Enqueue(runner, OutboxFor(player), message);
        }

        /// <summary>
        /// Demande quelque chose à l'hôte : acheter, relever un coéquipier, prendre la barre. Ne
        /// remonte qu'à lui et n'est jamais répété, parce qu'une demande n'est pas une nouvelle —
        /// c'est lui qui décidera, et son verdict repartira par <see cref="Announce"/>.
        ///
        /// Chez l'hôte lui-même, la demande est remise sur place : il est son propre demandeur, et
        /// la même règle l'arbitre.
        /// </summary>
        public static void Request(NetMessageKind kind, uint targetId, in NetWriter payload)
        {
            NetworkRunner runner = NetworkAuthority.Runner;

            if (runner == null || !TryPack(kind, targetId, payload, out NetMessage message))
            {
                return;
            }

            message = message.SignedBy(runner.LocalPlayer.PlayerId);

            if (runner.IsServer)
            {
                Deliver(message);
                return;
            }

            Enqueue(runner, ToServerOutbox(), message);
        }

        /// <summary>
        /// Vide les tampons : un envoi par destinataire, et l'image est close. Appelée par le
        /// lanceur en fin d'image, seul objet du jeu à voir passer le cycle du simulateur.
        /// </summary>
        public static void Flush()
        {
            NetworkRunner runner = NetworkAuthority.Runner;

            for (int i = 0; i < s_outboxes.Count; i++)
            {
                Send(runner, s_outboxes[i]);
            }
        }

        /// <summary>
        /// Un paquet arrive. Il en sort autant de messages qu'il en portait, lus dans l'ordre où ils
        /// ont été produits ; un paquet abîmé ne fait perdre que sa fin.
        ///
        /// Appelée depuis <see cref="NetworkLauncher"/>, seul endroit du jeu qui voie les rappels du
        /// simulateur.
        /// </summary>
        public static void Dispatch(NetworkRunner runner, PlayerRef from, ReliableKey key, ArraySegment<byte> data)
        {
            key.GetInts(out int channel, out int _, out int _, out int _);

            if (channel != ChannelId)
            {
                return;
            }

            bool isHost = runner != null && runner.IsServer;
            NetReader reader = new NetReader(data);

            while (NetMessage.TryRead(ref reader, out NetMessage message))
            {
                if (isHost)
                {
                    // L'auteur est celui qui a envoyé, et non celui que le message déclare. C'est la
                    // seule ligne qui empêche un client de signer une annonce du nom d'un autre.
                    message = message.SignedBy(from.PlayerId);

                    if (IsRelayable(message.Kind))
                    {
                        Broadcast(runner, message, from);
                    }
                }

                Deliver(message);
            }
        }

        /// <summary>
        /// Les familles qu'un client a le droit de faire répéter par l'hôte.
        ///
        /// Un geste est un affichage : il ne blesse personne, ne crédite personne et ne conclut
        /// rien. Un pseudo est de la même eau, et c'est même le seul contenu du jeu dont la machine
        /// d'un client soit l'unique source — l'hôte ne peut pas le décider à sa place, faute de le
        /// connaître. Le laisser passer ne lui donne aucun pouvoir qu'il n'ait déjà : l'auteur du
        /// message a été réécrit avec l'expéditeur réel du paquet juste au-dessus, si bien qu'il ne
        /// peut nommer que lui-même.
        ///
        /// Tout le reste — des points de vie, un solde, une issue de niveau — appartient à l'hôte,
        /// et ce qu'un client en dirait s'arrête chez lui, où cela vaut au mieux une demande. Le tri
        /// est fait ici plutôt que dans chaque abonné : une garde oubliée à un seul endroit
        /// suffirait à rouvrir la porte.
        /// </summary>
        private static bool IsRelayable(NetMessageKind kind)
        {
            return kind == NetMessageKind.GesteAvatar || kind == NetMessageKind.Roster;
        }

        private static bool TryPack(NetMessageKind kind, uint targetId, in NetWriter payload, out NetMessage message)
        {
            message = default;

            if (payload.HasOverflowed || payload.Buffer == null)
            {
                Debug.LogError($"{nameof(NetMessageRelay)} : message {kind} trop long pour un paquet, abandonné.");
                return false;
            }

            message = new NetMessage(
                kind,
                NetMessage.HostAuthor,
                targetId,
                new ArraySegment<byte>(payload.Buffer, 0, payload.Position));
            return true;
        }

        private static void Broadcast(NetworkRunner runner, NetMessage message, PlayerRef except)
        {
            foreach (PlayerRef player in runner.ActivePlayers)
            {
                if (player == runner.LocalPlayer || player == except)
                {
                    continue;
                }

                Enqueue(runner, OutboxFor(player), message);
            }
        }

        /// <summary>
        /// Pose un message à la suite de ceux qui attendent. Un pas assez chargé pour déborder le
        /// tampon part en deux envois plutôt qu'en un : c'est le seul cas où la promesse d'un envoi
        /// unique cède, et elle cède du bon côté — rien n'est perdu, et l'ordre est gardé.
        /// </summary>
        private static void Enqueue(NetworkRunner runner, Outbox outbox, NetMessage message)
        {
            if (NetMessage.HeaderByteCount + message.Payload.Count > PacketByteCount)
            {
                return;
            }

            if (outbox.Length + NetMessage.HeaderByteCount + message.Payload.Count > PacketByteCount)
            {
                Send(runner, outbox);
            }

            NetWriter writer = new NetWriter(outbox.Buffer, outbox.Length);
            message.Write(ref writer);
            outbox.Length = writer.Position;
        }

        private static void Send(NetworkRunner runner, Outbox outbox)
        {
            if (outbox.Length <= 0)
            {
                return;
            }

            if (runner == null || !runner.IsRunning)
            {
                outbox.Length = 0;
                return;
            }

            // Le canal réclame un tableau à lui : une copie à la taille exacte par destinataire et
            // par image, et non par message — ce que le groupement achète.
            byte[] packet = new byte[outbox.Length];
            Array.Copy(outbox.Buffer, packet, outbox.Length);
            outbox.Length = 0;

            ReliableKey key = ReliableKey.FromInts(ChannelId, s_sequence++, 0, 0);

            if (outbox.ToServer)
            {
                runner.SendReliableDataToServer(key, packet);
                return;
            }

            runner.SendReliableDataToPlayer(outbox.Player, key, packet);
        }

        /// <summary>
        /// Remet un message à sa famille. Un genre qu'on ne connaît pas est signalé une fois et une
        /// seule : c'est le symptôme d'une machine qui ne joue pas la même version du jeu, et le
        /// répéter à chaque image noierait le journal sous le message qui explique la panne.
        /// </summary>
        private static void Deliver(NetMessage message)
        {
            byte kind = (byte)message.Kind;

            if (!s_knownKinds[kind])
            {
                if (s_reportedKinds.Add(kind))
                {
                    Debug.LogWarning($"{nameof(NetMessageRelay)} : genre de message inconnu ({kind}) — les machines de cette partie ne jouent pas la même version.");
                }

                return;
            }

            s_listeners[kind]?.Invoke(message);
        }

        private static Outbox OutboxFor(PlayerRef player)
        {
            for (int i = 0; i < s_outboxes.Count; i++)
            {
                if (!s_outboxes[i].ToServer && s_outboxes[i].Player == player)
                {
                    return s_outboxes[i];
                }
            }

            Outbox outbox = new Outbox { Player = player };
            s_outboxes.Add(outbox);
            return outbox;
        }

        private static Outbox ToServerOutbox()
        {
            for (int i = 0; i < s_outboxes.Count; i++)
            {
                if (s_outboxes[i].ToServer)
                {
                    return s_outboxes[i];
                }
            }

            Outbox outbox = new Outbox { ToServer = true };
            s_outboxes.Add(outbox);
            return outbox;
        }

        private static bool[] BuildKnownKinds()
        {
            bool[] known = new bool[256];

            foreach (NetMessageKind kind in Enum.GetValues(typeof(NetMessageKind)))
            {
                known[(byte)kind] = true;
            }

            return known;
        }

        /// <summary>Ce qui attend de partir vers une machine donnée.</summary>
        private sealed class Outbox
        {
            public readonly byte[] Buffer = new byte[PacketByteCount];

            public PlayerRef Player;

            /// <summary>Vrai pour le tampon qui remonte vers l'hôte, qui n'a pas d'identifiant.</summary>
            public bool ToServer;

            public int Length;
        }
    }
}
