using MetalSlugX.Core;
using TMPro;
using UnityEngine;

namespace MetalSlugX.UI
{
    /// <summary>"GO ->" arrow: blinks 3 s at 4 Hz after an encounter is cleared; hidden while one is locked.</summary>
    public sealed class GoArrowView : MonoBehaviour
    {
        [SerializeField] private VoidEventChannel encounterCleared, encounterLocked;
        [SerializeField] private GameObject arrow;
        [SerializeField, Min(0.1f)] private float duration = 3f;
        [SerializeField, Min(0.5f)] private float blinkHz = 4f;

        private float _remaining;
        private float _phase;

        public bool IsShowing => _remaining > 0f;

        private void OnEnable()
        {
            if (encounterCleared != null) encounterCleared.Raised += Show;
            if (encounterLocked != null) encounterLocked.Raised += Hide;
            if (arrow != null) arrow.SetActive(false);
        }

        private void OnDisable()
        {
            if (encounterCleared != null) encounterCleared.Raised -= Show;
            if (encounterLocked != null) encounterLocked.Raised -= Hide;
        }

        private void Show()
        {
            _remaining = duration;
            _phase = 0f;
            if (arrow != null) arrow.SetActive(true);
        }

        private void Hide()
        {
            _remaining = 0f;
            if (arrow != null) arrow.SetActive(false);
        }

        private void Update()
        {
            if (_remaining <= 0f) return;
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f) { Hide(); return; }
            _phase += Time.deltaTime * blinkHz * 2f;
            if (arrow != null) arrow.SetActive(((int)_phase & 1) == 0);
        }
    }
}
