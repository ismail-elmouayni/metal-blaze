using UnityEngine;

namespace MetalSlugX.Enemies
{
    public static class Ballistics
    {
        /// <summary>Initial velocity to travel from -> to in flightTime under gravity (0, -gravity).</summary>
        public static Vector2 VelocityToHit(Vector2 from, Vector2 to, float gravity, float flightTime)
        {
            Vector2 d = to - from;
            return new Vector2(d.x / flightTime, (d.y + 0.5f * gravity * flightTime * flightTime) / flightTime);
        }
    }
}
