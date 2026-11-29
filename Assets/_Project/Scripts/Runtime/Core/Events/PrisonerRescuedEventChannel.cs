using UnityEngine;

namespace MetalSlugX.Core
{
    [CreateAssetMenu(menuName = "MetalSlugX/Events/Prisoner Rescued Event")]
    public sealed class PrisonerRescuedEventChannel : EventChannel<PrisonerRescuedEvent> { }
}
