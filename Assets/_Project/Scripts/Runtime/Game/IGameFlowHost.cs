using System;
using System.Collections.Generic;
using MetalSlugX.Audio;

namespace MetalSlugX.Game
{
    /// <summary>Everything the flow machine asks of the outside world (scene loading, overlays, input, time).</summary>
    public interface IGameFlowHost
    {
        void LoadScene(string sceneName, Action onLoaded);
        void SetGameplayInput(bool on);
        void SetPaused(bool paused);
        void ShowBanner(string text, float seconds);
        void ShowContinue(int seconds, int credits);
        void HideContinue();
        void ShowTally(TallyResult r, float lineInterval);
        void ShowNameEntry();
        void ShowHighScores(IReadOnlyList<HighScoreEntry> e, int highlightRank);
        void ShowGameOver();
        void RespawnPlayer();
        void PlayMusic(AudioCue track);
        void ShowPauseMenu(bool on);
        void HideAllOverlays();
    }
}
