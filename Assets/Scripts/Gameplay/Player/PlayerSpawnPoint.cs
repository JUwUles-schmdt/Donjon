using UnityEngine;

namespace Donjon.Gameplay.Player
{
    /// <summary>
    /// Le point d'où part l'équipe dans une scène.
    ///
    /// Hors ligne, le montage pose directement un avatar à cet endroit et ce repère ne sert à rien.
    /// En ligne, il n'y a pas d'avatar dans la scène — ils sont créés par l'hôte à la volée — et il
    /// faut bien que quelque chose dise où. C'est ce repère, laissé par le même montage, à la même
    /// place : les deux façons de jouer partent ainsi du même endroit sans que personne ait à tenir
    /// deux listes de coordonnées.
    /// </summary>
    public class PlayerSpawnPoint : MonoBehaviour
    {
    }
}
