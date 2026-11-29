using MetalSlugX.Audio;
using MetalSlugX.Core;
using MetalSlugX.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MetalSlugX.UI
{
    /// <summary>Title: blinking PRESS START; first Start inserts a coin and shows the menu.</summary>
    public sealed class TitleScreenView : MonoBehaviour
    {
        [SerializeField] private TMP_Text pressStartText;
        [SerializeField] private TMP_Text creditsText;
        [SerializeField] private GameObject menuRoot;
        [SerializeField] private Button startButton, optionsButton, highScoresButton, quitButton;
        [SerializeField] private AudioCueEventChannel sfx;
        [SerializeField] private AudioCue coinCue;
        [SerializeField, Min(0.5f)] private float blinkHz = 2f;

        private ISystemInput _input;
        private GameFlowController _flow;
        private bool _menuShown;

        private void Start()
        {
            ServiceRegistry.TryGet(out _flow);
            if (menuRoot != null) menuRoot.SetActive(false);
            if (creditsText != null) creditsText.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (ServiceRegistry.TryGet(out _input)) _input.StartPressed += OnStart;
            if (startButton != null) startButton.onClick.AddListener(OnStartGame);
            if (optionsButton != null) optionsButton.onClick.AddListener(OnOptions);
            if (highScoresButton != null) highScoresButton.onClick.AddListener(OnHighScores);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuit);
        }

        private void OnDisable()
        {
            if (_input != null) { _input.StartPressed -= OnStart; _input = null; }
            if (startButton != null) startButton.onClick.RemoveListener(OnStartGame);
            if (optionsButton != null) optionsButton.onClick.RemoveListener(OnOptions);
            if (highScoresButton != null) highScoresButton.onClick.RemoveListener(OnHighScores);
            if (quitButton != null) quitButton.onClick.RemoveListener(OnQuit);
        }

        private void OnStart()
        {
            if (_menuShown) return;
            if (_flow != null && _flow.State != GameFlowState.Title) return;
            _menuShown = true;
            if (sfx != null) sfx.Play(coinCue, Vector2.zero);
            if (pressStartText != null) pressStartText.gameObject.SetActive(false);
            if (menuRoot != null) menuRoot.SetActive(true);
            if (startButton != null) startButton.Select();
            if (creditsText != null && ServiceRegistry.TryGet<IGameSession>(out var s))
            {
                creditsText.gameObject.SetActive(true);
                creditsText.text = "CREDITS " + s.Credits.ToString("00");
            }
        }

        private void OnStartGame() { if (_flow != null) _flow.StartGameFromMenu(); }
        private void OnOptions() { if (_flow != null) _flow.ShowOptions(true); }
        private void OnHighScores() { if (_flow != null) _flow.ShowHighScoresFromMenu(); }
        private void OnQuit() { if (_flow != null) _flow.QuitGame(); }

        private void Update()
        {
            if (_menuShown || pressStartText == null) return;
            pressStartText.enabled = ((int)(Time.unscaledTime * blinkHz * 2f) & 1) == 0;
        }
    }
}
