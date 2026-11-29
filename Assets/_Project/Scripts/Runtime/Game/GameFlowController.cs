using System;
using System.Collections.Generic;
using MetalSlugX.Audio;
using MetalSlugX.Core;
using MetalSlugX.Level;
using MetalSlugX.Player;
using MetalSlugX.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MetalSlugX.Game
{
    /// <summary>Owns the <see cref="GameFlowMachine"/> and implements its host: scene loading, input, time, audio, overlays.</summary>
    // Order -900: reacts to input before gameplay in the same frame.
    [DefaultExecutionOrder(-900)]
    public sealed class GameFlowController : MonoBehaviour, IGameFlowHost
    {
        [SerializeField] private GameRules rules;
        [SerializeField] private ScoringRules scoring;
        [SerializeField] private MissionData mission;
        [SerializeField] private FlowOverlay overlay;
        [SerializeField] private VoidEventChannel playerDied, bossDefeated;
        [SerializeField] private string titleSceneName = "Title";

        private GameFlowMachine _machine;
        private IFlowView _view;
        private ISystemInput _input;
        private IPlayerInput _playerInput;
        private ITimeService _time;
        private ISceneLoader _loader;
        private IAudioService _audio;
        private IGameSession _session;
        private bool _subscribed;

        public GameFlowMachine Machine => _machine;
        public GameFlowState State => _machine != null ? _machine.State : GameFlowState.Boot;

        /// <summary>Raised when the flow wants the stage to put the player back (after death or continue).</summary>
        public event Action PlayerRespawnRequested;

        private void Awake()
        {
            ServiceRegistry.Register(this);
        }

        private void OnDestroy() => ServiceRegistry.Unregister(this);

        private void Start()
        {
            ServiceRegistry.TryGet(out _input);
            ServiceRegistry.TryGet(out _playerInput);
            ServiceRegistry.TryGet(out _time);
            ServiceRegistry.TryGet(out _loader);
            ServiceRegistry.TryGet(out _audio);
            ServiceRegistry.TryGet(out _session);
            ServiceRegistry.TryGet<IHighScoreStore>(out var store);
            _view = overlay;

            if (rules == null || scoring == null || mission == null || _session == null || store == null)
            {
                Debug.LogError("GameFlowController: missing rules/scoring/mission or session/store services.", this);
                enabled = false;
                return;
            }
            var concrete = _session as GameSession;
            if (concrete == null)
            {
                Debug.LogError("GameFlowController: the registered IGameSession is not a GameSession; flow disabled.", this);
                enabled = false;
                return;
            }
            _machine = new GameFlowMachine(this, concrete, store, rules, scoring, mission);
            Subscribe();

            if (SceneManager.GetActiveScene().name == titleSceneName) _machine.EnterTitle();
        }

        private void Subscribe()
        {
            if (_subscribed) return;
            _subscribed = true;
            if (_input != null)
            {
                _input.StartPressed += _machine.OnStartPressed;
                _input.PausePressed += _machine.OnPausePressed;
                _input.CancelPressed += _machine.OnCancelPressed;
                _input.GamepadLost += _machine.OnGamepadLost;
            }
            if (playerDied != null) playerDied.Raised += _machine.OnPlayerDied;
            if (bossDefeated != null) bossDefeated.Raised += OnBossDefeated;
            if (_view != null)
            {
                _view.TallyFinished += _machine.OnTallyFinished;
                _view.NameEntered += _machine.OnNameEntered;
                _view.HighScoresDismissed += _machine.OnHighScoresDismissed;
                _view.ResumeRequested += _machine.OnPausePressed;
                _view.QuitToTitleRequested += _machine.OnMenuQuitToTitle;
            }
        }

        private void Unsubscribe()
        {
            if (!_subscribed) return;
            _subscribed = false;
            if (_input != null)
            {
                _input.StartPressed -= _machine.OnStartPressed;
                _input.PausePressed -= _machine.OnPausePressed;
                _input.CancelPressed -= _machine.OnCancelPressed;
                _input.GamepadLost -= _machine.OnGamepadLost;
            }
            if (playerDied != null) playerDied.Raised -= _machine.OnPlayerDied;
            if (bossDefeated != null) bossDefeated.Raised -= OnBossDefeated;
            if (_view != null)
            {
                _view.TallyFinished -= _machine.OnTallyFinished;
                _view.NameEntered -= _machine.OnNameEntered;
                _view.HighScoresDismissed -= _machine.OnHighScoresDismissed;
                _view.ResumeRequested -= _machine.OnPausePressed;
                _view.QuitToTitleRequested -= _machine.OnMenuQuitToTitle;
            }
        }

        private void OnDisable()
        {
            if (_machine != null) Unsubscribe();
        }

        private void OnEnable()
        {
            if (_machine != null) Subscribe();
        }

        private void Update() => _machine?.Tick(Time.unscaledDeltaTime);

        private void OnBossDefeated()
        {
            int grenades = ServiceRegistry.TryGet<PlayerCombat>(out var combat) && combat.Loadout != null ? combat.Loadout.Grenades : 0;
            _machine.OnBossDefeated(grenades);
        }

        /// <summary>Called by StageDirector once the stage scene is ready.</summary>
        public void OnStageReady(IStageContext stage) => _machine?.OnStageReady();

        // ---- title menu entry points ---------------------------------------------------------------------
        public void StartGameFromMenu() => _machine?.OnMenuStartGame();
        public void ShowHighScoresFromMenu() => _machine?.OnMenuShowHighScores();
        public void ShowOptions(bool on) { if (UnityRef.IsAlive(_view)) _view.ShowOptions(on); }

        public void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---- IGameFlowHost -------------------------------------------------------------------------------
        public void LoadScene(string sceneName, Action onLoaded) { if (UnityRef.IsAlive(_loader)) _loader.Load(sceneName, onLoaded); }
        public void SetGameplayInput(bool on) { if (UnityRef.IsAlive(_playerInput)) _playerInput.Enabled = on; }

        public void SetPaused(bool paused)
        {
            if (UnityRef.IsAlive(_time)) _time.SetPaused(paused);
            if (UnityRef.IsAlive(_audio)) _audio.SetDuck(paused ? rules.PauseDuck : 1f);
        }

        public void ShowBanner(string text, float seconds) { if (UnityRef.IsAlive(_view)) _view.ShowBanner(text, seconds); }
        public void ShowContinue(int seconds, int credits) { if (UnityRef.IsAlive(_view)) _view.ShowContinue(seconds, credits); }
        public void HideContinue() { if (UnityRef.IsAlive(_view)) _view.HideContinue(); }
        public void ShowTally(TallyResult r, float lineInterval) { if (UnityRef.IsAlive(_view)) _view.ShowTally(r, lineInterval); }
        public void ShowNameEntry() { if (UnityRef.IsAlive(_view)) _view.ShowNameEntry(); }
        public void ShowHighScores(IReadOnlyList<HighScoreEntry> e, int highlightRank) { if (UnityRef.IsAlive(_view)) _view.ShowHighScores(e, highlightRank); }
        public void ShowGameOver() { if (UnityRef.IsAlive(_view)) _view.ShowGameOver(); }
        public void RespawnPlayer() => PlayerRespawnRequested?.Invoke();
        public void PlayMusic(AudioCue track) { if (track != null && UnityRef.IsAlive(_audio)) _audio.PlayMusic(track); }
        public void ShowPauseMenu(bool on) { if (UnityRef.IsAlive(_view)) _view.ShowPauseMenu(on); }
        public void HideAllOverlays() { if (UnityRef.IsAlive(_view)) _view.HideAll(); }
    }
}
