using System;
using Donjon.Core.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Convoy
{
    /// <summary>
    /// La charrette du convoi, vue comme une cible : ce que les brigands viennent casser.
    ///
    /// Elle porte des points de structure et non l'équipe, et c'est ce qui fait le niveau. Des
    /// assaillants qui s'en prennent aux joueurs donnent une mêlée ordinaire, qu'on gagne en
    /// reculant ; des assaillants qui s'en prennent au chargement obligent à revenir vers lui, à le
    /// couvrir des deux côtés à la fois, et à choisir qui l'on abandonne quand ils arrivent en
    /// nombre. C'est la seule chose que ce niveau demande, et elle tient dans ces points de vie.
    ///
    /// Elle refuse les coups venus d'un joueur, comme le fait la coque du navire : on se bat
    /// au-dessus d'elle, à l'arme blanche et dans la précipitation.
    /// </summary>
    public class ConvoyCart : MonoBehaviour, IDamageable
    {
        [SerializeField] private float _maxStructure = 160f;

        private HealthPool _structure;

        /// <summary>Émis quand la charrette cède.</summary>
        public event Action<ConvoyCart> Broken;

        public bool IsAlive => Structure.Current > 0f;

        public HealthPool Structure
        {
            get
            {
                if (_structure == null)
                {
                    _structure = new HealthPool(_maxStructure);
                }

                return _structure;
            }
        }

        public void TakeDamage(DamageInfo damage)
        {
            // Le jeu reste strictement joueurs contre environnement : une lame qui passe à côté
            // d'un brigand ne doit pas achever ce qu'on est venu protéger.
            if (damage.FromPlayer || !IsAlive)
            {
                return;
            }

            Structure.TakeDamage(damage.Amount);

            if (IsAlive)
            {
                return;
            }

            Broken?.Invoke(this);
        }
    }
}
