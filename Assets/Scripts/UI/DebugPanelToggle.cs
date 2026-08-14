using UnityEngine;
using UnityEngine.InputSystem;

namespace Donjon.UI
{
    /// <summary>
    /// La touche qui ouvre et referme la fenêtre d'essai.
    ///
    /// Elle vit sur le canevas et non sur le panneau, pour la même raison que celle du menu de
    /// pause : un panneau fermé est un objet éteint, et un objet éteint ne guette rien — la touche
    /// qui devait le rallumer se serait tue avec lui.
    ///
    /// Le clavier est lu directement, sans passer par les actions du jeu. C'est un outil : il n'a
    /// pas à figurer dans les commandes qu'un joueur peut remapper, ni à réclamer une ligne dans le
    /// fichier d'entrées que le montage régénère.
    /// </summary>
    public class DebugPanelToggle : MonoBehaviour
    {
        [SerializeField] private DebugPanel _panel;

        private void Update()
        {
            if (_panel == null || Keyboard.current == null || !Keyboard.current.f1Key.wasPressedThisFrame)
            {
                return;
            }

            if (_panel.IsOpen)
            {
                _panel.Close();
                return;
            }

            // Les autres panneaux se referment : la fenêtre d'essai prend le curseur, et deux
            // panneaux ouverts se disputeraient les clics.
            InteractablePanel.CloseAll();
            _panel.Open();
        }
    }
}
