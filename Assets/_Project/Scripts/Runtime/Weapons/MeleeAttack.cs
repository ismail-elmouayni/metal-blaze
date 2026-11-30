using System.Collections.Generic;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Weapons
{
    /// <summary>Knife: instant box hit on press; blocks guns and grenades while busy.</summary>
    public sealed class MeleeAttack : MonoBehaviour
    {
        [SerializeField] private Vector2 boxSize = new Vector2(1.0f, 1.2f);
        [SerializeField] private Vector2 boxOffset = new Vector2(0.5f, 0.7f);
        [SerializeField] private LayerMask detectMask = (1 << Layers.Enemy) | (1 << Layers.Destructible);
        [SerializeField] private LayerMask hitMask = (1 << Layers.Enemy) | (1 << Layers.Destructible) | (1 << Layers.Prisoner);

        private readonly Hurtbox[] _targets = new Hurtbox[16];
        private float _busy;

        public bool IsBusy => _busy > 0f;
        public bool OnCooldown => _busy > 0f;

        private Vector2 Center(int facing) => transform.TransformPoint(new Vector3(boxOffset.x * facing, boxOffset.y, 0f));
        private Vector2 WorldBoxSize => Vector2.Scale(boxSize,
            new Vector2(Mathf.Abs(transform.lossyScale.x), Mathf.Abs(transform.lossyScale.y)));

        public bool HasTargetInRange(int facing)
        {
            var filter = Layers.Filter(detectMask, true);
            int n = Physics2D.OverlapBox(Center(facing), WorldBoxSize, 0f, filter, PhysicsBuffers.Colliders);
            for (int i = 0; i < n; i++)
            {
                if (!HurtboxRegistry.TryGet(PhysicsBuffers.Colliders[i], out var hb)) continue;
                var r = hb.Receiver;
                if (r != null && r.IsAlive && r.Team != Team.Player) return true;
            }
            return false;
        }

        public int Slash(int facing, float damage, float duration)
        {
            _busy = duration;
            var filter = Layers.Filter(hitMask, true);
            int n = Physics2D.OverlapBox(Center(facing), WorldBoxSize, 0f, filter, PhysicsBuffers.Colliders);
            int count = HurtboxGather.Gather(n, _targets); // copy out first: a kill may trigger a nested explosion query
            int hits = 0;
            for (int i = 0; i < count; i++)
            {
                var hb = _targets[i];
                _targets[i] = null;
                var r = hb != null ? hb.Receiver : null;
                if (r == null || r.Team == Team.Player) continue;
                var result = hb.Hit(new DamageInfo(damage, new Vector2(facing, 0f), gameObject, Team.Player, DamageKind.Melee));
                if (result != DamageResult.Ignored) hits++;
            }
            return hits;
        }

        private void Update()
        {
            if (_busy > 0f) _busy -= Time.deltaTime;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireCube(Center(1), WorldBoxSize);
        }
    }
}
