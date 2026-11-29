using System;
using System.Collections.Generic;
using MetalSlugX.Audio;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Weapons
{
    /// <summary>Pooled explosion: applies area damage once on Detonate, plays VFX, then returns to the pool.</summary>
    public sealed class Explosion : PooledObject
    {
        [SerializeField] private ParticleSystem particles;
        [SerializeField] private SpriteRenderer flash;
        [SerializeField] private CameraShakeEventChannel shakeChannel;
        [SerializeField] private FloatEventChannel hitStopChannel;
        [SerializeField] private AudioCueEventChannel sfxChannel;

        // Death explosions can nest inside ApplyDamage: each nesting level gets its own target buffer.
        private static readonly Hurtbox[][] TargetBuffers = { new Hurtbox[32], new Hurtbox[32], new Hurtbox[32], new Hurtbox[32], new Hurtbox[32], new Hurtbox[32], new Hurtbox[32], new Hurtbox[32] };
        private static int _depth;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => _depth = 0;
        private float _remaining;

        public override void OnSpawned()
        {
            base.OnSpawned();
            _remaining = 0f;
        }

        public override void OnDespawned()
        {
            if (particles != null) particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            base.OnDespawned();
        }

        public void Detonate(ExplosionData data, Team team, GameObject owner, bool countsForAccuracy, Action onHitCounted)
        {
            Vector2 pos = transform.position;
            ApplyDamage(data, pos, team, owner, countsForAccuracy ? onHitCounted : null);
            Raise(data, pos, shakeChannel, hitStopChannel, sfxChannel);
            if (particles != null) particles.Play();
            _remaining = data.VfxDuration;
        }

        private void Update()
        {
            if (!IsSpawned || _remaining <= 0f) return;
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f) ReturnToPool();
        }

        /// <summary>Area damage without any VFX object (also used when no prefab is assigned).</summary>
        public static int ApplyDamage(ExplosionData data, Vector2 pos, Team team, GameObject owner, Action onHitCounted)
        {
            var filter = Layers.Filter(data.DamageMask, true);
            int n = Physics2D.OverlapCircle(pos, data.Radius, filter, PhysicsBuffers.Colliders);
            if (_depth >= TargetBuffers.Length)
            {
                Debug.LogWarning("Explosion: nested explosion depth exceeded; skipping area damage.");
                return 0;
            }
            var targets = TargetBuffers[_depth];
            int count = HurtboxGather.Gather(n, targets); // copy out before any Hit() can start a nested query
            _depth++;
            int hits = 0;
            bool counted = false;
            try
            {
                for (int i = 0; i < count; i++)
                {
                    var hb = targets[i];
                    if (hb == null) continue;
                    Vector2 dir = ((Vector2)hb.transform.position - pos).normalized;
                    var result = hb.Hit(new DamageInfo(data.Damage, dir, owner, team, DamageKind.Explosion));
                    if (result == DamageResult.Ignored) continue;
                    hits++;
                    if (!counted && onHitCounted != null) { counted = true; onHitCounted(); }
                }
            }
            finally
            {
                _depth--;
                for (int i = 0; i < count; i++) targets[i] = null;
            }
            return hits;
        }

        public static void Raise(ExplosionData data, Vector2 pos, CameraShakeEventChannel shake, FloatEventChannel hitStop, AudioCueEventChannel sfx)
        {
            if (shake != null && data.Shake.x > 0f) shake.Raise(new ShakeRequest(data.Shake.x, data.Shake.y));
            if (hitStop != null && data.HitStop > 0f) hitStop.Raise(data.HitStop);
            if (sfx != null) sfx.Play(data.Cue, pos);
        }
    }
}
