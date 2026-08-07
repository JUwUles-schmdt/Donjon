using Donjon.Gameplay.Levels.Colosseum;
using TMPro;
using UnityEngine;

namespace Donjon.UI
{
    /// <summary>
    /// Le compte des vagues de l'arène, en haut de l'écran.
    ///
    /// C'est le seul niveau qui ne dit rien de lui-même : pas de minuteur, pas de jauge de convoi,
    /// pas d'objectif à ramasser. On y encaisse cinq vagues sans savoir si l'on en est à la
    /// deuxième ou à la dernière, ce qui revient à demander de tenir sans dire jusqu'à quand.
    ///
    /// Deux lignes, et la seconde compte autant que la première : entre deux vagues, la piste se
    /// vide et rien ne bouge pendant quatre secondes. Sans un mot pour le dire, ce répit se lit
    /// comme un niveau qui a cessé de fonctionner.
    /// </summary>
    public class ColosseumHud : MonoBehaviour
    {
        [SerializeField] private ColosseumLevelController _level;
        [SerializeField] private TMP_Text _waveLabel;
        [SerializeField] private TMP_Text _detailLabel;

        private void Update()
        {
            if (_level == null)
            {
                return;
            }

            if (_waveLabel != null)
            {
                _waveLabel.text = _level.IsBossFight
                    ? "LE GARDIEN"
                    : $"VAGUE {_level.WaveCount - _level.WavesRemaining + 1} / {_level.WaveCount}";
            }

            if (_detailLabel == null)
            {
                return;
            }

            if (_level.IsBossFight)
            {
                _detailLabel.text = "Plus rien après lui.";
                return;
            }

            if (_level.IsBreathing)
            {
                // Annoncer ce qui vient plutôt que ce qui vient de finir : le répit ne sert qu'à se
                // replacer, et c'est le nombre de vagues restantes qui dit s'il faut le faire.
                _detailLabel.text = _level.WavesRemaining > 0
                    ? $"Encore {_level.WavesRemaining} vague{(_level.WavesRemaining > 1 ? "s" : string.Empty)}"
                    : "Le gardien entre.";

                return;
            }

            int standing = _level.EnemiesStanding;
            _detailLabel.text = standing > 0
                ? $"{standing} debout"
                : string.Empty;
        }
    }
}
