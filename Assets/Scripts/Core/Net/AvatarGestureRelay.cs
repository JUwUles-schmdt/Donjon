using System;
using Fusion;

namespace Donjon.Core.Net
{
    /// <summary>
    /// Le chemin par lequel les gestes des joueurs arrivent chez les autres : chacun annonce ce
    /// qu'il vient de faire, l'hôte le répète à toute la table.
    ///
    /// Ce relais a été le prototype du canal, à l'époque où il était seul à parler ; il en est
    /// aujourd'hui le premier client, et n'est plus qu'une famille de messages parmi d'autres. Ce
    /// qu'il gardait en propre — le marquage du flux, le relais par l'hôte, la réécriture de
    /// l'auteur, le groupement — a été versé dans <see cref="NetMessageRelay"/>, où le reste du jeu
    /// en profite. Deux mécanismes de messagerie qui cohabitent finissent par diverger.
    ///
    /// Ce qui voyage ici reste un affichage, jamais une conséquence : un coup annoncé ne blesse
    /// personne à l'arrivée. Les dégâts sont prononcés là où ils le sont, et un geste manqué ne
    /// coûte qu'un mouvement qu'on n'aura pas vu.
    /// </summary>
    public static class AvatarGestureRelay
    {
        /// <summary>
        /// Émis quand le geste d'un joueur arrive, avec son identifiant. Les avatars présents s'y
        /// abonnent et ne retiennent que ce qui les concerne : c'est plus court que de tenir ici un
        /// annuaire des avatars, qui se viderait à chaque changement de scène.
        /// </summary>
        public static event Action<int, AvatarGesture> Received;

        /// <summary>
        /// L'abonnement au canal est posé ici, dans l'initialiseur de type.
        ///
        /// Il n'y a pas d'objet à qui confier ce branchement : ce relais est sans état et sans
        /// scène. Le placer là garantit malgré tout qu'il a lieu avant tout usage — on n'atteint ni
        /// <see cref="Announce"/> ni <see cref="Received"/> sans toucher la classe, et la toucher
        /// suffit à déclencher son initialiseur.
        /// </summary>
        static AvatarGestureRelay()
        {
            NetMessageRelay.Listen(NetMessageKind.GesteAvatar, OnMessage);
        }

        /// <summary>
        /// Annonce aux autres machines le geste que cet avatar vient de jouer. Ne fait rien hors
        /// ligne, ni sur la copie d'un avatar qu'on ne pilote pas : n'annonce que celui qui agit,
        /// sans quoi les quatre machines répéteraient le même coup quatre fois.
        /// </summary>
        public static void Announce(NetworkObject avatar, AvatarGesture gesture)
        {
            if (NetworkAuthority.IsOffline || !NetworkAuthority.Owns(avatar))
            {
                return;
            }

            NetWriter writer = NetMessageRelay.Compose();
            gesture.Write(ref writer);

            // L'avatar n'est pas la cible du message mais son sujet, et le canal sait déjà le
            // désigner par l'auteur qu'il inscrit devant : c'est le joueur qui joue le geste, pas
            // l'objet qui le reçoit.
            NetMessageRelay.Announce(NetMessageKind.GesteAvatar, 0u, writer);
        }

        private static void OnMessage(NetMessage message)
        {
            if (AvatarGesture.TryRead(message.Payload, out AvatarGesture gesture))
            {
                Received?.Invoke(message.AuthorId, gesture);
            }
        }
    }
}
