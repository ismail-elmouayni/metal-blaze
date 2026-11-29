using System;
using UnityEngine;
using UnityEngine.UI;

namespace MetalSlugX.UI
{
    public sealed class PauseMenuView : MonoBehaviour
    {
        [SerializeField] private Button resumeButton, optionsButton, quitButton;

        public event Action ResumeClicked, OptionsClicked, QuitClicked;

        private void OnEnable()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(OnResume);
            if (optionsButton != null) optionsButton.onClick.AddListener(OnOptions);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuit);
            if (resumeButton != null) resumeButton.Select();
        }

        private void OnDisable()
        {
            if (resumeButton != null) resumeButton.onClick.RemoveListener(OnResume);
            if (optionsButton != null) optionsButton.onClick.RemoveListener(OnOptions);
            if (quitButton != null) quitButton.onClick.RemoveListener(OnQuit);
        }

        private void OnResume() => ResumeClicked?.Invoke();
        private void OnOptions() => OptionsClicked?.Invoke();
        private void OnQuit() => QuitClicked?.Invoke();
    }
}
