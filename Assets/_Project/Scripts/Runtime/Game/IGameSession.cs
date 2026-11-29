using System;

namespace MetalSlugX.Game
{
    public interface IGameSession
    {
        int Score { get; }
        int Lives { get; }
        int Credits { get; }
        int PrisonersRescued { get; }
        int RunBestScore { get; }
        float ElapsedSeconds { get; }
        int ShotsFired { get; }
        int ShotsHit { get; }
        int AccuracyPercent { get; }

        event Action<int> ScoreChanged;
        event Action<int> LivesChanged;
        event Action<int> CreditsChanged;
        event Action<int> PrisonersChanged;
        event Action ExtraLifeAwarded;

        void AddScore(int points);
        void AddLife();
        void RecordShot();
        void RecordHit();
        void RecordPrisoner();
        void Tick(float dt);
    }
}
