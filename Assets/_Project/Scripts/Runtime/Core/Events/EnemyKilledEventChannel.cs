using UnityEngine;

namespace MetalSlugX.Core
{
    [CreateAssetMenu(menuName = "MetalSlugX/Events/Enemy Killed Event")]
    public sealed class EnemyKilledEventChannel : EventChannel<EnemyKilledEvent> { }
}
