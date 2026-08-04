using Donjon.UI;
using UnityEngine;

namespace Donjon.Editor
{
    /// <summary>
    /// Un point d'intérêt du hub vu par le montage : le panneau qu'il ouvre et l'invite qu'il
    /// affiche. Les rendre explicitement évite au constructeur de scène d'aller les rechercher par
    /// leur nom, ce qui casserait au premier renommage.
    /// </summary>
    public readonly struct HubStation
    {
        public HubStation(InteractablePanel panel, GameObject prompt)
        {
            Panel = panel;
            Prompt = prompt;
        }

        /// <summary>Le panneau que le point d'intérêt ouvre et referme.</summary>
        public InteractablePanel Panel { get; }

        /// <summary>L'invite affichée à l'approche, masquée le reste du temps.</summary>
        public GameObject Prompt { get; }
    }
}
