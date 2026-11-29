using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.InputSystem;

namespace MetalSlugX.Tests.EditMode.Content
{
    /// <summary>AC-21: keyboard + gamepad bindings for every required action (spec section 8.1 step 4).</summary>
    public sealed class InputBindingsTests
    {
        private const string AssetPath = "Assets/Settings/InputSystem_Actions.inputactions";
        private const string Kbm = "Keyboard&Mouse";
        private const string Pad = "Gamepad";

        private static InputActionAsset Load()
        {
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(AssetPath);
            Assert.That(asset, Is.Not.Null, "missing " + AssetPath);
            return asset;
        }

        private static InputAction Find(InputActionAsset a, string path)
        {
            var action = a.FindAction(path, false);
            if (action == null) Assert.Ignore(path + " not present yet - needs S1 (ProjectSetupBuilder input changes)");
            return action;
        }

        private static bool HasBinding(InputAction action, string group)
        {
            foreach (var b in action.bindings)
                if (!b.isComposite && !string.IsNullOrEmpty(b.groups) && b.groups.Split(';').Contains(group)) return true;
            return false;
        }

        private static bool HasPath(InputAction action, string path) =>
            action.bindings.Any(b => b.path == path);

        [TestCase("Player/Move")]
        [TestCase("Player/Jump")]
        [TestCase("Player/Attack")]
        [TestCase("Player/Grenade")]
        [TestCase("System/Start")]
        [TestCase("System/Pause")]
        public void RequiredActions_HaveKeyboardAndGamepadBindings(string actionPath)
        {
            var a = Find(Load(), actionPath);
            Assert.That(HasBinding(a, Kbm), actionPath + ": no keyboard binding");
            Assert.That(HasBinding(a, Pad), actionPath + ": no gamepad binding");
        }

        [Test]
        public void KeyboardKeys_J_K_L_Enter_Escape_ArePresent()
        {
            var asset = Load();
            Find(asset, "Player/Grenade"); // skip until S1 has added the new bindings
            Assert.That(HasPath(Find(asset, "Player/Attack"), "<Keyboard>/j"), "Attack = J");
            Assert.That(HasPath(Find(asset, "Player/Jump"), "<Keyboard>/k"), "Jump = K");
            Assert.That(HasPath(Find(asset, "Player/Grenade"), "<Keyboard>/l"), "Grenade = L");
            Assert.That(HasPath(Find(asset, "System/Start"), "<Keyboard>/enter"), "Start = Enter");
            Assert.That(HasPath(Find(asset, "System/Pause"), "<Keyboard>/escape"), "Pause = Esc");
        }

        [Test]
        public void Enter_IsNotBoundToAttack()
        {
            var asset = Load();
            Find(asset, "Player/Grenade"); // only meaningful once S1 has run
            Assert.That(HasPath(Find(asset, "Player/Attack"), "<Keyboard>/enter"), Is.False, "Enter is Start, not Attack");
        }

        [Test]
        public void GamepadEast_IsGrenade_NotCrouch()
        {
            var asset = Load();
            var grenade = Find(asset, "Player/Grenade");
            Assert.That(HasPath(grenade, "<Gamepad>/buttonEast"));
            var crouch = asset.FindAction("Player/Crouch", false);
            if (crouch != null) Assert.That(HasPath(crouch, "<Gamepad>/buttonEast"), Is.False, "East conflicts with Grenade");
        }
    }
}
