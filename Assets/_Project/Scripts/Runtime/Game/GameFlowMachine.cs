using MetalSlugX.Level;

namespace MetalSlugX.Game
{
    /// <summary>The whole arcade shell (title, stage, continue, results, high scores) as a plain C# state machine.</summary>
    public sealed class GameFlowMachine
    {
        private enum IntroPhase : byte { Mission, Go }

        private readonly IGameFlowHost _host;
        private readonly GameSession _session;
        private readonly IHighScoreStore _store;
        private readonly GameRules _rules;
        private readonly ScoringRules _scoring;
        private readonly MissionData _mission;
        private readonly System.Action _noop = () => { };

        private float _timer;
        private IntroPhase _introPhase;
        private ContinueModel _continue;
        private int _lastContinueSeconds = -1;
        private int _grenadesLeft;
        private TallyResult _tally;
        private bool _returnToTitleScene;

        public GameFlowMachine(IGameFlowHost host, GameSession session, IHighScoreStore store, GameRules rules,
            ScoringRules scoring, MissionData mission)
        {
            _host = host;
            _session = session;
            _store = store;
            _rules = rules;
            _scoring = scoring;
            _mission = mission;
            State = GameFlowState.Boot;
        }

        public GameFlowState State { get; private set; }

        public void EnterTitle()
        {
            State = GameFlowState.Title;
            _host.SetPaused(false);
            _host.HideAllOverlays();
            _host.SetGameplayInput(false);
            _host.PlayMusic(_rules.TitleMusic);
        }

        public void Tick(float unscaledDt)
        {
            switch (State)
            {
                case GameFlowState.Boot:
                    EnterTitle();
                    break;
                case GameFlowState.MissionIntro:
                    if (Elapsed(unscaledDt)) AdvanceIntro();
                    break;
                case GameFlowState.PlayerDown:
                    if (Elapsed(unscaledDt)) EndPlayerDown();
                    break;
                case GameFlowState.ContinuePrompt:
                    TickContinue(unscaledDt);
                    break;
                case GameFlowState.BossDefeatedFreeze:
                    if (Elapsed(unscaledDt)) BeginMissionComplete();
                    break;
                case GameFlowState.MissionComplete:
                    if (Elapsed(unscaledDt)) BeginTally();
                    break;
                case GameFlowState.GameOver:
                    if (Elapsed(unscaledDt)) EndGameOver();
                    break;
                case GameFlowState.HighScores:
                    if (Elapsed(unscaledDt)) LeaveHighScores();
                    break;
            }
        }

        private bool Elapsed(float dt)
        {
            if (_timer <= 0f) return false;
            _timer -= dt;
            return _timer <= 0f;
        }

        // ---- inputs --------------------------------------------------------------------------------------

        public void OnStartPressed()
        {
            switch (State)
            {
                case GameFlowState.ContinuePrompt:
                    if (_session.TryContinue())
                    {
                        _host.HideContinue();
                        _host.SetPaused(false);
                        _host.RespawnPlayer();
                        _host.SetGameplayInput(true);
                        State = GameFlowState.Playing;
                    }
                    break;
                case GameFlowState.HighScores:
                    LeaveHighScores();
                    break;
            }
        }

        public void OnPausePressed()
        {
            if (State == GameFlowState.Playing) Pause();
            else if (State == GameFlowState.Paused) Resume();
        }

        public void OnCancelPressed()
        {
            if (State == GameFlowState.Paused) Resume();
        }

        public void OnGamepadLost()
        {
            if (State == GameFlowState.Playing) Pause();
        }

        public void OnMenuStartGame()
        {
            if (State != GameFlowState.Title) return;
            _session.NewGame();
            _host.HideAllOverlays();
            State = GameFlowState.LoadingStage;
            _host.LoadScene(_mission.SceneName, _noop);
        }

        public void OnMenuShowHighScores()
        {
            if (State != GameFlowState.Title) return;
            State = GameFlowState.HighScores;
            _returnToTitleScene = false;
            _timer = 0f;
            _host.ShowHighScores(_store.Load().Entries, -1);
        }

        public void OnMenuQuitToTitle()
        {
            if (State != GameFlowState.Paused && State != GameFlowState.ContinuePrompt) return;
            _host.SetPaused(false);
            _host.ShowPauseMenu(false);
            _host.HideContinue();
            _host.HideAllOverlays();
            _host.SetGameplayInput(false);
            State = GameFlowState.Title;
            _host.PlayMusic(_rules.TitleMusic);
            _host.LoadScene(_rules.TitleSceneName, _noop);
        }

        public void OnStageReady()
        {
            if (State == GameFlowState.Boot || State == GameFlowState.Title)
                _session.NewGame();
            else if (State != GameFlowState.LoadingStage)
                return;

            State = GameFlowState.MissionIntro;
            _introPhase = IntroPhase.Mission;
            _host.SetGameplayInput(false);
            _host.PlayMusic(_mission.Music);
            _host.ShowBanner(_mission.DisplayName, _rules.MissionBanner);
            _timer = _rules.MissionBanner;
            if (_timer <= 0f) AdvanceIntro();
        }

        public void OnPlayerDied()
        {
            if (State == GameFlowState.Playing)
            {
                _session.LoseLife();
                State = GameFlowState.PlayerDown;
                _timer = _rules.PlayerDownSeconds;
                if (_timer <= 0f) EndPlayerDown();
            }
            else if (State == GameFlowState.BossDefeatedFreeze)
            {
                _session.LoseLife(); // costs a life but never opens the continue prompt
            }
        }

