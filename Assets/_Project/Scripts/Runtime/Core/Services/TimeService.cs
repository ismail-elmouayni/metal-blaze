using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>The only writer of Time.timeScale (pause + hit-stop).</summary>
    // Order -500: timeScale is set before gameplay Update runs.
    [DefaultExecutionOrder(-500)]
    public sealed class TimeService : MonoBehaviour, ITimeService
    {
        [SerializeField] private FloatEventChannel hitStopChannel;

        private readonly TimeScaleModel _model = new TimeScaleModel();

        public bool IsPaused => _model.IsPaused;

        public void SetPaused(bool paused)
        {
            _model.SetPaused(paused);
            Time.timeScale = _model.TimeScale;
        }

        public void HitStop(float seconds)
        {
            _model.HitStop(seconds);
            Time.timeScale = _model.TimeScale;
        }

        private void OnEnable()
        {
            if (hitStopChannel != null) hitStopChannel.Raised += HitStop;
        }

        private void OnDisable()
        {
            if (hitStopChannel != null) hitStopChannel.Raised -= HitStop;
            Time.timeScale = 1f;
        }

        private void Update()
        {
            _model.Tick(Time.unscaledDeltaTime);
            float scale = _model.TimeScale;
            if (!Mathf.Approximately(Time.timeScale, scale)) Time.timeScale = scale;
        }
    }
}
