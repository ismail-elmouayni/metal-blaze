using UnityEngine;

namespace MetalSlugX.Player
{
    public enum AimDirection : byte { Forward = 0, Up = 1, Down = 2, CrouchForward = 3 }

    public static class AimResolver
    {
        public static AimDirection Resolve(Vector2 move, bool grounded, bool crouching)
        {
            if (move.y > 0.5f) return AimDirection.Up;
            if (move.y < -0.5f) return grounded ? AimDirection.CrouchForward : AimDirection.Down;
            if (crouching) return AimDirection.CrouchForward;
            return AimDirection.Forward;
        }

        public static Vector2 ToVector(AimDirection aim, int facing)
        {
            switch (aim)
            {
                case AimDirection.Up: return Vector2.up;
                case AimDirection.Down: return Vector2.down;
                default: return new Vector2(facing, 0f);
            }
        }
    }
}
