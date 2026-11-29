using UnityEngine;

namespace MetalSlugX.Core
{
    [CreateAssetMenu(menuName = "MetalSlugX/Events/Camera Shake Event")]
    public sealed class CameraShakeEventChannel : EventChannel<ShakeRequest> { }
}
