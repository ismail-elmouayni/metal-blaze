using UnityEngine;

namespace MetalSlugX.Core
{
    public static class AnimParams
    {
        public static readonly int Speed = Animator.StringToHash("Speed");
        public static readonly int Grounded = Animator.StringToHash("Grounded");
        public static readonly int VelocityY = Animator.StringToHash("VelocityY");
        public static readonly int Crouch = Animator.StringToHash("Crouch");
        public static readonly int Aim = Animator.StringToHash("Aim");
        public static readonly int Fire = Animator.StringToHash("Fire");
        public static readonly int Melee = Animator.StringToHash("Melee");
        public static readonly int Throw = Animator.StringToHash("Throw");
        public static readonly int Land = Animator.StringToHash("Land");
        public static readonly int Telegraph = Animator.StringToHash("Telegraph");
        public static readonly int Attack = Animator.StringToHash("Attack");
        public static readonly int AttackId = Animator.StringToHash("AttackId");
        public static readonly int Dead = Animator.StringToHash("Dead");
        public static readonly int DeathVariant = Animator.StringToHash("DeathVariant");
        public static readonly int Phase = Animator.StringToHash("Phase");
        public static readonly int Panic = Animator.StringToHash("Panic");
    }
}