        public void OnBossDefeated(int grenadesLeft)
        {
            if (State != GameFlowState.Playing && State != GameFlowState.PlayerDown && State != GameFlowState.Paused) return;
            if (State == GameFlowState.Paused)
            {
                _host.ShowPauseMenu(false);
                _host.SetPaused(false);
            }
            _grenadesLeft = grenadesLeft;
            _session.SetTimerRunning(false);
            _host.SetGameplayInput(false);
            State = GameFlowState.BossDefeatedFreeze;
            _timer = _rules.BossDefeatFreeze;
            if (_timer <= 0f) BeginMissionComplete();
        }

        public void OnTallyFinished()
        {
            if (State != GameFlowState.Tally) return;
            _session.SetFinalScore(_tally.Total);
            GoToScoreEntryOrTable();
        }

        public void OnNameEntered(string name)
        {
            if (State != GameFlowState.NameEntry) return;
            var table = _store.Load();
            int rank = table.Insert(new HighScoreEntry(name, _session.RunBestScore));
            _store.Save(table);
            ShowHighScores(table, rank, true);
        }

        public void OnHighScoresDismissed()
        {
            if (State == GameFlowState.HighScores) LeaveHighScores();
        }

        // ---- transitions ---------------------------------------------------------------------------------

        private void Pause()
        {
            State = GameFlowState.Paused;
            _host.SetGameplayInput(false);
            _host.SetPaused(true);
            _host.ShowPauseMenu(true);
        }

        private void Resume()
        {
            _host.ShowPauseMenu(false);
            _host.SetPaused(false);
            _host.SetGameplayInput(true);
            State = GameFlowState.Playing;
        }

        private void AdvanceIntro()
        {
            if (_introPhase == IntroPhase.Mission)
            {
                _introPhase = IntroPhase.Go;
                _host.ShowBanner("GO!", _rules.GoBanner);
                _timer = _rules.GoBanner;
                if (_timer > 0f) return;
            }
            State = GameFlowState.Playing;
            _host.SetGameplayInput(true);
            _session.SetTimerRunning(true);
        }

        private void EndPlayerDown()
        {
            if (_session.Lives > 0)
            {
                _host.RespawnPlayer();
                State = GameFlowState.Playing;
                return;
            }
            if (_session.Credits <= 0)
            {
                BeginGameOver();
                return;
            }
            State = GameFlowState.ContinuePrompt;
            _continue = new ContinueModel(_rules.ContinueSeconds);
            _lastContinueSeconds = _continue.SecondsLeft;
            _host.SetPaused(true);
            _host.ShowContinue(_lastContinueSeconds, _session.Credits);
        }

        private void TickContinue(float dt)
        {
            _continue.Tick(dt);
            if (_continue.Expired)
            {
                _host.HideContinue();
                _host.SetPaused(false);
                BeginGameOver();
                return;
            }
            if (_continue.SecondsLeft != _lastContinueSeconds)
            {
                _lastContinueSeconds = _continue.SecondsLeft;
                _host.ShowContinue(_lastContinueSeconds, _session.Credits);
            }
        }

        private void BeginGameOver()
        {
            State = GameFlowState.GameOver;
            _session.SetTimerRunning(false);
            _host.SetGameplayInput(false);
            _host.ShowGameOver();
            _timer = _rules.GameOverSeconds;
            if (_timer <= 0f) EndGameOver();
        }

        private void EndGameOver()
        {
            _session.SetFinalScore(_session.Score);
            GoToScoreEntryOrTable();
        }

        private void BeginMissionComplete()
        {
            State = GameFlowState.MissionComplete;
            _host.ShowBanner("MISSION COMPLETE", _rules.MissionCompleteBanner);
            _timer = _rules.MissionCompleteBanner;
            if (_timer <= 0f) BeginTally();
        }

        private void BeginTally()
        {
            State = GameFlowState.Tally;
            _timer = 0f;
            _tally = TallyCalculator.Compute(_session.Score, _session.PrisonersRescued, _session.AccuracyPercent,
                _session.ElapsedSeconds, _grenadesLeft, _scoring);
            _host.PlayMusic(_rules.ResultsMusic);
            _host.ShowTally(_tally, _rules.TallyLineInterval);
        }

        private void GoToScoreEntryOrTable()
        {
            var table = _store.Load();
            if (table.Qualifies(_session.RunBestScore))
            {
                State = GameFlowState.NameEntry;
                _timer = 0f;
                _host.ShowNameEntry();
            }
            else
            {
                ShowHighScores(table, -1, true);
            }
        }

        private void ShowHighScores(HighScoreTable table, int rank, bool returnToTitleScene)
        {
            State = GameFlowState.HighScores;
            _returnToTitleScene = returnToTitleScene;
            _timer = _rules.HighScoreShowSeconds;
            _host.ShowHighScores(table.Entries, rank);
        }

        private void LeaveHighScores()
        {
            _host.HideAllOverlays();
            State = GameFlowState.Title;
            _timer = 0f;
            _host.PlayMusic(_rules.TitleMusic);
            if (_returnToTitleScene) _host.LoadScene(_rules.TitleSceneName, _noop);
        }
    }
}
