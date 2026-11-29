namespace MetalSlugX.Core
{
    /// <summary>
    /// Copies the hurtboxes found by the last physics query out of the shared <see cref="PhysicsBuffers.Colliders"/> into a
    /// caller-owned array (one entry per receiver). Call it immediately after the query and before applying any damage:
    /// applying damage can trigger nested queries (death explosions) that overwrite the shared buffers.
    /// </summary>
    public static class HurtboxGather
    {
        private static bool _warned;

        [UnityEngine.RuntimeInitializeOnLoadMethod(UnityEngine.RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _warned = false;

        public static int Gather(int colliderCount, Hurtbox[] destination)
        {
            int count = 0;
            for (int i = 0; i < colliderCount && count < destination.Length; i++)
            {
                if (!HurtboxRegistry.TryGet(PhysicsBuffers.Colliders[i], out var hb)) continue;
                var receiver = hb.Receiver;
                if (receiver == null) continue;
                bool duplicate = false;
                for (int k = 0; k < count; k++)
                {
                    if (ReferenceEquals(destination[k].Receiver, receiver)) { duplicate = true; break; }
                }
                if (!duplicate) destination[count++] = hb;
            }
            if (count >= destination.Length && colliderCount > count && !_warned)
            {
                _warned = true;
                UnityEngine.Debug.LogWarning($"HurtboxGather: more than {destination.Length} targets in one query; extra targets are ignored.");
            }
            return count;
        }
    }
}
