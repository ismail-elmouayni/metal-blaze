using System.Collections;
using MetalSlugX.Core;
using NUnit.Framework;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace MetalSlugX.Tests.PlayMode.Support
{
    /// <summary>Destroys the Systems root and clears the service registry before/after each PlayMode test (spec 2.3).</summary>
    public sealed class PlayTestScope
    {
        public void Begin() { Clean(); }
        public void End() { Clean(); }
        private static void Clean()
        {
            if (SystemsRoot.Instance != null) SystemsRoot.DestroyForTests();
            ServiceRegistry.Clear();
        }
    }

    public static class PrefabLoader
    {
        /// <summary>Loads a prefab by project path or ignores the test (content not built yet).</summary>
        public static GameObject LoadOrIgnore(string path)
        {
#if UNITY_EDITOR
            var go = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (go == null) Assert.Ignore("needs content: " + path + " not built yet");
            return go;
#else
            Assert.Ignore("editor only");
            return null;
#endif
        }
    }

    public static class AssetLoader
    {
        public static T LoadOrIgnore<T>(string path) where T : UnityEngine.Object
        {
#if UNITY_EDITOR
            var a = AssetDatabase.LoadAssetAtPath<T>(path);
            if (a == null) Assert.Ignore("needs content: " + path);
            return a;
#else
            Assert.Ignore("editor only");
            return null;
#endif
        }
    }

    public sealed class FakeInput : IPlayerInput
    {
        public Vector2 Move { get; set; }
        public bool JumpHeld { get; set; }
        public bool FireHeld { get; set; }
        public bool Enabled { get; set; } = true;
        public bool FirePending, GrenadePending, JumpPending;
        public bool ConsumeJumpPressed() { var p = JumpPending; JumpPending = false; return p; }
        public bool ConsumeFirePressed() { var p = FirePending; FirePending = false; return p; }
        public bool ConsumeGrenadePressed() { var p = GrenadePending; GrenadePending = false; return p; }
    }

    /// <summary>Builds a flat ground box on the Ground layer.</summary>
    public static class TestArena
    {
        public static GameObject Ground(float width = 60f, float topY = 0f)
        {
            var g = new GameObject("TestGround") { layer = Layers.Ground };
            var box = g.AddComponent<BoxCollider2D>();
            box.size = new Vector2(width, 1f);
            g.transform.position = new Vector3(0f, topY - 0.5f, 0f);
            return g;
        }

        public static IEnumerator WaitFixed(int frames)
        {
            for (int i = 0; i < frames; i++) yield return new WaitForFixedUpdate();
        }
    }
}
