using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>Toggles child sprite renderers on and off (invulnerability blink). Scaled time.</summary>
    public sealed class BlinkEffect : MonoBehaviour
    {
        private SpriteRenderer[] _renderers;
        private float _remaining;
        private float _hz = 15f;
        private float _phase;

        private void Awake() => _renderers = GetComponentsInChildren<SpriteRenderer>(true);

        public void Blink(float seconds, float hz = 15f)
        {
            _remaining = seconds;
            _hz = Mathf.Max(1f, hz);
            _phase = 0f;
        }

        public void Stop()
        {
            _remaining = 0f;
            SetVisible(true);
        }

        private void Update()
        {
            if (_remaining <= 0f) return;
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f) { SetVisible(true); return; }
            _phase += Time.deltaTime * _hz;
            SetVisible(((int)_phase & 1) == 0);
        }

        private void OnDisable() => SetVisible(true);

        private void SetVisible(bool v)
        {
            if (_renderers == null) return;
            for (int i = 0; i < _renderers.Length; i++) if (_renderers[i] != null) _renderers[i].enabled = v;
        }
    }
}
