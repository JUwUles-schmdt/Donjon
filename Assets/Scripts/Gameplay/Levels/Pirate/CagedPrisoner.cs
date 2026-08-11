using Donjon.Core.Net;
using Donjon.Gameplay.Player;
using TMPro;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Un prisonnier en cage, à bord d'un bateau ennemi : délivré, il dit ce qui attend l'équipe au
    /// bout de la route.
    ///
    /// C'est ce qui remplace l'aiguille qui montrait l'arrivée. Une boussole qui désigne le but ne
    /// demande rien à personne : on la suit, et la mer entre les deux ne pose aucune question.
    /// L'indication vient maintenant de quelqu'un qu'il faut aller chercher, sur un bateau qu'il
    /// faut aborder — un renseignement qui coûte quelque chose vaut mieux qu'un cadran qui le donne
    /// d'office, et c'est la seule raison qu'une équipe ait jamais eue de s'approcher d'une chaloupe
    /// plutôt que de la contourner.
    ///
    /// Il ne dit pas où est le gardien mais lequel c'est. La différence est tout ce qui compte :
    /// savoir qu'on va tomber sur le kraken change ce qu'on fait des quatre-vingts unités qui
    /// restent — on garde le canon chargé, on ne laisse personne à la proue — alors qu'une direction
    /// ne change rien, la route étant déjà tracée.
    ///
    /// <b>Il ne parle que quand le gardien est tiré.</b> Le tirage n'a lieu qu'à l'arrivée du
    /// navire, chez l'hôte : avant, il n'y a rien à dire, et un prisonnier délivré tôt promet
    /// seulement de parler plus tard. C'est voulu — délivrer tout le monde en chemin reste utile,
    /// et l'équipe apprend d'un coup ce qui l'attend au moment où cela devient vrai.
    ///
    /// Rien de tout cela ne voyage : l'issue du tirage arrive déjà chez tout le monde par le canal
    /// du niveau, et chaque machine lit son propre prisonnier. Deux joueurs qui en délivrent chacun
    /// un lisent la même chose, parce qu'ils lisent la même source.
    /// </summary>
    [RequireComponent(typeof(Collider))]
    public class CagedPrisoner : MonoBehaviour
    {
        [Tooltip("Le niveau, d'où l'on apprend quel gardien attend à l'arrivée.")]
        [SerializeField] private PirateLevelController _level;

        [Tooltip("Les barreaux, qui s'effacent une fois la cage ouverte.")]
        [SerializeField] private GameObject _bars;

        [Tooltip("Ce qui affiche ce que le prisonnier raconte.")]
        [SerializeField] private TMP_Text _label;

        [Tooltip("Distance à laquelle on l'entend, une fois libre.")]
        [SerializeField] private float _speakRadius = 14f;

        private bool _isFreed;

        /// <summary>Vrai une fois la cage ouverte. Elle ne se referme jamais.</summary>
        public bool IsFreed => _isFreed;

        /// <summary>Désigne le niveau. Le montage l'appelle, la chaloupe étant bâtie avant lui.</summary>
        public void SetLevel(PirateLevelController level)
        {
            _level = level;
        }

        /// <summary>
        /// Ouvre la cage.
        ///
        /// Appelée par la chute du bateau qui le portait : on ne délivre pas un prisonnier en lui
        /// parlant, on coule ce qui le retient. C'est ce qui rattache le renseignement à un geste
        /// que l'équipe faisait déjà — aborder — plutôt que d'en inventer un nouveau.
        /// </summary>
        public void Free()
        {
            if (_isFreed)
            {
                return;
            }

            _isFreed = true;

            if (_bars != null)
            {
                _bars.SetActive(false);
            }
        }

        private void Update()
        {
            if (_label == null)
            {
                return;
            }

            if (!_isFreed || !IsSomeoneNear())
            {
                _label.gameObject.SetActive(false);
                return;
            }

            _label.gameObject.SetActive(true);
            _label.text = Dire();
        }

        /// <summary>
        /// Ce qu'il raconte : le nom du gardien quand il est tiré, et l'aveu qu'il ne sait pas
        /// encore quand il ne l'est pas.
        ///
        /// L'aveu compte autant que le renseignement. Un prisonnier muet se lit comme un prisonnier
        /// cassé, et l'équipe cesserait d'en délivrer ; un prisonnier qui dit « pas encore » apprend
        /// au contraire qu'il faudra revenir le voir — ou plutôt qu'il parlera de lui-même le moment
        /// venu, ce qu'il fait.
        /// </summary>
        private string Dire()
        {
            if (_level == null)
            {
                return "« Je ne sais rien de ces eaux. »";
            }

            PirateBoss boss = _level.Boss;

            return boss == null
                ? "« Quelque chose garde l'arrivée. Je ne sais pas encore quoi. »"
                : $"« Ce qui vous attend là-bas : {boss.DisplayName}. »";
        }

        /// <summary>
        /// Vrai quand un joueur est assez près pour l'entendre. Tous les avatars comptent, y compris
        /// ceux qu'on ne pilote pas : le prisonnier parle à qui s'approche, et son panneau est lu par
        /// celui qui regarde de son écran.
        /// </summary>
        private bool IsSomeoneNear()
        {
            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                if (player == null || player.IsDowned)
                {
                    continue;
                }

                Vector3 delta = player.transform.position - transform.position;
                delta.y = 0f;

                if (delta.sqrMagnitude <= _speakRadius * _speakRadius)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
