using System.Collections;
using MetalSlugX.Core;
using MetalSlugX.Weapons;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MetalSlugX.Tests.PlayMode
{
    public sealed class ScaledMeleeAttackTests
    {
        [UnityTest]
        public IEnumerator DetectionAndSlash_RespectCharacterScaleAndFacing()
        {
            var cases = new[]
            {
                (scale: 1f, facing: 1, x: 0.8f, y: 0.7f, expected: true),
                (scale: 1f, facing: 1, x: 1.7f, y: 1.4f, expected: false),
                (scale: 2f, facing: 1, x: 1.7f, y: 1.4f, expected: true),
                (scale: 2f, facing: -1, x: -1.7f, y: 1.4f, expected: true)
            };
            foreach (var item in cases)
            {
                var attacker = new GameObject("Scaled melee test");
                var target = new GameObject("Melee target");
                try
                {
                    attacker.transform.position = new Vector3(1000f, 1000f, 0f);
                    attacker.transform.localScale = new Vector3(item.scale, item.scale, 1f);
                    var melee = attacker.AddComponent<MeleeAttack>();
                    target.transform.position = attacker.transform.position + new Vector3(item.x, item.y, 0f);
                    target.layer = Layers.Enemy;
                    var collider = target.AddComponent<BoxCollider2D>();
                    collider.size = new Vector2(0.1f, 0.1f);
                    collider.isTrigger = true;
                    var health = target.AddComponent<Health>();
                    health.Configure(1f, Team.Enemy);
                    target.AddComponent<Hurtbox>().Bind(health);
                    yield return null;
                    Physics2D.SyncTransforms();
                    Assert.That(melee.HasTargetInRange(item.facing), Is.EqualTo(item.expected));
                    Assert.That(melee.Slash(item.facing, 1f, 0.1f), Is.EqualTo(item.expected ? 1 : 0));
                    Assert.That(health.IsAlive, Is.EqualTo(!item.expected));
                }
                finally
                {
                    Object.Destroy(target);
                    Object.Destroy(attacker);
                }
                yield return null;
            }
        }
    }
}
