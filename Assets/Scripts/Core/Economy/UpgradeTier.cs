using System;
using UnityEngine;

namespace Donjon.Core.Economy
{
    /// <summary>
    /// Un palier d'une piste d'amélioration : ce qu'il coûte et ce qu'il apporte.
    /// Le premier palier de toute piste est au prix zéro et déjà acquis au départ.
    /// </summary>
    [Serializable]
    public class UpgradeTier
    {
        [SerializeField] private int _price;
        [SerializeField] private float _value;

        public UpgradeTier()
        {
        }

        public UpgradeTier(int price, float value)
        {
            _price = price;
            _value = value;
        }

        public int Price => _price;

        /// <summary>
        /// Valeur apportée par le palier : points de vie maximum pour l'armure,
        /// dégâts infligés pour un type d'arme.
        /// </summary>
        public float Value => _value;
    }
}
