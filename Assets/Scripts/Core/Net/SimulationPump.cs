using Fusion;
using UnityEngine;

namespace Donjon.Core.Net
{
    /// <summary>
    /// Ce qui joue les conduites d'un mobile au pas de simulation, et non plus dans <c>Update</c>.
    ///
    /// C'est la cause des deux tiers de la panne constatée à deux : un <c>NetworkTransform</c> est
    /// propriétaire de la pose de l'objet qui le porte — il la réécrit à chaque image depuis l'état
    /// du tick — et un déplacement écrit dans <c>Update</c> y est effacé avant d'être vu, y compris
    /// chez celui qui simule l'objet. Hors ligne, il n'y a pas de tick, donc rien ne le réécrit, ce
    /// qui explique que le solo n'ait jamais rien montré de ce défaut.
    ///
    /// La pompe ne sait rien du réseau au-delà de la question « y a-t-il un tick ou pas ? » : elle ne
    /// décide de rien pour le compte d'une conduite, elle ne fait que choisir *quand* la jouer. La
    /// question « si on décide » reste posée par chaque conduite elle-même — <c>NetworkedEnemy.Simulates</c>
    /// pour un ennemi, l'autorité propre de <c>ShipController</c> pour le navire — exactement comme
    /// avant ce chantier. Une conduite qui ne décidait rien chez un client ne se met donc pas à
    /// décider parce que la pompe l'appelle : elle continue de constater qu'elle n'est pas simulée
    /// ici et de ne rien faire, la seule différence étant *où* cette question est posée.
    ///
    /// Ses conduites sont recensées une fois, à l'éveil : les relire à chaque pas coûterait un
    /// <c>GetComponents</c> par image et par créature, ce qui se paierait à l'écran dès qu'une vague
    /// entière est en jeu.
    /// </summary>
    [DisallowMultipleComponent]
    public class SimulationPump : NetworkBehaviour
    {
        private ISimulatedBrain[] _brains;

        private void Awake()
        {
            _brains = GetComponents<ISimulatedBrain>();
        }

        /// <summary>
        /// Hors ligne, il n'y a pas de simulateur et donc pas de <see cref="FixedUpdateNetwork"/> :
        /// c'est <c>Update</c> qui tient lieu de pas, à la cadence de l'image.
        ///
        /// En partie, cette méthode ne fait rien : jouer les conduites ici en plus de
        /// <see cref="FixedUpdateNetwork"/> les aurait jouées deux fois dans la même image dès que
        /// le simulateur exécute plusieurs pas avant d'afficher la suivante.
        /// </summary>
        private void Update()
        {
            if (!NetworkAuthority.IsOffline)
            {
                return;
            }

            Tick(Time.deltaTime);
        }

        /// <summary>Le pas de simulation, à la cadence du simulateur — jamais hors ligne, où Fusion n'appelle rien.</summary>
        public override void FixedUpdateNetwork()
        {
            Tick(Runner.DeltaTime);
        }

        /// <summary>
        /// Joue un pas pour toutes les conduites recensées, quel que soit ce qui l'a demandé —
        /// <see cref="Update"/> hors ligne, <see cref="FixedUpdateNetwork"/> en partie, ou un test
        /// EditMode, qui n'a ni image ni simulateur pour appeler l'un ou l'autre à sa place. Publique
        /// pour cette seule raison : rien d'autre dans le jeu n'a de raison légitime de forcer un pas.
        /// </summary>
        public void Tick(float delta)
        {
            for (int i = 0; i < _brains.Length; i++)
            {
                _brains[i].Simulate(delta);
            }
        }
    }
}
