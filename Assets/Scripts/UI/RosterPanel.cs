using Donjon.Core.Session;
using Donjon.Gameplay.Levels.Vault;
using Donjon.Gameplay.Player;
using TMPro;
using UnityEngine;

namespace Donjon.UI
{
    /// <summary>
    /// Ce que la touche de tabulation montre : qui est là, et ce qu'on porte.
    ///
    /// Les deux tiennent sur le même panneau parce qu'on les regarde au même moment — entre deux
    /// mêlées, quand on relève la tête pour savoir où en est l'équipe. Deux touches pour deux
    /// panneaux auraient fait de la seconde une touche qu'on n'appuie jamais.
    ///
    /// L'état est relu à chaque image plutôt qu'écouté. C'est le choix déjà fait pour les autres
    /// ATH, et pour la même raison : l'avatar peut disparaître et revenir — changement de niveau
    /// aujourd'hui, création par le réseau demain — et un abonnement pris sur le précédent laisserait
    /// le panneau figé sur ce que portait un mort. Il n'est ouvert que lorsqu'on le demande, ce qui
    /// rend le coût de la relecture sans objet.
    /// </summary>
    public class RosterPanel : InteractablePanel
    {
        [SerializeField] private SessionPlayerRow[] _rows = new SessionPlayerRow[GameSession.MaxPlayers];
        [SerializeField] private TMP_Text _statusLabel;

        [Header("Trouvailles")]
        [SerializeField] private GameObject _powerUpsSection;
        [SerializeField] private PowerUpSlot[] _slots;

        private PlayerPowerUps _powers;
        private bool _levelHasChests;

        protected override void OnEnable()
        {
            base.OnEnable();

            // Le niveau distribue-t-il des trouvailles ? La question ne se pose qu'à l'ouverture du
            // panneau : la réponse ne change pas en cours de niveau, et la poser à chaque image
            // reviendrait à balayer la scène soixante fois par seconde pour un oui déjà connu.
            _levelHasChests = FindAnyObjectByType<Chest>() != null;

            Refresh();
        }

        private void Update()
        {
            Refresh();
        }

        private void Refresh()
        {
            RefreshRoster();
            RefreshPowerUps();
        }

        private void RefreshRoster()
        {
            GameSession session = GameSession.Instance;

            for (int i = 0; i < _rows.Length; i++)
            {
                if (_rows[i] == null)
                {
                    continue;
                }

                SessionPlayer player = session != null && i < session.Players.Count ? session.Players[i] : null;
                _rows[i].Bind(player);
            }

            if (_statusLabel == null)
            {
                return;
            }

            // Une liste vide a deux causes opposées — pas de partie en cours, ou une partie dont le
            // recensement n'est pas encore fait. Le dire évite de chercher une panne de réseau là où
            // il n'y a qu'une partie lancée depuis l'éditeur, sans passer par l'écran de session.
            int count = session == null ? 0 : session.Players.Count;

            _statusLabel.text = count switch
            {
                0 => "Aucune partie en cours.",
                1 => "1 joueur",
                _ => $"{count} joueurs"
            };
        }

        private void RefreshPowerUps()
        {
            if (_powers == null)
            {
                GameObject avatar = LocalAvatar.Find();
                _powers = avatar == null ? null : avatar.GetComponent<PlayerPowerUps>();
            }

            // Les trouvailles n'existent que là où l'on en ramasse. Ailleurs, six cases éteintes ne
            // renseigneraient sur rien, et occuperaient la moitié du panneau pour le dire.
            bool visible = _powers != null && (_levelHasChests || _powers.CarriesAnything);

            if (_powerUpsSection != null)
            {
                _powerUpsSection.SetActive(visible);
            }

            if (!visible || _slots == null)
            {
                return;
            }

            foreach (PowerUpSlot slot in _slots)
            {
                if (slot == null)
                {
                    continue;
                }

                slot.Bind(CarriedCount(slot.Kind), _powers.Describe(slot.Kind));
            }
        }

        /// <summary>
        /// Combien on porte de cette trouvaille. Un passif s'empile et se compte ; un actif se tient
        /// en main, à une place, et vaut donc zéro ou un.
        /// </summary>
        private int CarriedCount(PowerUpKind kind)
        {
            if (PlayerPowerUps.IsPassive(kind))
            {
                return _powers.CountOf(kind);
            }

            return _powers.HasActive && _powers.Active == kind ? 1 : 0;
        }
    }
}
