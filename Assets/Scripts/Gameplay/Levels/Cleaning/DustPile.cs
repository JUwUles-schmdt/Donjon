using System;
using Donjon.Core.Combat;
using Donjon.Core.Net;
using Donjon.Gameplay.Combat;
using UnityEngine;

namespace Donjon.Gameplay.Levels.Cleaning
{
    /// <summary>
    /// Une tache à nettoyer du niveau Ménage. Elle implémente le contrat de dégâts comme n'importe
    /// quel ennemi, mais ne riposte pas : ce niveau prouve qu'un thème peut n'avoir aucun danger actif.
    ///
    /// Elle s'efface à mesure qu'on la balaie, en rétrécissant vers son centre. C'est le seul retour
    /// qu'a le joueur : une tache qui garderait sa taille jusqu'à disparaître d'un coup ne dirait
    /// jamais s'il reste un coup de balai à donner ou dix, et balayer se jouerait les yeux fermés.
    ///
    /// En partie, elle est une créature de l'hôte comme les autres. Elle naît de lui, c'est lui seul
    /// qui la voit maigrir, et sa disparition est une reprise par le simulateur — pas un message.
    /// C'est pour cela qu'elle n'a pas d'identifiant à elle : la faire naître de l'hôte évite
    /// d'inventer un second espace d'identifiants, cohabitant avec celui du simulateur, qu'il
    /// faudrait ensuite empêcher de se croiser.
    ///
    /// Ce qu'elle annonce, en revanche, c'est son érosion : elle voyage sur le genre « état
    /// d'ennemi », dont c'est exactement le sens — ce qui lui reste à encaisser est sa réserve de
    /// points de vie. Sans cette annonce, le seul retour qu'a le joueur n'existerait que sur l'écran
    /// de celui qui héberge, et les autres verraient une tache pleine disparaître d'un coup.
    /// </summary>
    public class DustPile : MonoBehaviour, IDamageable
    {
        /// <summary>Ce par quoi la résistance est multipliée pour tenir dans deux octets.</summary>
        private const float ResistanceScale = 10f;

        [SerializeField] private float _resistance = 20f;

        [Tooltip("Part de la tache qui subsiste au dernier coup de balai, avant qu'elle ne parte.")]
        [SerializeField, Range(0.05f, 1f)] private float _minimumScale = 0.25f;

        private NetworkedEnemy _enemy;
        private float _remaining;
        private bool _isCleaned;
        private Vector3 _fullScale;
        private bool _isReady;

        /// <summary>Émis quand la zone est entièrement nettoyée.</summary>
        public event Action<DustPile> Cleaned;

        public bool IsAlive => !_isCleaned;

        /// <summary>Ce qu'il reste à balayer, de 1 à 0.</summary>
        public float Ratio => _resistance <= 0f ? 0f : Mathf.Clamp01(_remaining / _resistance);

        private void Awake()
        {
            _enemy = GetComponent<NetworkedEnemy>();
            EnsureReady();
        }

        private void OnEnable()
        {
            NetMessageRelay.Listen(NetMessageKind.EtatEnnemi, OnStateReceived);
        }

        private void OnDisable()
        {
            NetMessageRelay.Forget(NetMessageKind.EtatEnnemi, OnStateReceived);
        }

        /// <summary>
        /// Prépare la tache. Appelée depuis <see cref="Awake"/> et depuis le premier coup reçu :
        /// Unity n'appelle pas <see cref="Awake"/> hors mode Play, et l'échelle de départ doit être
        /// relevée avant d'être réduite, sous peine de rétrécir depuis une taille déjà rétrécie.
        /// </summary>
        private void EnsureReady()
        {
            if (_isReady)
            {
                return;
            }

            _isReady = true;
            _remaining = _resistance;
            _fullScale = transform.localScale;
        }

        public void TakeDamage(DamageInfo damage)
        {
            // Un client ne balaie pas : son coup de balai part chez l'hôte par le même chemin que
            // celui de tout le monde, et ce qu'il en reste lui revient annoncé. Le laisser retrancher
            // ici ferait maigrir la tache deux fois chez lui, et une tache nettoyée à deux se
            // viderait deux fois plus vite sur un écran que sur l'autre.
            if (!NetworkedEnemy.Simulates(_enemy))
            {
                return;
            }

            if (_isCleaned || damage.Amount <= 0f)
            {
                return;
            }

            EnsureReady();
            _remaining -= damage.Amount;
            Announce();

            if (_remaining > 0f)
            {
                Shrink();
                return;
            }

            ApplyCleaned();
        }

        private void Announce()
        {
            if (_enemy == null || !_enemy.TryCompose(NetworkedEnemy.AspectPointsDeVie, out NetWriter writer))
            {
                return;
            }

            writer.WriteQuantized(_remaining, ResistanceScale);
            NetMessageRelay.Announce(NetMessageKind.EtatEnnemi, _enemy.NetId, writer);
        }

        private void OnStateReceived(NetMessage message)
        {
            if (_enemy == null || !_enemy.IsAbout(message) || _enemy.IsSimulated)
            {
                return;
            }

            NetReader reader = message.OpenPayload();

            if (reader.ReadByte() != NetworkedEnemy.AspectPointsDeVie)
            {
                return;
            }

            float remaining = reader.ReadQuantized(ResistanceScale);

            if (!reader.IsIntact)
            {
                return;
            }

            EnsureReady();
            _remaining = remaining;
            Shrink();
        }

        /// <summary>
        /// La tache est faite. Elle est reprise par le simulateur plutôt qu'éteinte : éteindre un
        /// objet ne se réplique pas, et elle aurait disparu chez l'hôte en restant au sol chez les
        /// autres. Hors ligne, elle s'éteint comme avant.
        /// </summary>
        private void ApplyCleaned()
        {
            _isCleaned = true;
            Cleaned?.Invoke(this);

            if (_enemy != null && _enemy.NetId != 0u)
            {
                NetSpawner.Despawn(gameObject);
                return;
            }

            gameObject.SetActive(false);
        }

        /// <summary>
        /// Resserre la tache sans l'aplatir davantage : seules ses deux dimensions au sol reculent.
        /// Réduire aussi son épaisseur la ferait s'enfoncer dans le plancher plutôt que s'effacer.
        /// </summary>
        private void Shrink()
        {
            float scale = Mathf.Lerp(_minimumScale, 1f, Ratio);
            transform.localScale = new Vector3(_fullScale.x * scale, _fullScale.y, _fullScale.z * scale);
        }
    }
}
