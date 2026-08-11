using Fusion;

namespace Donjon.Core.Net
{
    /// <summary>
    /// La seule maison de la question « qui décide de cet objet ? ».
    ///
    /// Elle se posait jusqu'ici de trois façons — <c>IsLocalPlayer</c> sur l'avatar,
    /// <c>HasHostAuthority</c> sur la session, <c>IsConnected</c> sur le lanceur — et se répondait
    /// différemment selon l'endroit. Trois réponses pour une question, c'est trois occasions qu'un
    /// niveau simule chez un client ce que l'hôte simule déjà de son côté, et que les deux joueurs
    /// voient deux parties.
    ///
    /// Tout <c>Gameplay/</c> passe donc par ici, et par rien d'autre. Le prix à payer est que ces
    /// réponses sont lues à chaque image sur du code chaud ; elles ne coûtent qu'un champ et une
    /// comparaison, et le simulateur est de toute façon interrogé plus souvent que cela.
    ///
    /// La règle qui compte, et qui explique tous les <c>true</c> de ce fichier : <b>hors ligne, tout
    /// le monde décide de tout</b>. C'est ce qui garde une scène de niveau ouverte seule dans
    /// l'éditeur entièrement jouable, sans amorce, sans session et sans réseau — critère de recette
    /// du projet, pas confort d'auteur.
    /// </summary>
    public static class NetworkAuthority
    {
        /// <summary>
        /// Le simulateur en marche, ou null. Passe par le lanceur, seul objet du jeu qui en tienne
        /// un : le chercher dans la scène le retrouverait aussi pendant sa mise à mort, quand il ne
        /// répond déjà plus.
        /// </summary>
        public static NetworkRunner Runner
        {
            get
            {
                NetworkRunner runner = NetworkLauncher.Instance != null ? NetworkLauncher.Instance.Runner : null;
                return runner != null && runner.IsRunning ? runner : null;
            }
        }

        /// <summary>
        /// Vrai quand aucune partie en ligne ne tourne : solo, montage, scène ouverte à la main.
        /// C'est le régime par défaut, et celui dont ce chantier ne doit rien changer.
        /// </summary>
        public static bool IsOffline => Runner == null;

        /// <summary>
        /// Vrai quand cette machine héberge, et donc décide de tout ce qui est commun. Vrai aussi
        /// hors ligne : le joueur seul est son propre hôte, et le code qui n'agit que « chez
        /// l'hôte » doit continuer d'agir chez lui.
        /// </summary>
        public static bool IsHost
        {
            get
            {
                NetworkRunner runner = Runner;
                return runner == null || runner.IsServer;
            }
        }

        /// <summary>
        /// Vrai quand c'est ici que cet objet est simulé — que c'est ici qu'on décide de ses points
        /// de vie, de ses déplacements et de sa mort.
        ///
        /// Un objet sans identité réseau rend vrai, y compris en pleine partie. Ce n'est pas un trou
        /// dans l'autorité mais l'état transitoire de ce chantier : tant qu'un ennemi n'est pas passé
        /// par la fabrique de prefabs, il vit sur chaque machine comme avant, et le convertir change
        /// son régime sans qu'aucun appelant n'ait à être repris.
        /// </summary>
        public static bool Simulates(NetworkObject networkObject)
        {
            if (IsOffline || networkObject == null || !networkObject.IsValid)
            {
                return true;
            }

            return networkObject.HasStateAuthority;
        }

        /// <summary>
        /// Vrai quand le joueur assis devant cette machine est celui qui pilote cet objet. C'est la
        /// question de celui qui agit — annoncer un geste, dépenser une trouvaille — par opposition
        /// à <see cref="Simulates"/>, qui est celle de qui en subit les conséquences.
        /// </summary>
        public static bool Owns(NetworkObject networkObject)
        {
            if (IsOffline || networkObject == null || !networkObject.IsValid)
            {
                return true;
            }

            return networkObject.HasInputAuthority;
        }

        /// <summary>
        /// Vrai quand cet objet est, sur cette machine, la copie de ce qu'un autre joueur pilote de
        /// chez lui.
        ///
        /// C'est ce qui trie les annonces reçues : un message porte l'identifiant de son auteur, et
        /// chaque avatar présent ne retient que ce qui le concerne. Le sien est exclu — il a joué son
        /// geste au moment où le joueur l'a demandé, sans attendre le tour du réseau — et hors ligne
        /// personne ne reflète personne.
        /// </summary>
        public static bool Mirrors(NetworkObject networkObject, int playerId)
        {
            if (IsOffline || networkObject == null || !networkObject.IsValid)
            {
                return false;
            }

            return !networkObject.HasInputAuthority && networkObject.InputAuthority.PlayerId == playerId;
        }

        /// <summary>
        /// Retrouve, parmi les joueurs de la partie, celui qui porte cet identifiant.
        ///
        /// Un message porte l'identifiant de son auteur, et répondre à l'auteur demande le joueur
        /// lui-même. Le chercher plutôt que de reconstruire la valeur : l'encodage d'un
        /// <see cref="PlayerRef"/> n'est pas celui de son identifiant, et une conversion écrite de
        /// mémoire répondrait au voisin.
        ///
        /// Rend <see cref="PlayerRef.None"/> pour un identifiant que personne ne porte — un joueur
        /// parti entre sa demande et la réponse, typiquement.
        /// </summary>
        public static PlayerRef PlayerWithId(int playerId)
        {
            NetworkRunner runner = Runner;

            if (runner == null)
            {
                return PlayerRef.None;
            }

            foreach (PlayerRef player in runner.ActivePlayers)
            {
                if (player.PlayerId == playerId)
                {
                    return player;
                }
            }

            return PlayerRef.None;
        }

        /// <summary>
        /// L'identifiant du joueur qui pilote cet objet, ou <see cref="PlayerRef.None"/> pour un
        /// objet que personne ne tient.
        /// </summary>
        public static int PlayerIdOf(NetworkObject networkObject)
        {
            if (networkObject == null || !networkObject.IsValid)
            {
                return PlayerRef.None.PlayerId;
            }

            return networkObject.InputAuthority.PlayerId;
        }
    }
}
