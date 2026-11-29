using System;
using UnityEngine;

namespace MetalSlugX.Game
{
    /// <summary>Plain C# run state: score, lives, credits, prisoners, timer, accuracy.</summary>
    public sealed class GameSession : IGameSession
    {
        private readonly GameRules _rules;
        private readonly ScoringRules _scoring;
        private readonly ExtraLifeTracker _extraLife;
        private readonly AccuracyTracker _accuracy = new AccuracyTracker();
        private bool _timerRunning;

        public GameSession(GameRules rules, ScoringRules scoring)
        {
            _rules = rules;
            _scoring = scoring;
            _extraLife = new ExtraLifeTracker(scoring.ExtraLifeFirst, scoring.ExtraLifeEvery);
            Lives = rules.StartLives;
            Credits = rules.Continues;
        }

        public int Score { get; private set; }
        public int Lives { get; private set; }
        public int Credits { get; private set; }
        public int PrisonersRescued { get; private set; }
        public int RunBestScore { get; private set; }
        public float ElapsedSeconds { get; private set; }
        public int ShotsFired => _accuracy.Shots;
        public int ShotsHit => _accuracy.Hits;
        public int AccuracyPercent => _accuracy.Percent;

        public event Action<int> ScoreChanged;
        public event Action<int> LivesChanged;
        public event Action<int> CreditsChanged;
        public event Action<int> PrisonersChanged;
        public event Action ExtraLifeAwarded;

        public void NewGame()
        {
            Score = 0;
            Lives = _rules.StartLives;
            Credits = _rules.Continues;
            PrisonersRescued = 0;
            ElapsedSeconds = 0f;
            RunBestScore = 0;
            _accuracy.Reset();
            _extraLife.Reset();
            _timerRunning = false;
            RaiseAll();
        }

        public void AddScore(int points)
        {
            if (points == 0) return;
            Score += points;
            ScoreChanged?.Invoke(Score);
            int earned = _extraLife.Update(Score);
            for (int i = 0; i < earned; i++)
            {
                Lives++;
                LivesChanged?.Invoke(Lives);
                ExtraLifeAwarded?.Invoke();
            }
        }

        public void AddLife()
        {
            Lives++;
            LivesChanged?.Invoke(Lives);
            ExtraLifeAwarded?.Invoke();
        }

        /// <summary>Returns true when lives reached 0.</summary>
        public bool LoseLife()
        {
            Lives = Mathf.Max(0, Lives - 1);
            LivesChanged?.Invoke(Lives);
            return Lives == 0;
        }

        public bool TryContinue()
        {
            if (Credits <= 0) return false;
            Credits--;
            RunBestScore = Mathf.Max(RunBestScore, Score);
            Score = 0;
            Lives = _rules.StartLives;
            _extraLife.Reset();
            CreditsChanged?.Invoke(Credits);
            ScoreChanged?.Invoke(Score);
            LivesChanged?.Invoke(Lives);
            return true;
        }

        public void RecordShot() => _accuracy.Shot();
        public void RecordHit() => _accuracy.Hit();

        public void RecordPrisoner()
        {
            PrisonersRescued++;
            PrisonersChanged?.Invoke(PrisonersRescued);
        }

        public void SetTimerRunning(bool running) => _timerRunning = running;

        public void SetFinalScore(int total) => RunBestScore = Mathf.Max(RunBestScore, total);

        public void Tick(float dt)
        {
            if (_timerRunning) ElapsedSeconds += dt;
        }

        private void RaiseAll()
        {
            ScoreChanged?.Invoke(Score);
            LivesChanged?.Invoke(Lives);
            CreditsChanged?.Invoke(Credits);
            PrisonersChanged?.Invoke(PrisonersRescued);
        }
    }
}
