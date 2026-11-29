using System;
using System.Collections.Generic;
using MetalSlugX.Game;

namespace MetalSlugX.UI
{
    /// <summary>What the game flow needs from the persistent overlay UI.</summary>
    public interface IFlowView
    {
        event Action TallyFinished;
        event Action<string> NameEntered;
        event Action HighScoresDismissed;
        event Action ResumeRequested;
        event Action QuitToTitleRequested;

        void ShowBanner(string text, float seconds);
        void ShowContinue(int seconds, int credits);
        void HideContinue();
        void ShowTally(TallyResult result, float lineInterval);
        void ShowNameEntry();
        void ShowHighScores(IReadOnlyList<HighScoreEntry> entries, int highlightRank);
        void ShowGameOver();
        void ShowPauseMenu(bool on);
        void ShowOptions(bool on);
        void HideAll();
    }
}
