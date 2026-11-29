using System.Collections;
using System.Reflection;
using MetalSlugX.Core;
using MetalSlugX.Player;
using MetalSlugX.Tests.PlayMode.Support;
using MetalSlugX.UI;
using MetalSlugX.Weapons;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;

namespace MetalSlugX.Tests.PlayMode.Gameplay
{
    internal static class Priv
    {
        public static void Set(object target, string field, object value)
        {
            var f = target.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.That(f, Is.Not.Null, target.GetType().Name + " has no field " + field);
            f.SetValue(target, value);
        }
    }

    /// <summary>AC-5 / AC-6 area damage radius, AC-6 grenade count, AC-7 knife.</summary>
    public sealed class CombatPlayTests : PlayTestBase
    {
        private static Health Dummy(Vector2 pos, float hp = 100f)
        {
            var go = new GameObject("Dummy") { layer = Layers.Enemy };
            go.transform.position = pos;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.2f, 0.2f);
            var health = go.AddComponent<Health>();
            health.Configure(hp, Team.Enemy);
            go.AddComponent<Hurtbox>().Bind(health);
            return health;
        }

        [UnityTest] // AC-6
        public IEnumerator GrenadeExplosion_Radius2_HitsInsideNotOutside_Damage5()
        {
            var data = AssetLoader.LoadOrIgnore<ExplosionData>("Assets/_Project/Data/Weapons/Explosions/Expl_Grenade.asset");
            Assert.That(data.Radius, Is.EqualTo(2f).Within(0.001f));
            var inside = Dummy(new Vector2(1.8f, 3f));
            var outside = Dummy(new Vector2(2.4f, 3f));
            yield return TestArena.WaitFixed(2);
            int hits = Explosion.ApplyDamage(data, new Vector2(0f, 3f), Team.Player, null, null);
            Assert.That(hits, Is.EqualTo(1));
            Assert.That(inside.Model.Current, Is.EqualTo(100f - 5f).Within(0.001f));
            Assert.That(outside.Model.Current, Is.EqualTo(100f));
        }

        [UnityTest] // AC-5
        public IEnumerator RocketExplosion_Radius1_5_HitsInsideNotOutside()
        {
            var data = AssetLoader.LoadOrIgnore<ExplosionData>("Assets/_Project/Data/Weapons/Explosions/Expl_Rocket.asset");
            Assert.That(data.Radius, Is.EqualTo(1.5f).Within(0.001f));
            var inside = Dummy(new Vector2(1.3f, 3f));
            var outside = Dummy(new Vector2(1.9f, 3f));
            yield return TestArena.WaitFixed(2);
            Explosion.ApplyDamage(data, new Vector2(0f, 3f), Team.Player, null, null);
            Assert.That(inside.Model.Current, Is.LessThan(100f));
            Assert.That(outside.Model.Current, Is.EqualTo(100f));
        }

        [UnityTest] // AC-6
        public IEnumerator Explosion_DoesNotDamageTheSameTargetTwice()
        {
            var data = AssetLoader.LoadOrIgnore<ExplosionData>("Assets/_Project/Data/Weapons/Explosions/Expl_Grenade.asset");
            var target = Dummy(new Vector2(1f, 3f));
            var extra = target.gameObject.AddComponent<BoxCollider2D>();   // second collider on the same receiver
            extra.size = new Vector2(0.4f, 0.4f);
            yield return TestArena.WaitFixed(2);
            Explosion.ApplyDamage(data, new Vector2(0f, 3f), Team.Player, null, null);
            Assert.That(target.Model.Current, Is.EqualTo(100f - data.Damage).Within(0.001f));
        }

        [UnityTest] // AC-7
        public IEnumerator Fire_EnemyWithinKnifeRange_KnifesInsteadOfShooting()
        {
            var player = Spawn("Assets/_Project/Prefabs/Player/Player.prefab", new Vector2(0f, 0.05f));
            var data = PlayerDataOf(player);
            var enemy = Dummy(new Vector2(0.8f, 0.7f));
            yield return TestArena.WaitFixed(10);
            Input.FirePending = true;
            yield return null;
            yield return TestArena.WaitFixed(2);
            Assert.That(enemy.Model.Current, Is.EqualTo(100f - data.MeleeDamage).Within(0.001f), "knife damage");
            Assert.That(data.MeleeDamage, Is.EqualTo(3f));
            Assert.That(Object.FindObjectsByType<Projectile>().Length, Is.EqualTo(0), "no bullet was fired");
        }

        [UnityTest] // AC-7 (negative)
        public IEnumerator Fire_EnemyOutsideKnifeRange_DoesNotKnife()
        {
            var player = Spawn("Assets/_Project/Prefabs/Player/Player.prefab", new Vector2(0f, 0.05f));
            var enemy = Dummy(new Vector2(3f, 0.7f));
            yield return TestArena.WaitFixed(10);
            Input.FirePending = true;
            yield return null;
            yield return TestArena.WaitFixed(2);
            Assert.That(enemy.Model.Current, Is.EqualTo(100f), "no melee damage at 3 u");
        }

        [UnityTest] // AC-6
        public IEnumerator GrenadePress_DecrementsGrenadeCountFrom10()
        {
            var player = Spawn("Assets/_Project/Prefabs/Player/Player.prefab", new Vector2(0f, 0.05f));
            var combat = player.GetComponent<PlayerCombat>();
            yield return TestArena.WaitFixed(10);
            Assert.That(combat.Loadout.Grenades, Is.EqualTo(10));
            Input.GrenadePending = true;
            yield return null;
            yield return TestArena.WaitFixed(2);
            Assert.That(combat.Loadout.Grenades, Is.EqualTo(9));
        }

