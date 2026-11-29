using MetalSlugX.Core;
using TMPro;
using UnityEngine;

namespace MetalSlugX.UI
{
    /// <summary>Pooled floating world-space score text (0.8 s).</summary>
    public sealed class ScorePopup : PooledObject
    {
        [SerializeField] private TMP_Text label;
        [SerializeField, Min(0.1f)] private float lifetime = 0.8f;
        [SerializeField] private float riseSpeed = 1.5f;

        private float _remaining;

        public void Show(string text)
        {
            if (label != null) label.text = text;
            _remaining = lifetime;
        }

        public override void OnSpawned()
        {
            base.OnSpawned();
            _remaining = lifetime;
        }

        private void Update()
        {
            if (!IsSpawned) return;
            _remaining -= Time.deltaTime;
            transform.position += Vector3.up * (riseSpeed * Time.deltaTime);
            if (_remaining <= 0f) ReturnToPool();
        }
    }
}
