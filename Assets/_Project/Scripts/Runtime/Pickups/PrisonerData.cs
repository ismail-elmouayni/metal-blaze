using UnityEngine;

namespace MetalSlugX.Pickups
{
    [CreateAssetMenu(menuName = "MetalSlugX/Pickups/Prisoner Data")]
    public sealed class PrisonerData : ScriptableObject
    {
        [SerializeField] private string displayName = "Prisoner";
        [SerializeField] private PickupData drop;
        [SerializeField, Min(0)] private int points = 500;
        [SerializeField, Min(0f)] private float saluteSeconds = 1f;
        [SerializeField, Min(0f)] private float leaveSeconds = 2f;
        [SerializeField, Min(0f)] private float leaveSpeed = 4f;
        [SerializeField] private AnimatorOverrideController visualOverride;

        public string DisplayName => displayName;
        public PickupData Drop => drop;
        public int Points => points;
        public float SaluteSeconds => saluteSeconds;
        public float LeaveSeconds => leaveSeconds;
        public float LeaveSpeed => leaveSpeed;
        public AnimatorOverrideController VisualOverride => visualOverride;
    }
}
