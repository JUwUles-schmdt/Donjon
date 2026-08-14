using System.Collections.Generic;
using Donjon.Core.Levels;
using Donjon.Gameplay.Player;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Le pont du bateau — et le plateau de la charrette, qui est le même composant : il emmène avec
    /// lui ceux qui s'y tiennent, et repousse ceux qu'il rattrape.
    ///
    /// <b>Le transport se joue au pas de simulation, juste après que le navire a bougé.</b> C'est la
    /// troisième version de ce fichier et la première qui tienne cette règle ; les deux précédentes
    /// travaillaient à l'image, dans <c>Update</c>, et donnaient au passager la vitesse du navire à
    /// charge pour lui de l'intégrer plus tard, à sa propre cadence. Hors ligne les deux cadences
    /// n'en font qu'une et cela se voyait juste ; en partie le navire est mené au tick du simulateur
    /// et l'avatar aussi, si bien que la lecture du pont s'intercalait entre les deux et décrivait un
    /// état qui n'était déjà plus celui qu'on allait appliquer. C'est ce décalage, et non le volume
    /// de déclenchement corrigé au coup précédent, qui laissait les joueurs derrière le bateau.
    ///
    /// Le transport se dit donc en <b>déplacement</b> — d'où le navire vient, où il est allé — et
    /// non plus en vitesse. Un virage y est compris, ce qu'une vitesse ne saurait pas dire : un
    /// joueur debout au milieu du pont décrit maintenant le même arc que lui au lieu de filer tout
    /// droit et de sortir par le bordé.
    ///
    /// L'élan, lui, reste : il n'est plus ce qui transporte, il est ce qu'on emporte en sautant. Sans
    /// lui, quitter le pont d'un navire lancé, c'est sauter à la mer.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class ShipDeck : MonoBehaviour
    {
        [SerializeField] private ShipController _ship;

        [Tooltip("Journalise qui le pont emmène, à chaque changement. Le seul moyen de savoir, sur "
                 + "deux machines, si l'hôte croit porter quelqu'un.")]
        [SerializeField] private bool _reportsAboard = true;

        private readonly List<PlayerMovement> _aboard = new List<PlayerMovement>();

        /// <summary>
        /// Les assaillants qui ont pris pied sur le pont. Le navire s'arrête tant qu'il en reste un,
        /// et c'est le pont qui le sait : c'est lui, et rien d'autre dans le niveau, qui distingue
        /// ce qui est monté à bord de ce qui flotte encore autour.
        ///
        /// Eux gardent le volume de déclenchement, et c'est justifié : un assaillant marche, c'est
        /// un corps que la physique pousse, et il franchit donc bel et bien le volume. C'est
        /// l'avatar d'un joueur qui n'en franchit aucun en partie, sa position étant écrite à la
        /// main par la machine qui le simule.
        /// </summary>
        private readonly List<PirateBoarder> _boarders = new List<PirateBoarder>();

        /// <summary>Le volume du pont, relu à l'éveil : c'est lui qui dit qui se tient à bord.</summary>
        private BoxCollider _volume;

        /// <summary>Le compte annoncé au dernier changement, pour ne pas journaliser à chaque pas.</summary>
        private int _reportedAboard = -1;

        /// <summary>Combien de joueurs ce pont emmène en ce moment.</summary>
        public int AboardCount => _aboard.Count;

        private void Awake()
        {
            _volume = GetComponent<BoxCollider>();

            if (_volume == null)
            {
                Debug.LogWarning($"{nameof(ShipDeck)} : aucun volume de pont, personne ne sera emmené.", this);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            PirateBoarder boarder = other.GetComponentInParent<PirateBoarder>();

            if (boarder != null && !_boarders.Contains(boarder))
            {
                _boarders.Add(boarder);
            }
        }

        private void OnTriggerExit(Collider other)
        {
            PirateBoarder boarder = other.GetComponentInParent<PirateBoarder>();

            if (boarder != null)
            {
                _boarders.Remove(boarder);
            }
        }

        /// <summary>
        /// Ce qui n'a rien à décider et reste donc à l'image : le compte des assaillants à bord. Le
        /// transport des joueurs, lui, est descendu au pas de simulation — voir
        /// <see cref="CarryAfterMove"/>, appelé par le navire lui-même.
        /// </summary>
        private void Update()
        {
            // Un assaillant abattu s'éteint sans quitter le volume : le compte se fait donc sur ce
            // qui est encore debout, faute de quoi le navire resterait à l'arrêt pour un mort.
            for (int i = _boarders.Count - 1; i >= 0; i--)
            {
                if (_boarders[i] == null || !_boarders[i].isActiveAndEnabled)
                {
                    _boarders.RemoveAt(i);
                }
            }

            // L'abordage se constate là où le navire est simulé : ailleurs, le pont ne voit que des
            // copies d'assaillants, et le compte n'y voudrait rien dire.
            if (_ship != null && _ship.HasAuthority)
            {
                _ship.SetBoarded(_boarders.Count > 0);
            }
        }

        /// <summary>
        /// Le navire vient de bouger : emmène ceux qui se tenaient dessus, repousse ceux qu'il a
        /// rattrapés.
        ///
        /// Appelé par <see cref="ShipController.Simulate"/>, et par lui seul. L'ordre est ce qui
        /// compte ici et c'est pourquoi il n'est pas laissé à Unity : la présence se lit sur la pose
        /// <b>d'avant</b> — là où le joueur se tenait quand le pont était encore sous lui — et le
        /// transport s'applique jusqu'à la pose d'après. Un pont qui se serait relu tout seul, à sa
        /// propre cadence, aurait constaté la présence d'un joueur que le navire avait déjà quitté.
        ///
        /// Sans effet là où le navire n'est qu'une copie : <c>Simulate</c> rend la main avant
        /// d'arriver ici, et les positions des avatars y arrivent toutes faites par le réseau.
        /// </summary>
        public void CarryAfterMove(Vector3 previousPosition, Quaternion previousRotation)
        {
            if (_ship == null || _volume == null)
            {
                return;
            }

            _aboard.Clear();

            // Le pont est un enfant du navire : sa pose d'avant est celle du navire, décalée de son
            // écart local — mesuré dans le repère d'avant, faute de quoi un virage ferait mentir
            // l'écart. Il est nul dans les deux niveaux montés à ce jour, et ce calcul ne coûte donc
            // rien ; il évite qu'un pont qu'on déplacerait un jour d'un mètre casse le transport
            // sans que personne fasse le lien.
            Vector3 previousDeckPosition = previousPosition
                                           + previousRotation
                                           * Vector3.Scale(transform.localPosition, _ship.transform.lossyScale);

            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player == null)
                {
                    continue;
                }

                PlayerMovement movement = player.GetComponent<PlayerMovement>();

                if (movement == null)
                {
                    continue;
                }

                Vector3 position = movement.transform.position;

                if (StoodOnDeck(previousDeckPosition, previousRotation, position))
                {
                    Ride(movement);
                    continue;
                }

                // Le pont lâché, l'élan reste : sauter fait sortir du volume, et un joueur qui
                // perdrait là la vitesse du navire retomberait derrière lui.
                movement.ReleasePlatform();

                PushAside(movement, position);
            }

            Report();
        }

        /// <summary>
        /// Prend un passager à son bord. Le pont ne le déplace pas : il se désigne à lui, et l'avatar
        /// mesurera de lui-même, à son propre pas, de combien ce plancher a bougé.
        ///
        /// <b>C'est le point sur lequel les trois corrections précédentes ont échoué.</b> Un avatar
        /// porte son propre <c>NetworkTransform</c>, et une position qu'on lui écrit depuis le pas
        /// d'un autre objet du réseau — ce navire — est effacée avant d'être vue. Le calcul du
        /// transport était juste, il n'arrivait simplement jamais jusqu'à l'écran. Ce que
        /// <c>LevelSceneBuilder.MakeNetworked</c> disait déjà de ce qui s'écrivait dans
        /// <c>Update</c> valait aussi pour ce qu'on écrit chez le voisin.
        ///
        /// L'élan, lui, s'annonce sans risque : c'est une valeur que l'avatar range, pas une
        /// position qu'on lui impose. Il ne sert qu'au jour où il sautera.
        /// </summary>
        private void Ride(PlayerMovement movement)
        {
            _aboard.Add(movement);
            movement.SetPlatform(transform, _ship.Velocity);
        }

        /// <summary>
        /// Repousse hors de la coque celui que le navire vient de rattraper.
        ///
        /// C'est ce qui manquait, et ce qui faisait qu'on finissait enfermé dans le bateau ou dans la
        /// charrette : ni l'un ni l'autre ne demande quoi que ce soit à la physique — ils sont menés
        /// au pas de simulation et écrivent leur position — si bien qu'ils traversaient sans rien
        /// pousser. Une fois dedans, plus rien ne sortait le joueur : son propre déplacement le
        /// faisait glisser le long des parois, par l'intérieur.
        ///
        /// La poussée est une pose, pas une force : elle place l'intrus au ras du bordé qu'il
        /// traversait, ce qui vaut aussi bien pour l'étrave qui le rattrape que pour le travers qui
        /// vient le chercher en virant.
        /// </summary>
        private void PushAside(PlayerMovement movement, Vector3 position)
        {
            if (_ship == null)
            {
                return;
            }

            Transform hull = _ship.transform;

            if (!DeckRide.TryPushOut(
                    hull.position,
                    hull.rotation,
                    hull.lossyScale,
                    position,
                    movement.BodyRadius,
                    movement.BodyHalfHeight,
                    out Vector3 pushed))
            {
                return;
            }

            // Mise en attente, pas appliquée : pour la même raison que le transport, la position
            // d'un avatar ne s'écrit que dans son propre pas. Elle est redemandée à chaque pas tant
            // que l'intrus est dans la coque, si bien qu'un pas manqué ne coûte rien.
            movement.PushBy(pushed - position);
        }

        /// <summary>
        /// Vrai quand ce joueur se tenait sur le pont avant que le navire ne bouge.
        ///
        /// La pose d'avant, et non celle de maintenant : c'est la seule qui dise quelque chose de
        /// vrai. Le navire a déjà avancé quand cette question se pose, et le mesurer sur sa pose
        /// nouvelle reviendrait à demander au joueur d'avoir suivi avant qu'on l'y emmène — il
        /// serait déclaré à terre à chaque pas, et jamais transporté.
        /// </summary>
        private bool StoodOnDeck(Vector3 previousDeckPosition, Quaternion previousRotation, Vector3 position)
        {
            if (_volume == null)
            {
                return false;
            }

            return DeckRide.Contains(
                previousDeckPosition,
                previousRotation,
                transform.lossyScale,
                _volume.center,
                _volume.size,
                position);
        }

        /// <summary>
        /// Annonce le compte des passagers quand il change, et rien tant qu'il ne change pas.
        ///
        /// Ce n'est pas un ornement. Ce défaut-ci a coûté trois corrections parce qu'il ne se
        /// constate qu'à deux machines, où l'on ne voit que le résultat — un joueur resté en
        /// arrière — sans jamais savoir si l'hôte croyait le porter. La ligne répond à cette
        /// question-là, dans la console de la machine qui simule, et nulle part ailleurs.
        /// </summary>
        private void Report()
        {
            if (!_reportsAboard || _aboard.Count == _reportedAboard)
            {
                return;
            }

            _reportedAboard = _aboard.Count;
            Debug.Log($"{nameof(ShipDeck)} ({name}) : {_reportedAboard} passager(s) emmené(s).", this);
        }
    }
}
