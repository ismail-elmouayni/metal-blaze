using System;
using MetalSlugX.Core;
using MetalSlugX.Game;
using TMPro;
using UnityEngine;

namespace MetalSlugX.UI
{
    /// <summary>Results lines revealed one by one (unscaled time). Submit/Start skips; finishes after a short hold.</summary>
    public sealed class TallyView : MonoBehaviour
    {
        [SerializeField] private TMP_Text[] lines = Array.Empty<TMP_Text>(); // score, prisoners, accuracy, time, grenades, total
        [SerializeField, Min(0f)] private float holdSeconds = 2f;

        private ISystemInput _input;
        private float _interval;
        private float _timer;
        private int _shown;
        private float _hold;
        private bool _finished;

        public event Action Finished;

        public void Show(TallyResult r, float lineInterval)
        {
            gameObject.SetActive(true);
            Set(0, "SCORE", r.Score);
            Set(1, "PRISONERS", r.PrisonerBonus);
            Set(2, "ACCURACY", r.AccuracyBonus);
            Set(3, "TIME", r.TimeBonus);
            Set(4, "GRENADES", r.GrenadeBonus);
            Set(5, "TOTAL", r.Total);
            for (int i = 0; i < lines.Length; i++) if (lines[i] != null) lines[i].gameObject.SetActive(false);
            _interval = lineInterval;
            _timer = 0f;
            _shown = 0;
            _hold = 0f;
            _finished = false;
        }

        public void Hide() => gameObject.SetActive(false);

        private void Set(int i, string label, int value)
        {
            if (i < lines.Length && lines[i] != null) lines[i].text = label + "  " + value;
        }

        private void OnEnable()
        {
            if (ServiceRegistry.TryGet(out _input))
            {
                _input.SubmitPressed += OnSkip;
                _input.StartPressed += OnSkip;
            }
        }

        private void OnDisable()
        {
            if (_input == null) return;
            _input.SubmitPressed -= OnSkip;
            _input.StartPressed -= OnSkip;
            _input = null;
        }

        private void OnSkip()
        {
            if (_finished) return;
            if (_shown < lines.Length) RevealAll();
            else Finish();
        }

        private void RevealAll()
        {
            for (int i = 0; i < lines.Length; i++) if (lines[i] != null) lines[i].gameObject.SetActive(true);
            _shown = lines.Length;
        }

        private void Finish()
        {
            _finished = true;
            Finished?.Invoke();
        }

        private void Update()
        {
            if (_finished) return;
            float dt = Time.unscaledDeltaTime;
            if (_shown < lines.Length)
            {
                _timer += dt;
                while (_timer >= _interval && _shown < lines.Length)
                {
                    _timer -= _interval;
                    if (lines[_shown] != null) lines[_shown].gameObject.SetActive(true);
                    _shown++;
                }
            }
            else
            {
                _hold += dt;
                if (_hold >= holdSeconds) Finish();
            }
        }
    }
}
