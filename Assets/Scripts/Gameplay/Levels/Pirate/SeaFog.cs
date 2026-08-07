using UnityEngine;

namespace Donjon.Gameplay.Levels.Pirate
{
    /// <summary>
    /// Les bancs de brume de la haute mer : ils tombent sans prévenir, tiennent quelques secondes,
    /// puis se lèvent.
    ///
    /// La mer est maintenant assez vaste pour qu'on y voie venir les choses de très loin, ce qui
    /// retirait au niveau ce qu'il avait de tendu : on repérait chaque chaloupe avant qu'elle ne
    /// soit une menace, et il suffisait de barrer autour. Une brume qui va et vient rend la vigie
    /// utile — on entend la bordée avant de voir le canon — sans jamais aveugler pour de bon.
    ///
    /// Le tirage est local et purement visuel. Deux machines n'auront pas la même brume au même
    /// instant, ce qui ne change rien à ce qui se joue : elle ne cache que le décor, jamais une
    /// position ou un coup, qui restent décidés ailleurs.
    /// </summary>
    public class SeaFog : MonoBehaviour
    {
        [Header("Densité")]
        [Tooltip("Densité du beau temps : la mer reste visible jusqu'à l'horizon.")]
        [SerializeField] private float _clearDensity = 0.004f;

        [Tooltip("Densité minimale d'un banc, quand il ne fait que voiler.")]
        [SerializeField] private float _bankDensityMin = 0.02f;

        [Tooltip("Densité maximale d'un banc : au-delà, on ne voit plus le bout du navire.")]
        [SerializeField] private float _bankDensityMax = 0.045f;

        [Header("Rythme")]
        [Tooltip("Temps de beau temps entre deux bancs, au minimum et au maximum.")]
        [SerializeField] private float _clearSecondsMin = 12f;

        [SerializeField] private float _clearSecondsMax = 30f;

        [SerializeField] private float _bankSecondsMin = 8f;
        [SerializeField] private float _bankSecondsMax = 18f;

        [Tooltip("Temps que met la brume à tomber et à se lever.")]
        [SerializeField] private float _fadeSeconds = 4f;

        [SerializeField] private Color _fogColor = new Color(0.62f, 0.68f, 0.74f);

        private bool _wasFogEnabled;
        private FogMode _previousMode;
        private float _previousDensity;
        private Color _previousColor;

        private float _target;
        private float _current;
        private float _switchesAt;
        private bool _isInBank;

        private void OnEnable()
        {
            // Les réglages du rendu sont ceux de la scène entière et survivent au niveau : ce qui
            // est changé ici doit être rendu en partant, sinon le hub se retrouve dans le brouillard.
            _wasFogEnabled = RenderSettings.fog;
            _previousMode = RenderSettings.fogMode;
            _previousDensity = RenderSettings.fogDensity;
            _previousColor = RenderSettings.fogColor;

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogColor = _fogColor;

            _current = _clearDensity;
            _target = _clearDensity;
            _isInBank = false;
            _switchesAt = Time.time + Random.Range(_clearSecondsMin, _clearSecondsMax);
        }

        private void OnDisable()
        {
            RenderSettings.fog = _wasFogEnabled;
            RenderSettings.fogMode = _previousMode;
            RenderSettings.fogDensity = _previousDensity;
            RenderSettings.fogColor = _previousColor;
        }

        private void Update()
        {
            if (Time.time >= _switchesAt)
            {
                _isInBank = !_isInBank;

                _target = _isInBank ? Random.Range(_bankDensityMin, _bankDensityMax) : _clearDensity;

                _switchesAt = Time.time + (_isInBank
                    ? Random.Range(_bankSecondsMin, _bankSecondsMax)
                    : Random.Range(_clearSecondsMin, _clearSecondsMax));
            }

            // La densité rejoint sa cible au lieu d'y sauter : une brume qui apparaît d'une image à
            // l'autre se lit comme un défaut d'affichage, pas comme un temps qui change.
            float step = Mathf.Abs(_bankDensityMax - _clearDensity) / Mathf.Max(0.01f, _fadeSeconds);
            _current = Mathf.MoveTowards(_current, _target, step * Time.deltaTime);
            RenderSettings.fogDensity = _current;
        }
    }
}
