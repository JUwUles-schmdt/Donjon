using System;
using Fusion;
using Fusion.Sockets;

namespace Donjon.Core.Net
{
    /// <summary>
    /// Le chemin par lequel les gestes des joueurs arrivent chez les autres : chacun annonce ce
    /// qu'il vient de faire, l'hôte le répète à toute la table.
    ///
    /// Le canal employé est celui des données fiables du simulateur, et non un appel distant ni de
    /// l'état répliqué. Ce n'est pas un choix d'esthétique : les deux mécanismes habituels de
    /// Fusion — <c>[Networked]</c> et <c>[Rpc]</c> — sont tissés dans le code compilé et y écrivent
    /// des accès aux champs internes de <c>NetworkBehaviour</c>, que notre assembly n'a pas le
    /// droit de toucher (voir le même constat dans <see cref="Gameplay.Player.PlayerMovement"/>).
    /// Les données fiables, elles, sont de l'API publique ordinaire : elles marchent depuis
    /// n'importe où, sans rien demander au tisseur.
    ///
    /// L'hôte relaie plutôt que chacun ne parle à chacun, parce que c'est la seule topologie que
    /// le mode hôte offre : un client n'a de connexion qu'avec lui. Il en profite pour réécrire
    /// l'auteur du message avec l'expéditeur réel, si bien que personne ne peut faire jouer un
    /// geste au personnage d'un autre.
    ///
    /// Ce qui voyage ici est un affichage, jamais une conséquence : un coup annoncé ne blesse
    /// personne à l'arrivée. Les dégâts restent simulés là où ils l'étaient, et un message perdu
    /// ne coûte qu'un geste qu'on n'aura pas vu.
    /// </summary>
    public static class AvatarGestureRelay
    {
        /// <summary>
        /// Ce qui marque nos messages dans le flux de données fiables. Écrit dans le premier entier
        /// de la clé, et vérifié à l'arrivée : le canal est partagé avec tout ce que le jeu pourra
        /// vouloir s'envoyer un jour, et chacun doit pouvoir ignorer ce qui ne le concerne pas.
        /// </summary>
        private const int ChannelId = 0x47455354;

        /// <summary>
        /// Numéro d'ordre glissé dans la clé, pour que deux gestes rapprochés soient deux envois
        /// distincts plutôt que deux morceaux d'un même flux qui se recouvriraient.
        /// </summary>
        private static int s_sequence;

        /// <summary>
        /// Émis quand le geste d'un autre joueur arrive, avec son identifiant. Les avatars présents
        /// s'y abonnent et ne retiennent que ce qui les concerne : c'est plus court que de tenir
        /// ici un annuaire des avatars, qui se viderait à chaque changement de scène.
        /// </summary>
        public static event Action<int, AvatarGesture> Received;

        /// <summary>
        /// Annonce aux autres machines le geste que cet avatar vient de jouer. Ne fait rien hors
        /// ligne, ni sur la copie d'un avatar qu'on ne pilote pas : n'annonce que celui qui agit,
        /// sans quoi les quatre machines répéteraient le même coup quatre fois.
        /// </summary>
        public static void Announce(NetworkObject avatar, AvatarGesture gesture)
        {
            if (!IsOwnAvatar(avatar))
            {
                return;
            }

            NetworkRunner runner = avatar.Runner;

            if (runner == null || !runner.IsRunning)
            {
                return;
            }

            byte[] payload = gesture.ToBytes(avatar.InputAuthority.PlayerId);

            if (runner.IsServer)
            {
                Broadcast(runner, payload, PlayerRef.None);
                return;
            }

            runner.SendReliableDataToServer(NextKey(), payload);
        }

        /// <summary>
        /// Vrai quand cet avatar est né du réseau et que c'est cette machine qui le pilote. C'est
        /// la question que se pose celui qui annonce.
        /// </summary>
        public static bool IsOwnAvatar(NetworkObject avatar)
        {
            return avatar != null && avatar.IsValid && avatar.HasInputAuthority;
        }

        /// <summary>
        /// Vrai quand un geste reçu revient à cet avatar-ci. Le sien est exclu : il a déjà été
        /// joué au moment où le joueur l'a demandé, sans attendre le tour du réseau.
        /// </summary>
        public static bool IsGestureOf(NetworkObject avatar, int playerId)
        {
            return avatar != null
                   && avatar.IsValid
                   && !avatar.HasInputAuthority
                   && avatar.InputAuthority.PlayerId == playerId;
        }

        /// <summary>
        /// Prend en charge un message reçu : le relaie s'il faut, puis le remet à qui de droit.
        /// Appelée depuis <see cref="NetworkLauncher"/>, seul endroit du jeu qui voie passer les
        /// rappels du simulateur.
        /// </summary>
        public static void Dispatch(NetworkRunner runner, PlayerRef from, ReliableKey key, ArraySegment<byte> data)
        {
            key.GetInts(out int channel, out int _, out int _, out int _);

            if (channel != ChannelId)
            {
                return;
            }

            if (!AvatarGesture.TryRead(data, out int playerId, out AvatarGesture gesture))
            {
                return;
            }

            if (runner != null && runner.IsServer)
            {
                // L'auteur est celui qui a envoyé, et non celui que le message déclare : c'est la
                // seule ligne qui empêche un client de faire frapper l'avatar de son voisin.
                playerId = from.PlayerId;
                Broadcast(runner, gesture.ToBytes(playerId), from);
            }

            Received?.Invoke(playerId, gesture);
        }

        /// <summary>
        /// Envoie à tous les joueurs sauf soi-même et, chez l'hôte qui relaie, sauf celui qui a
        /// parlé : il a déjà joué son geste chez lui au moment où il l'a fait.
        /// </summary>
        private static void Broadcast(NetworkRunner runner, byte[] payload, PlayerRef except)
        {
            foreach (PlayerRef player in runner.ActivePlayers)
            {
                if (player == runner.LocalPlayer || player == except)
                {
                    continue;
                }

                runner.SendReliableDataToPlayer(player, NextKey(), payload);
            }
        }

        private static ReliableKey NextKey()
        {
            return ReliableKey.FromInts(ChannelId, s_sequence++, 0, 0);
        }
    }
}
