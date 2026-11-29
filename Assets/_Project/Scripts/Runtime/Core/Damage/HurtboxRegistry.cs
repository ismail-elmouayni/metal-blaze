using System.Collections.Generic;
using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>Collider -> Hurtbox lookup so hit paths never call GetComponent.</summary>
    public static class HurtboxRegistry
    {
        private static readonly Dictionary<Collider2D, Hurtbox> Map = new Dictionary<Collider2D, Hurtbox>(64);

        public static bool TryGet(Collider2D collider, out Hurtbox hurtbox)
        {
            if (collider == null) { hurtbox = null; return false; }
            return Map.TryGetValue(collider, out hurtbox);
        }

        internal static void Register(Collider2D collider, Hurtbox hurtbox)
        {
            if (collider != null) Map[collider] = hurtbox;
        }

        internal static void Unregister(Collider2D collider, Hurtbox hurtbox)
        {
            if (collider != null && Map.TryGetValue(collider, out var current) && current == hurtbox) Map.Remove(collider);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Map.Clear();
    }
}