        private static PlayerData PlayerDataOf(GameObject player)
        {
            var combat = player.GetComponent<PlayerCombat>();
            return (PlayerData)typeof(PlayerCombat).GetField("data", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(combat);
        }
    }

    /// <summary>AC-15 GO arrow, AC-18 HUD updates.</summary>
    public sealed class UiPlayTests : PlayTestBase
    {
        [UnityTest] // AC-15
        public IEnumerator GoArrow_ShownOnEncounterCleared_HiddenOnLocked()
        {
            var cleared = ScriptableObject.CreateInstance<VoidEventChannel>();
            var locked = ScriptableObject.CreateInstance<VoidEventChannel>();
            var arrow = new GameObject("Arrow");
            var host = new GameObject("GoArrowHost"); host.SetActive(false);
            var view = host.AddComponent<GoArrowView>();
            Priv.Set(view, "encounterCleared", cleared);
            Priv.Set(view, "encounterLocked", locked);
            Priv.Set(view, "arrow", arrow);
            host.SetActive(true);
            yield return null;
            Assert.That(view.IsShowing, Is.False);
            cleared.Raise();
            Assert.That(view.IsShowing, Is.True);
            locked.Raise();
            Assert.That(view.IsShowing, Is.False);
            Assert.That(arrow.activeSelf, Is.False);
        }

        [UnityTest] // AC-15 (3 s window)
        public IEnumerator GoArrow_AutoHidesAfterDuration()
        {
            var cleared = ScriptableObject.CreateInstance<VoidEventChannel>();
            var arrow = new GameObject("Arrow");
            var host = new GameObject("GoArrowHost"); host.SetActive(false);
            var view = host.AddComponent<GoArrowView>();
            Priv.Set(view, "encounterCleared", cleared);
            Priv.Set(view, "arrow", arrow);
            Priv.Set(view, "duration", 0.3f);
            host.SetActive(true);
            yield return null;
            cleared.Raise();
            Assert.That(view.IsShowing, Is.True);
            float t = 0f;
            while (view.IsShowing && t < 2f) { yield return null; t += Time.deltaTime; }
            Assert.That(view.IsShowing, Is.False);
            Assert.That(t, Is.GreaterThan(0.25f));
        }

        [UnityTest] // AC-18
        public IEnumerator Hud_UpdatesTextSynchronouslyOnEvents_AndShowsInfForInfiniteAmmo()
        {
            var score = ScriptableObject.CreateInstance<IntEventChannel>();
            var lives = ScriptableObject.CreateInstance<IntEventChannel>();
            var grenades = ScriptableObject.CreateInstance<IntEventChannel>();
            var prisoners = ScriptableObject.CreateInstance<IntEventChannel>();
            var ammo = ScriptableObject.CreateInstance<AmmoEventChannel>();
            var host = new GameObject("Hud"); host.SetActive(false);
            var hud = host.AddComponent<HudView>();
            TMP_Text Text(string n) { var g = new GameObject(n); g.transform.SetParent(host.transform); return g.AddComponent<TextMeshProUGUI>(); }
            var scoreT = Text("score"); var livesT = Text("lives"); var gT = Text("g"); var aT = Text("a");
            Priv.Set(hud, "scoreChanged", score); Priv.Set(hud, "livesChanged", lives);
            Priv.Set(hud, "grenadesChanged", grenades); Priv.Set(hud, "prisonersChanged", prisoners);
            Priv.Set(hud, "ammoChanged", ammo);
            Priv.Set(hud, "scoreText", scoreT); Priv.Set(hud, "livesText", livesT);
            Priv.Set(hud, "grenadesText", gT); Priv.Set(hud, "ammoText", aT);
            host.SetActive(true);
            yield return null;

            score.Raise(1234); lives.Raise(2); grenades.Raise(7);
            ammo.Raise(new AmmoState("Heavy MG", 150, false));
            Assert.That(scoreT.text, Is.EqualTo("1234"), "same frame, no wait");
            Assert.That(livesT.text, Is.EqualTo("2"));
            Assert.That(gT.text, Is.EqualTo("7"));
            Assert.That(aT.text, Is.EqualTo("150"));
            ammo.Raise(new AmmoState("Pistol", 0, true));
            Assert.That(aT.text, Is.EqualTo("inf"));
        }

        [UnityTest] // AC-18 prisoner icons
        public IEnumerator Hud_PrisonerIcons_ShowCount()
        {
            var prisoners = ScriptableObject.CreateInstance<IntEventChannel>();
            var host = new GameObject("Hud"); host.SetActive(false);
            var hud = host.AddComponent<HudView>();
            var icons = new UnityEngine.UI.Image[3];
            for (int i = 0; i < icons.Length; i++)
            {
                var g = new GameObject("icon" + i); g.transform.SetParent(host.transform);
                icons[i] = g.AddComponent<UnityEngine.UI.Image>();
            }
            Priv.Set(hud, "prisonersChanged", prisoners);
            Priv.Set(hud, "prisonerIcons", icons);
            host.SetActive(true);
            yield return null;
            prisoners.Raise(2);
            Assert.That(icons[0].enabled && icons[1].enabled && !icons[2].enabled, Is.True);
        }
    }
}
