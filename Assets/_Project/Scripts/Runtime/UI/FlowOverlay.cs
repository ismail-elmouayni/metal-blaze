using System;
using System.Collections.Generic;
using MetalSlugX.Game;
using TMPro;
using UnityEngine;

namespace MetalSlugX.UI
{
    /// <summary>Persistent overlay canvas: owns banner, pause, options, continue, tally, name entry and high score views.</summary>
    public sealed class FlowOverlay : MonoBehaviour, IFlowView
    {
        [SerializeField] private BannerView banner;
        [SerializeField] private PauseMenuView pauseMenu;
        [SerializeField] private OptionsView options;
        [SerializeField] private ContinueView continueView;
        [SerializeField] private TallyView tally;
        [SerializeField] private NameEntryView nameEntry;
        [SerializeField] private HighScoreView highScores;
        [SerializeField] private TMP_Text gameOverText;

        public event Action TallyFinished;
        public event Action<string> NameEntered;
        public event Action HighScoresDismissed;
        public event Action ResumeRequested;
        public event Action QuitToTitleRequested;

        private bool _optionsFromPause;

        private void Awake() => HideAll();

        private void OnEnable()
        {
            if (tally != null) tally.Finished += OnTallyFinished;
            if (nameEntry != null) nameEntry.Confirmed += OnNameEntered;
            if (highScores != null) highScores.Dismissed += OnHighScoresDismissed;
            if (pauseMenu != null)
            {
                pauseMenu.ResumeClicked += OnResume;
                pauseMenu.OptionsClicked += OnPauseOptions;
                pauseMenu.QuitClicked += OnQuit;
            }
            if (options != null) options.CloseClicked += OnOptionsClosed;
        }

        private void OnDisable()
        {
            if (tally != null) tally.Finished -= OnTallyFinished;
            if (nameEntry != null) nameEntry.Confirmed -= OnNameEntered;
            if (highScores != null) highScores.Dismissed -= OnHighScoresDismissed;
            if (pauseMenu != null)
            {
                pauseMenu.ResumeClicked -= OnResume;
                pauseMenu.OptionsClicked -= OnPauseOptions;
                pauseMenu.QuitClicked -= OnQuit;
            }
            if (options != null) options.CloseClicked -= OnOptionsClosed;
        }

        private void OnTallyFinished() { if (tally != null) tally.Hide(); TallyFinished?.Invoke(); }
        private void OnNameEntered(string n) { if (nameEntry != null) nameEntry.Hide(); NameEntered?.Invoke(n); }
        private void OnHighScoresDismissed() => HighScoresDismissed?.Invoke();
        private void OnResume() => ResumeRequested?.Invoke();
        private void OnQuit() => QuitToTitleRequested?.Invoke();

        private void OnPauseOptions()
        {
            _optionsFromPause = true;
            if (pauseMenu != null) pauseMenu.gameObject.SetActive(false);
            ShowOptions(true);
        }

        private void OnOptionsClosed()
        {
            ShowOptions(false);
            if (_optionsFromPause && pauseMenu != null) pauseMenu.gameObject.SetActive(true);
            _optionsFromPause = false;
        }

        public void ShowBanner(string text, float seconds) { if (banner != null) banner.Show(text, seconds); }

        public void ShowContinue(int seconds, int credits) { if (continueView != null) continueView.Show(seconds, credits); }
        public void HideContinue() { if (continueView != null) continueView.Hide(); }

        public void ShowTally(TallyResult result, float lineInterval) { if (tally != null) tally.Show(result, lineInterval); }

        public void ShowNameEntry() { if (nameEntry != null) nameEntry.Show(); }

        public void ShowHighScores(IReadOnlyList<HighScoreEntry> entries, int highlightRank)
        {
            if (nameEntry != null) nameEntry.Hide();
            if (highScores != null) highScores.Show(entries, highlightRank);
        }

        public void ShowGameOver()
        {
            if (banner != null) banner.Show("GAME OVER", 3f);
            if (gameOverText != null) gameOverText.gameObject.SetActive(true);
        }

        public void ShowPauseMenu(bool on)
        {
            if (pauseMenu != null) pauseMenu.gameObject.SetActive(on);
            if (!on) { if (options != null) options.gameObject.SetActive(false); _optionsFromPause = false; }
        }

        public void ShowOptions(bool on)
        {
            if (options != null) options.gameObject.SetActive(on);
        }

        public void HideAll()
        {
            if (banner != null) banner.Hide();
            if (pauseMenu != null) pauseMenu.gameObject.SetActive(false);
            if (options != null) options.gameObject.SetActive(false);
            if (continueView != null) continueView.Hide();
            if (tally != null) tally.Hide();
            if (nameEntry != null) nameEntry.Hide();
            if (highScores != null) highScores.Hide();
            if (gameOverText != null) gameOverText.gameObject.SetActive(false);
        }
    }
}
