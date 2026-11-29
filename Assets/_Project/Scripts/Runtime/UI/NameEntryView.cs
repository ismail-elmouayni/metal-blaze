using System;
using MetalSlugX.Core;
using MetalSlugX.Game;
using TMPro;
using UnityEngine;

namespace MetalSlugX.UI
{
    /// <summary>Arcade 3-letter entry driven by Navigate (repeat 0.25 s), Submit and Cancel.</summary>
    public sealed class NameEntryView : MonoBehaviour
    {
        [SerializeField] private TMP_Text[] letters = Array.Empty<TMP_Text>();
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color cursorColor = Color.yellow;
        [SerializeField, Min(0.05f)] private float repeatSeconds = 0.25f;

        private NameEntryModel _model;
        private ISystemInput _input;
        private float _repeat;
        private bool _wasNeutral = true;

        public event Action<string> Confirmed;

        public void Show()
        {
            _model = new NameEntryModel();
            _repeat = 0f;
            gameObject.SetActive(true);
            Refresh();
        }

        public void Hide() => gameObject.SetActive(false);

        private void OnEnable()
        {
            if (ServiceRegistry.TryGet(out _input))
            {
                _input.SubmitPressed += OnSubmit;
                _input.CancelPressed += OnCancel;
            }
        }

        private void OnDisable()
        {
            if (_input == null) return;
            _input.SubmitPressed -= OnSubmit;
            _input.CancelPressed -= OnCancel;
            _input = null;
        }

        private void OnSubmit()
        {
            if (_model == null || _model.IsDone) return;
            _model.Confirm();
            Refresh();
            if (_model.IsDone) Confirmed?.Invoke(_model.Name);
        }

        private void OnCancel()
        {
            if (_model == null || _model.IsDone) return;
            _model.Back();
            Refresh();
        }

        private void Update()
        {
            if (_model == null || _input == null || _model.IsDone) return;
            Vector2 nav = _input.Navigate;
            bool neutral = nav.sqrMagnitude < 0.25f;
            if (neutral) { _wasNeutral = true; _repeat = 0f; return; }

            _repeat -= Time.unscaledDeltaTime;
            if (!_wasNeutral && _repeat > 0f) return;
            _wasNeutral = false;
            _repeat = repeatSeconds;
            if (Mathf.Abs(nav.x) > Mathf.Abs(nav.y)) _model.Move(nav.x > 0f ? 1 : -1);
            else _model.Cycle(nav.y > 0f ? 1 : -1);
            Refresh();
        }

        private void Refresh()
        {
            for (int i = 0; i < letters.Length && i < 3; i++)
            {
                if (letters[i] == null) continue;
                letters[i].text = _model.CharAt(i).ToString();
                letters[i].color = i == _model.Cursor ? cursorColor : normalColor;
            }
        }
    }
}
