using UnityEngine;

namespace MetalSlugX.Player
{
    [CreateAssetMenu(menuName = "MetalSlugX/Player/Player Data")]
    public sealed class PlayerData : ScriptableObject
    {
        [SerializeField, Range(1f, 12f)] private float runSpeed = 5f;
        [SerializeField, Range(5f, 25f)] private float jumpVelocity = 14f;
        [SerializeField, Range(10f, 80f)] private float gravity = 35f;
        [SerializeField, Range(0f, 1f)] private float jumpCutMultiplier = 0.5f;
        [SerializeField, Range(0f, 0.3f)] private float coyoteTime = 0.10f;
        [SerializeField, Range(0f, 0.3f)] private float jumpBuffer = 0.12f;
        [SerializeField, Range(5f, 40f)] private float maxFallSpeed = 20f;
        [SerializeField] private Vector2 standingSize = new Vector2(0.7f, 1.4f);
        [SerializeField] private Vector2 crouchSize = new Vector2(0.7f, 0.9f);
        [SerializeField, Range(0f, 5f)] private float respawnInvulnerability = 2.5f;
        [SerializeField, Range(0.5f, 3f)] private float deathDuration = 1.2f;
        [SerializeField, Range(0f, 1f)] private float walkInDuration = 0.4f;
        [SerializeField] private float meleeRange = 1f;
        [SerializeField] private float meleeDamage = 3f;
        [SerializeField] private float meleeDuration = 0.3f;
        [SerializeField, Min(0)] private int startGrenades = 10;
        [SerializeField, Min(1)] private int grenadeCap = 20;
        [SerializeField] private AnimatorOverrideController visualOverride;

        public float RunSpeed => runSpeed;
        public float JumpVelocity => jumpVelocity;
        public float Gravity => gravity;
        public float JumpCutMultiplier => jumpCutMultiplier;
        public float CoyoteTime => coyoteTime;
        public float JumpBuffer => jumpBuffer;
        public float MaxFallSpeed => maxFallSpeed;
        public Vector2 StandingSize => standingSize;
        public Vector2 CrouchSize => crouchSize;
        public float RespawnInvulnerability => respawnInvulnerability;
        public float DeathDuration => deathDuration;
        public float WalkInDuration => walkInDuration;
        public float MeleeRange => meleeRange;
        public float MeleeDamage => meleeDamage;
        public float MeleeDuration => meleeDuration;
        public int StartGrenades => startGrenades;
        public int GrenadeCap => grenadeCap;
        public AnimatorOverrideController VisualOverride => visualOverride;
    }
}
