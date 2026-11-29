using MetalSlugX.Audio;
using MetalSlugX.Game;
using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>Persistent root: registers all cross-scene services.</summary>
    // Order -1000: services must be registered before any scene object runs.
    [DefaultExecutionOrder(-1000)]
    public sealed class SystemsRoot : MonoBehaviour
    {
        [SerializeField] private GameRules rules;
        [SerializeField] private ScoringRules scoring;

        private TimeService _time;
        private SceneLoader _loader;
        private InputReader _input;
        private AudioService _audio;
        private GameSession _session;
        private PlayerPrefsHighScoreStore _highScores;
        private PlayerPrefsSettingsStore _settings;

        public static SystemsRoot Instance { get; private set; }

        public IGameSession Session => _session;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;

            _time = GetComponentInChildren<TimeService>(true);
            _loader = GetComponentInChildren<SceneLoader>(true);
            _input = GetComponentInChildren<InputReader>(true);
            _audio = GetComponentInChildren<AudioService>(true);

            if (rules == null || scoring == null)
                Debug.LogError("SystemsRoot: GameRules / ScoringRules not assigned.", this);
            else
            {
                _session = new GameSession(rules, scoring);
                _highScores = new PlayerPrefsHighScoreStore(capacity: rules.HighScoreCapacity);
                ServiceRegistry.Register<IGameSession>(_session);
                ServiceRegistry.Register<IHighScoreStore>(_highScores);
            }

            _settings = new PlayerPrefsSettingsStore();
            ServiceRegistry.Register<ISettingsStore>(_settings);
            if (_time != null) ServiceRegistry.Register<ITimeService>(_time);
            if (_loader != null) ServiceRegistry.Register<ISceneLoader>(_loader);
            if (_input != null)
            {
                ServiceRegistry.Register<IPlayerInput>(_input);
                ServiceRegistry.Register<ISystemInput>(_input);
            }
            if (_audio != null) ServiceRegistry.Register<IAudioService>(_audio);
        }

        private void OnDestroy()
        {
            if (Instance != this) return;
            Instance = null;
            if (_session != null) ServiceRegistry.Unregister<IGameSession>(_session);
            if (_highScores != null) ServiceRegistry.Unregister<IHighScoreStore>(_highScores);
            ServiceRegistry.Unregister<ISettingsStore>(_settings);
            if (_time != null) ServiceRegistry.Unregister<ITimeService>(_time);
            if (_loader != null) ServiceRegistry.Unregister<ISceneLoader>(_loader);
            if (_input != null)
            {
                ServiceRegistry.Unregister<IPlayerInput>(_input);
                ServiceRegistry.Unregister<ISystemInput>(_input);
            }
            if (_audio != null) ServiceRegistry.Unregister<IAudioService>(_audio);
        }

        /// <summary>PlayMode tests: destroys the Systems root and clears all services.</summary>
        public static void DestroyForTests()
        {
            if (Instance != null)
            {
                var go = Instance.gameObject;
                Instance = null;
                if (Application.isPlaying) Destroy(go);
                else DestroyImmediate(go);
            }
            ServiceRegistry.Clear();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Instance = null;
    }
}
