using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Cameras
{
    /// <summary>On the child "ShakeOffset" holding the Camera: applies shake offsets using unscaled time.</summary>
    public sealed class ScreenShake : MonoBehaviour
    {
        [SerializeField] private CameraShakeEventChannel shakeChannel;

        private readonly ShakeModel _model = new ShakeModel();
        private readonly System.Random _rng = new System.Random();

        private void OnEnable()
        {
            if (shakeChannel != null) shakeChannel.Raised += _model.Add;
        }

        private void OnDisable()
        {
            if (shakeChannel != null) shakeChannel.Raised -= _model.Add;
            transform.localPosition = Vector3.zero;
        }

        private void LateUpdate()
        {
            var o = _model.Sample(Time.unscaledDeltaTime, _rng);
            transform.localPosition = new Vector3(o.x, o.y, 0f);
        }
    }
}
