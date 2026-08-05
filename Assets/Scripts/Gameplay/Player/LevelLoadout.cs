using Donjon.Core.Economy;
using UnityEngine;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// L'outil qu'un niveau met dans les mains de l'équipe, à la place de son arme.
    ///
    /// Posé dans la scène du niveau et non sur l'avatar : c'est le ménage qui décide qu'on y entre
    /// avec un balai, pas le joueur ni son armurerie. Un niveau qui n'en pose pas laisse chacun
    /// avec ce qu'il a choisi, ce qui est le cas des trois autres.
    ///
    /// L'outil est rendu à la fin du niveau, et il l'est ici plutôt qu'à la sortie de scène :
    /// l'avatar traverse les niveaux, et un balai laissé dans ses mains le suivrait jusqu'au boss.
    /// </summary>
    public class LevelLoadout : MonoBehaviour
    {
        [Tooltip("L'outil prêté pour ce niveau. Vide, l'équipe garde son arme.")]
        [SerializeField] private WeaponDefinition _weapon;

        private int _knownPlayerCount = -1;

        private void OnEnable()
        {
            Apply();
        }

        private void OnDisable()
        {
            // Rendu explicitement plutôt que laissé s'éteindre avec la scène : la fin du niveau
            // détruit ce composant, mais pas les avatars, qui gardent ce qu'on leur a mis en main.
            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                player?.GetComponent<PlayerWeapon>()?.ClearLevelWeapon();
            }
        }

        /// <summary>
        /// Réarme l'équipe quand sa composition change. Relu plutôt qu'appliqué une fois pour
        /// toutes : les avatars n'existent pas encore à l'ouverture de la scène, et un joueur qui
        /// rejoint en cours de partie doit recevoir le balai comme les autres.
        /// </summary>
        private void Update()
        {
            if (PlayerHealth.ActivePlayers.Count != _knownPlayerCount)
            {
                Apply();
            }
        }

        private void Apply()
        {
            _knownPlayerCount = PlayerHealth.ActivePlayers.Count;

            if (_weapon == null)
            {
                return;
            }

            foreach (PlayerHealth player in PlayerHealth.ActivePlayers)
            {
                player?.GetComponent<PlayerWeapon>()?.SetLevelWeapon(_weapon);
            }
        }
    }
}
