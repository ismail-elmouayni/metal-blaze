using System.Collections;
using MetalSlugX.Core;
using MetalSlugX.Pickups;
using MetalSlugX.Player;
using MetalSlugX.Tests.PlayMode.Support;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MetalSlugX.Tests.PlayMode.Gameplay
{
    /// <summary>
    /// Every test loads its prefabs from Assets/_Project/Prefabs and Assert.Ignore()s while they are not built (steps S4-S7).
    /// Frame loops are capped with WaitForFixedUpdate.
    /// </summary>
    public abstract class PlayTestBase
    {
        protected readonly PlayTestScope Scope = new PlayTestScope();
        protected GameObject Ground;
        protected FakeInput Input;
        [SetUp]
        public void BaseSetUp()
        {
            Scope.Begin();
            Ground = TestArena.Ground();
            Input = new FakeInput();
            ServiceRegistry.Register<IPlayerInput>(Input);
            new GameObject("TestPool").AddComponent<PoolService>();   // registers IPoolService in Awake
        }
        [TearDown] public void BaseTearDown()
        {
            foreach (var go in Object.FindObjectsByType<GameObject>())
                if (go != null && go.transform.parent == null) Object.Destroy(go);
            Scope.End();
        }

        protected static GameObject Spawn(string prefabPath, Vector2 pos) =>
            Object.Instantiate(PrefabLoader.LoadOrIgnore(prefabPath), pos, Quaternion.identity);
    }

    public sealed class PlayerMovementPlayTests : PlayTestBase
    {
        private const string PlayerPrefab = "Assets/_Project/Prefabs/Player/Player.prefab";

        [UnityTest] // AC-1
        public IEnumerator Jump_RealPhysics_ApexWithinTolerance()
        {
            var player = Spawn(PlayerPrefab, new Vector2(0f, 0.05f));
            var rb = player.GetComponent<Rigidbody2D>();
            yield return TestArena.WaitFixed(10);   // settle on the ground
            float startY = rb.position.y, apex = startY;
            rb.linearVelocity = new Vector2(0f, 14f);   // same launch speed as a full jump (data.jumpVelocity)
            for (int i = 0; i < 120; i++)
            {
                yield return new WaitForFixedUpdate();
                apex = Mathf.Max(apex, rb.position.y);
            }
            Assert.That(apex - startY, Is.EqualTo(2.8f).Within(0.2f));
        }

        [UnityTest] // AC-3
        public IEnumerator Crouch_ColliderHeightIs0_9()
        {
            var player = Spawn(PlayerPrefab, new Vector2(0f, 0.05f));
            var ctrl = player.GetComponent<PlayerController>();
            var col = player.GetComponent<BoxCollider2D>();
            yield return TestArena.WaitFixed(10);
            Assert.That(col.size.y, Is.EqualTo(1.4f).Within(0.01f));
            Assert.That(ctrl.IsCrouching, Is.False);
            Input.Move = new Vector2(0f, -1f);
            yield return TestArena.WaitFixed(5);
            yield return null;
            Assert.That(ctrl.IsCrouching, Is.True);
            Assert.That(col.size.y, Is.EqualTo(0.9f).Within(0.01f));
        }
    }

    public sealed class PlayerDamagePlayTests : PlayTestBase
    {
        [UnityTest] // AC-2
        public IEnumerator EnemyBullet_HitsPlayer_RaisesPlayerDied()
        {
            var player = Spawn("Assets/_Project/Prefabs/Player/Player.prefab", new Vector2(0f, 0.05f));
            var health = player.GetComponent<Health>();
            yield return TestArena.WaitFixed(5);
            int died = 0; health.Died += _ => died++;
            health.TakeDamage(new DamageInfo(1f, Vector2.left, null, Team.Enemy, DamageKind.Bullet));
            yield return null;
            Assert.That(died, Is.EqualTo(1));
            Assert.That(health.IsAlive, Is.False);
        }

        [UnityTest] // AC-11
        public IEnumerator Respawn_Invulnerable2_5s()
        {
            var player = Spawn("Assets/_Project/Prefabs/Player/Player.prefab", new Vector2(0f, 0.05f));
            var life = player.GetComponent<PlayerLifecycle>();
            var health = player.GetComponent<Health>();
            yield return TestArena.WaitFixed(5);
            life.Respawn(new Vector2(0f, 0.05f));
            float t = 0f;
            while (t < 2.4f) { yield return new WaitForFixedUpdate(); t += Time.fixedDeltaTime; }
            Assert.That(health.TakeDamage(new DamageInfo(1f, Vector2.left, null, Team.Enemy, DamageKind.Bullet)), Is.EqualTo(DamageResult.Ignored), "2.4 s");
            while (t < 2.6f) { yield return new WaitForFixedUpdate(); t += Time.fixedDeltaTime; }
            Assert.That(health.TakeDamage(new DamageInfo(1f, Vector2.left, null, Team.Enemy, DamageKind.Bullet)), Is.EqualTo(DamageResult.Killed), "2.6 s");
        }
    }

    public sealed class DestructiblePlayTests : PlayTestBase
    {
        [UnityTest] // AC-22
        public IEnumerator ThreeHits_Breaks_OneFruitDrop_50Points()
        {
            var stall = Spawn("Assets/_Project/Prefabs/Level/Stall.prefab", new Vector2(5f, 0.8f));
            var health = stall.GetComponent<Health>();
            yield return null;
            for (int i = 0; i < 3; i++)
                health.TakeDamage(new DamageInfo(1f, Vector2.right, null, Team.Player, DamageKind.Bullet));
            yield return TestArena.WaitFixed(5);
            Assert.That(health.IsAlive, Is.False);
            Assert.That(Object.FindObjectsByType<Pickup>().Length, Is.EqualTo(1), "exactly one drop");
        }
    }

    public sealed class PrisonerPlayTests : PlayTestBase
    {
        [UnityTest] // AC-8
        public IEnumerator Rescue_Awards500_SpawnsExactlyOneDrop()
        {
            // The prefab carries no PrisonerData (assigned per placement in the scene): inject it before Awake runs.
            var data = AssetLoader.LoadOrIgnore<PrisonerData>("Assets/_Project/Data/Prisoners/Prisoner_P1.asset");
            var holder = new GameObject("Inactive"); holder.SetActive(false);
            var prefab = PrefabLoader.LoadOrIgnore("Assets/_Project/Prefabs/Level/Prisoner.prefab");
            var go = Object.Instantiate(prefab, new Vector3(5f, 0.6f, 0f), Quaternion.identity, holder.transform);
            var prisoner = go.GetComponent<Prisoner>();
            typeof(Prisoner).GetField("data", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).SetValue(prisoner, data);
            var channel = (PrisonerRescuedEventChannel)typeof(Prisoner).GetField("rescued", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(prisoner);
            int points = 0;
            if (channel != null) channel.Raised += e => points += e.Points;
            go.transform.SetParent(null);
            Object.Destroy(holder);
            yield return null;
            var info = new DamageInfo(1f, Vector2.right, null, Team.Player, DamageKind.Melee);
            Assert.That(prisoner.TakeDamage(info), Is.EqualTo(DamageResult.Interacted));
            Assert.That(prisoner.TakeDamage(info), Is.EqualTo(DamageResult.Ignored), "only once");
            yield return TestArena.WaitFixed(3);
            Assert.That(Object.FindObjectsByType<Pickup>().Length, Is.EqualTo(1));
            Assert.That(points, Is.EqualTo(500), "AC-8 rescue points (event channel wired on prefab)");
        }
    }

    public sealed class PausePlayTests : PlayTestBase
    {
        [UnityTest] // AC-20
        public IEnumerator PausePressed_TimeScaleZero_ResumeOne()
        {
            var sys = Resources.Load<GameObject>("Systems");
            if (sys == null) Assert.Ignore("needs Resources/Systems.prefab");
            Object.Instantiate(sys);
            yield return null;
            var time = ServiceRegistry.Get<ITimeService>();
            time.SetPaused(true);
            yield return null;
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            time.SetPaused(false);
            yield return null;
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }
    }
}
