using Donjon.Gameplay.Combat;
using Donjon.Gameplay.Levels.Pirate;
using TMPro;
using UnityEngine;

namespace Donjon.UI
{
    /// <summary>
    /// Le bandeau du gardien de l'arrivée : qui attend l'équipe, et ce qu'il lui reste à abattre.
    ///
    /// Le vaisseau fantôme est le seul des trois gardiens qu'on ne combat pas directement, et c'est
    /// pour lui que ce bandeau existe. On coule un navire pendant que son équipage traverse le
    /// pont : sans un compte affiché, l'équipe ne sait jamais si elle gagne du terrain sur les
    /// spectres ou si elle en a trois de plus dans le dos qu'il y a dix secondes — et un pont
    /// encombré se lit exactement comme un pont qu'on tient mal.
    ///
    /// <b>Le compte est celui des créatures présentes dans la scène, et non celui que le vaisseau
    /// tient de ce qu'il a déversé.</b> La distinction est tout ce qui fait que ce bandeau marche à
    /// deux : le vaisseau ne retient ses spectres que chez celui qui les fait naître, si bien qu'un
    /// client aurait lu zéro d'un bout à l'autre du combat. Le registre des créatures, lui, se
    /// remplit chez tout le monde — c'est le simulateur qui distribue les créatures, et chacun
    /// compte ce qu'il a reçu. Les deux joueurs lisent donc le même chiffre sans qu'un octet ait
    /// circulé pour cela.
    ///
    /// Il ne compte que ce qui tient le pont, pas le gardien lui-même : celui-ci a sa propre jauge,
    /// et l'ajouter au total ferait afficher « 1 » sur un pont désert, ce qui enverrait l'équipe
    /// chercher un spectre qui n'existe pas.
    /// </summary>
    public class PirateBossHud : MonoBehaviour
    {
        [SerializeField] private PirateLevelController _level;

        [Tooltip("Le nom du gardien réveillé.")]
        [SerializeField] private TMP_Text _nameLabel;

        [Tooltip("Ce qu'il reste à abattre sur le pont.")]
        [SerializeField] private TMP_Text _countLabel;

        private void Update()
        {
            if (_level == null)
            {
                return;
            }

            bool fighting = _level.IsBossFight;

            if (_nameLabel != null)
            {
                _nameLabel.gameObject.SetActive(fighting);

                if (fighting)
                {
                    _nameLabel.text = _level.Boss.DisplayName;
                }
            }

            if (_countLabel == null)
            {
                return;
            }

            if (!fighting)
            {
                _countLabel.gameObject.SetActive(false);
                return;
            }

            int aboard = CountBoarders();

            // Rien à l'écran quand le pont est net : une ligne qui afficherait « 0 abordeur » ne
            // dirait rien de plus que le pont vide qu'on a déjà sous les yeux, et occuperait la
            // place au moment précis où l'équipe cherche autre chose à regarder.
            _countLabel.gameObject.SetActive(aboard > 0);

            if (aboard > 0)
            {
                _countLabel.text = aboard > 1 ? $"{aboard} abordeurs sur le pont" : "1 abordeur sur le pont";
            }
        }

        /// <summary>
        /// Compte ce qui est monté à bord, depuis le registre des créatures en jeu.
        ///
        /// Le registre est parcouru à chaque image plutôt que suivi par événements. Il compte
        /// quelques dizaines d'entrées au plus, et l'alternative — s'abonner aux entrées et sorties
        /// pour tenir un compteur — ajouterait deux abonnements et un compteur à corriger pour
        /// économiser un parcours dont personne ne verra jamais le coût.
        /// </summary>
        private static int CountBoarders()
        {
            int count = 0;

            for (int i = 0; i < NetworkedEnemy.All.Count; i++)
            {
                NetworkedEnemy enemy = NetworkedEnemy.All[i];

                if (enemy != null && enemy.GetComponent<PirateBoarder>() != null)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
