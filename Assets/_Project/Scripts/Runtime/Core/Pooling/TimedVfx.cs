using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>Pooled visual effect that releases itself after a duration.</summary>
    public sealed class TimedVfx : PooledObject
    {
        [SerializeField, Min(0.01f)] private float duration = 0.5f;

        private float _remaining;

        public override void OnSpawned()
        {
            base.OnSpawned();
            _remaining = duration;
        }

        /// <summary>Overrides the remaining lifetime (e.g. shell marker shown for a custom time).</summary>
        public void Play(float seconds) => _remaining = seconds;

        private void Update()
        {
            if (!IsSpawned) return;
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f) ReturnToPool();
        }
    }
}
