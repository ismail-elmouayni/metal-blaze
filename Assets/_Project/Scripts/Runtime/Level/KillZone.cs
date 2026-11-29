using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Level
{
    /// <summary>Trigger under pits: kills whatever falls in (Pit damage ignores invulnerability).</summary>
    public sealed class KillZone : MonoBehaviour
    {
        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!HurtboxRegistry.TryGet(other, out var hb)) return;
            hb.Hit(new DamageInfo(9999f, Vector2.down, gameObject, Team.Neutral, DamageKind.Pit));
        }
    }
}
