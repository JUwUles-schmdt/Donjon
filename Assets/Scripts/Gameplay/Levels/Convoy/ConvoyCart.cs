using System;
using Donjon.Core.Combat;
using Donjon.Core.Net;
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
    ///
    /// Sa pose voyage par la réplication de sa transformation, comme celle du navire dont elle
    /// emprunte la conduite ; sa structure, elle, passe par le canal. La distinction est celle qui
    /// vaut partout dans ce chantier : une position change à chaque image et a besoin d'être
    /// interpolée, des points de structure ne changent qu'aux coups reçus et n'ont besoin que d'être
    /// exacts.
    /// </summary>
    public class ConvoyCart : MonoBehaviour, IDamageable
    {
        /// <summary>Ce par quoi la structure est multipliée pour tenir dans deux octets.</summary>
        private const float StructureScale = 4f;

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
            // Un client ne retranche rien : les brigands qu'il voit cogner sont ceux de l'hôte, et
            // les laisser aussi entamer sa charrette la casserait deux fois plus vite chez lui.
            if (!NetworkAuthority.IsHost)
            {
                return;
            }

            // Le jeu reste strictement joueurs contre environnement : une lame qui passe à côté
            // d'un brigand ne doit pas achever ce qu'on est venu protéger.
            if (damage.FromPlayer || !IsAlive)
            {
                return;
            }

            Structure.TakeDamage(damage.Amount);
            Announce();

            if (IsAlive)
            {
                return;
            }

            Broken?.Invoke(this);
        }

        /// <summary>
        /// Applique la structure telle que l'hôte la tient. La réserve est refaite plutôt que
        /// corrigée : c'est sa valeur qui a raison, et un client qui rattraperait l'écart par
        /// soustraction accumulerait ses erreurs.
        /// </summary>
        public void ApplyStructure(float current)
        {
            _structure = new HealthPool(_maxStructure);
            _structure.TakeDamage(_maxStructure - current);
        }

        private void OnEnable()
        {
            NetMessageRelay.Listen(NetMessageKind.EtatNiveau, OnLevelStateReceived);
        }

        private void OnDisable()
        {
            NetMessageRelay.Forget(NetMessageKind.EtatNiveau, OnLevelStateReceived);
        }

        private void Announce()
        {
            if (NetworkAuthority.IsOffline)
            {
                return;
            }

            NetWriter writer = NetMessageRelay.Compose();
            writer.WriteByte((byte)LevelStateAspect.PvCharrette);
            writer.WriteQuantized(Structure.Current, StructureScale);
            NetMessageRelay.Announce(NetMessageKind.EtatNiveau, 0u, writer);
        }

        /// <summary>
        /// Un aspect qu'on ne connaît pas est simplement passé : sa longueur est écrite devant lui
        /// par le canal, et l'ignorer ne décale rien des messages qui le suivent dans le paquet.
        /// </summary>
        private void OnLevelStateReceived(NetMessage message)
        {
            if (NetworkAuthority.IsHost)
            {
                return;
            }

            NetReader reader = message.OpenPayload();

            if ((LevelStateAspect)reader.ReadByte() != LevelStateAspect.PvCharrette)
            {
                return;
            }

            float current = reader.ReadQuantized(StructureScale);

            if (reader.IsIntact)
            {
                ApplyStructure(current);
            }
        }
    }
}
