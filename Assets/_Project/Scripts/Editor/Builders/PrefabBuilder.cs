using MetalSlugX.Audio;
using MetalSlugX.Core;
using MetalSlugX.Enemies;
using MetalSlugX.Game;
using MetalSlugX.Level;
using MetalSlugX.Pickups;
using MetalSlugX.Player;
using MetalSlugX.UI;
using MetalSlugX.Weapons;
using UnityEditor;
using UnityEngine;
using static MetalSlugX.EditorTools.BuilderUtil;
using static MetalSlugX.EditorTools.PrefabKit;

namespace MetalSlugX.EditorTools
{
    /// <summary>Builds every gameplay prefab of spec section 8.2 and wires data assets to them. Idempotent (overwrites prefabs in place).</summary>
    public static class PrefabBuilder
    {
        public static int Run()
        {
            ResetErrors();
            if (Asset<GameRules>("Rules/GameRules") == null) { Error("Run Build.Data first (GameRules missing)."); return Errors; }
            Vfx();
            Projectiles();
            WireExplosions();
            Pickups();
            LevelPrefabs();
            EnemyPrefabs();
            Boss();
            PlayerPrefab();
            UiPrefabs();
            SystemsPrefabBuilder.Run();
            PoolPrewarm();
            AssetDatabase.SaveAssets();
            Log($"PrefabBuilder done, errors: {Errors}");
            return Errors;
        }

        // ---- VFX ---------------------------------------------------------------------------------------
        private static void Vfx()
        {
            Explosion("VFX_ExplosionSmall", 1.5f, new Color(1f, 0.6f, 0.15f));
            Explosion("VFX_ExplosionLarge", 3f, new Color(1f, 0.4f, 0.1f));
            Timed("VFX_MuzzleFlash", 0.066f, new Color(1f, 0.95f, 0.5f), 0.4f);
            Timed("VFX_Casing", 1.5f, new Color(0.9f, 0.75f, 0.2f), 0.12f);
            Timed("VFX_HitSpark", 0.15f, Color.white, 0.3f);
            Timed("VFX_SpiceCloud", 0.8f, new Color(0.9f, 0.5f, 0.1f, 0.7f), 1.5f);
            Timed("VFX_Dust", 0.5f, new Color(0.8f, 0.7f, 0.5f, 0.7f), 0.8f);
            Timed("VFX_ShellMarker", 0.8f, new Color(1f, 0.2f, 0.2f, 0.8f), 1.2f);
        }

        private static void Explosion(string name, float size, Color color)
        {
            var go = new GameObject(name);
            go.layer = Layers.Projectile;
            var sr = SpriteChild(go, "Flash", Dot(), color, Vector2.one * size, "VFX");
            var e = go.AddComponent<MetalSlugX.Weapons.Explosion>();
            SetRef(e, "flash", sr);
            SetRef(e, "shakeChannel", Ev<CameraShakeEventChannel>("CameraShake"));
            SetRef(e, "hitStopChannel", Ev<FloatEventChannel>("HitStop"));
            SetRef(e, "sfxChannel", Ev<AudioCueEventChannel>("Sfx"));
            Save(go, "VFX/" + name);
        }

        private static void Timed(string name, float duration, Color color, float size)
        {
            var go = new GameObject(name);
            go.layer = Layers.Body;
            SpriteChild(go, "Sprite", Dot(), color, Vector2.one * size, "VFX");
            var t = go.AddComponent<TimedVfx>();
            SetFloat(t, "duration", duration);
            Save(go, "VFX/" + name);
        }

        // ---- projectiles ---------------------------------------------------------------------------------
        private static void Projectiles()
        {
            Proj("PRJ_PlayerBullet", new Color(1f, 0.9f, 0.3f), new Vector2(0.4f, 0.12f));
            Proj("PRJ_ShotgunPellet", new Color(1f, 0.8f, 0.3f), new Vector2(0.2f, 0.2f));
            Proj("PRJ_Rocket", new Color(0.8f, 0.8f, 0.85f), new Vector2(0.7f, 0.22f));
            Proj("PRJ_PlayerGrenade", new Color(0.3f, 0.5f, 0.3f), new Vector2(0.3f, 0.3f));
            Proj("PRJ_EnemyBullet", new Color(1f, 0.3f, 0.3f), new Vector2(0.3f, 0.14f));
            Proj("PRJ_EnemyGrenade", new Color(0.55f, 0.3f, 0.3f), new Vector2(0.3f, 0.3f));
            Proj("PRJ_BossShell", new Color(0.35f, 0.3f, 0.3f), new Vector2(0.5f, 0.5f));

            Bind("Proj_PistolBullet", "PRJ_PlayerBullet");
            Bind("Proj_MGBullet", "PRJ_PlayerBullet");
            Bind("Proj_ShotgunPellet", "PRJ_ShotgunPellet");
            Bind("Proj_Rocket", "PRJ_Rocket");
            Bind("Proj_PlayerGrenade", "PRJ_PlayerGrenade");
            Bind("Proj_EnemyBullet", "PRJ_EnemyBullet");
            Bind("Proj_CartBullet", "PRJ_EnemyBullet");
            Bind("Proj_BossShrapnel", "PRJ_EnemyBullet");
            Bind("Proj_EnemyGrenade", "PRJ_EnemyGrenade");
            Bind("Proj_BossShell", "PRJ_BossShell");

            foreach (var n in new[] { "Proj_PistolBullet", "Proj_MGBullet", "Proj_ShotgunPellet", "Proj_EnemyBullet", "Proj_CartBullet", "Proj_BossShrapnel" })
            {
                var d = Asset<ProjectileData>("Weapons/Projectiles/" + n);
                SetRef(d, "impactVfx", Prefab<TimedVfx>("VFX/VFX_HitSpark"));
            }
            foreach (var n in new[] { "Weapon_Pistol", "Weapon_HeavyMG", "Weapon_Shotgun", "Weapon_Rocket" })
            {
                var w = Asset<WeaponData>("Weapons/" + n);
                SetRef(w, "muzzleFlashPrefab", Prefab<TimedVfx>("VFX/VFX_MuzzleFlash"));
                SetRef(w, "casingPrefab", Prefab<TimedVfx>("VFX/VFX_Casing"));
                SetBool(w, "ejectsCasing", n != "Weapon_Rocket");
            }
        }

        private static void Proj(string name, Color color, Vector2 size)
        {
            var go = new GameObject(name);
            go.layer = Layers.Projectile;
            var sr = SpriteChild(go, "Sprite", null, color, size, "Projectiles");
            var p = go.AddComponent<Projectile>();
            SetRef(p, "spriteRenderer", sr);
            Save(go, "Projectiles/" + name);
        }

        private static void Bind(string data, string prefab) =>
            SetRef(Asset<ProjectileData>("Weapons/Projectiles/" + data), "prefab", Prefab<Projectile>("Projectiles/" + prefab));

        private static void WireExplosions()
        {
            var small = Prefab<MetalSlugX.Weapons.Explosion>("VFX/VFX_ExplosionSmall");
            var large = Prefab<MetalSlugX.Weapons.Explosion>("VFX/VFX_ExplosionLarge");
            foreach (var n in new[] { "Expl_Rocket", "Expl_Grenade", "Expl_EnemyGrenade" })
                SetRef(Asset<ExplosionData>("Weapons/Explosions/" + n), "vfxPrefab", small);
            foreach (var n in new[] { "Expl_BossShell", "Expl_CartDeath", "Expl_BossChain" })
                SetRef(Asset<ExplosionData>("Weapons/Explosions/" + n), "vfxPrefab", large);
        }

        // ---- pickups, prisoner, stall ----------------------------------------------------------------------
        private static void Pickups()
        {
            var go = new GameObject("Pickup");
            go.layer = Layers.Body;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.freezeRotation = true;
            go.AddComponent<CircleCollider2D>().radius = 0.3f;
            var sr = SpriteChild(go, "Sprite", null, new Color(1f, 0.85f, 0.2f), new Vector2(0.5f, 0.5f), "Props");
            var trigger = Child(go, "Trigger", Vector3.zero);
            trigger.layer = Layers.Pickup;
            var tc = trigger.AddComponent<CircleCollider2D>();
            tc.radius = 0.5f;
            tc.isTrigger = true;
            var p = go.AddComponent<MetalSlugX.Pickups.Pickup>();
            SetRef(p, "spriteRenderer", sr);
            SetRef(p, "body", rb);
            SetRef(p, "sfx", Ev<AudioCueEventChannel>("Sfx"));
            SetRef(p, "scoreAward", Ev<ScoreAwardEventChannel>("ScoreAward"));
            Save(go, "Pickups/Pickup");
        }

        private static void LevelPrefabs()
        {
            // Prisoner
            var pr = new GameObject("Prisoner");
            pr.layer = Layers.Prisoner;
            var col = pr.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.8f, 1.2f);
            col.offset = new Vector2(0f, 0.6f);
            col.isTrigger = true;
            var rig = Child(pr, "Rig", Vector3.zero);
            var animGo = SpriteChild(rig, "Sprite", Spr("Characters/Heroine.png"), new Color(0.9f, 0.8f, 0.5f), new Vector2(0.7f, 1.2f), "Characters", new Vector3(0, 0.6f, 0));
            var anim = animGo.gameObject.AddComponent<Animator>();
            anim.runtimeAnimatorController = Controller("AC_Prisoner");
            var view = pr.AddComponent<AnimatorCharacterView>();
            SetRef(view, "animator", anim);
            SetRef(view, "rig", rig.transform);
            var drop = Child(pr, "DropPoint", new Vector3(0, 1f, 0));
            var hb = pr.AddComponent<Hurtbox>();
            var pc = pr.AddComponent<MetalSlugX.Pickups.Prisoner>();
            SetRef(hb, "receiver", pc);
            SetRef(pc, "view", view);
            SetRef(pc, "dropPoint", drop.transform);
            SetRef(pc, "rescued", Ev<PrisonerRescuedEventChannel>("PrisonerRescued"));
            SetRef(pc, "pickupPrefab", Prefab<MetalSlugX.Pickups.Pickup>("Pickups/Pickup"));
            Save(pr, "Level/Prisoner");

            // Stall
            var st = new GameObject("Stall");
            st.layer = Layers.Destructible;
            var sc = st.AddComponent<BoxCollider2D>();
            sc.size = new Vector2(2f, 1.6f);
            sc.offset = new Vector2(0f, 0.8f);
            sc.isTrigger = true;
            var intact = SpriteChild(st, "Intact", Spr("Props/Stall_Intact.png"), new Color(0.7f, 0.4f, 0.2f), new Vector2(2f, 1.6f), "Props", new Vector3(0, 0.8f, 0));
            var broken = SpriteChild(st, "Broken", Spr("Props/Stall_Broken.png"), new Color(0.4f, 0.25f, 0.15f), new Vector2(2f, 0.8f), "Props", new Vector3(0, 0.4f, 0));
            var h = st.AddComponent<Health>();
            var sh = st.AddComponent<Hurtbox>();
            SetRef(sh, "receiver", h);
            var d = st.AddComponent<Destructible>();
            SetRef(d, "data", Asset<DestructibleData>("Level/Destructible_Stall"));
            SetRef(d, "intact", intact);
            SetRef(d, "broken", broken);
            SetRef(d, "pickupPrefab", Prefab<MetalSlugX.Pickups.Pickup>("Pickups/Pickup"));
            SetRef(d, "scoreAward", Ev<ScoreAwardEventChannel>("ScoreAward"));
            SetRef(d, "sfx", Ev<AudioCueEventChannel>("Sfx"));
            Save(st, "Level/Stall");
            SetRef(Asset<DestructibleData>("Level/Destructible_Stall"), "breakVfx", Prefab<TimedVfx>("VFX/VFX_SpiceCloud"));

            // Checkpoint
            var cp = new GameObject("Checkpoint");
            cp.layer = Layers.LevelTrigger;
            var cc = cp.AddComponent<BoxCollider2D>();
            cc.size = new Vector2(1.5f, 6f);
            cc.offset = new Vector2(0f, 3f);
            cc.isTrigger = true;
            var lantern = SpriteChild(cp, "Lantern", Spr("Props/Lantern_Red.png"), new Color(0.8f, 0.2f, 0.2f), new Vector2(0.5f, 0.8f), "Props", new Vector3(0, 2.5f, 0));
            var spawn = Child(cp, "SpawnPoint", Vector3.zero);
            var cpc = cp.AddComponent<Checkpoint>();
            SetRef(cpc, "spawnPoint", spawn.transform);
            SetRef(cpc, "lantern", lantern);
            SetRef(cpc, "sfx", Ev<AudioCueEventChannel>("Sfx"));
            SetRef(cpc, "cue", Cue<AudioCue>("SFX_Checkpoint"));
            Save(cp, "Level/Checkpoint");

            // Encounter zone
            var ez = new GameObject("EncounterZone");
            ez.layer = Layers.LevelTrigger;
            var ec = ez.AddComponent<BoxCollider2D>();
            ec.size = new Vector2(1f, 14f);
            ec.offset = new Vector2(0f, 5f);
            ec.isTrigger = true;
            var z = ez.AddComponent<EncounterZone>();
            SetRef(z, "encounterLocked", Ev<VoidEventChannel>("EncounterLocked"));
            SetRef(z, "encounterCleared", Ev<VoidEventChannel>("EncounterCleared"));
            SetRef(z, "bossDefeated", Ev<VoidEventChannel>("BossDefeated"));
            SetRef(z, "bossData", Asset<BossData>("Enemies/Boss_ScarabCrusher"));
            Save(ez, "Level/EncounterZone");

            // Kill zone
            var kz = new GameObject("KillZone");
            kz.layer = Layers.LevelTrigger;
            var kc = kz.AddComponent<BoxCollider2D>();
            kc.size = new Vector2(4f, 2f);
            kc.isTrigger = true;
            kz.AddComponent<KillZone>();
            Save(kz, "Level/KillZone");

            var sp = new GameObject("SpawnPoint");
            sp.AddComponent<SpawnPoint>();
            Save(sp, "Level/SpawnPoint");

            var sm = new GameObject("SafeSpawnMarker");
            sm.AddComponent<SafeSpawnMarker>();
            Save(sm, "Level/SafeSpawnMarker");
        }

        // ---- characters ------------------------------------------------------------------------------------
        private static GameObject Character(string name, int layer, Vector2 colliderSize, string spriteRel, Color fallback, string controller, out Transform rig, out AnimatorCharacterView view, out Animator animator)
        {
            var go = new GameObject(name);
            go.layer = layer;
            rig = Child(go, "Rig", Vector3.zero).transform;
            var sr = SpriteChild(rig.gameObject, "Sprite", Spr(spriteRel), fallback, colliderSize, "Characters", new Vector3(0, colliderSize.y * 0.5f, 0));
            animator = sr.gameObject.AddComponent<Animator>();
            animator.runtimeAnimatorController = Controller(controller);
            view = go.AddComponent<AnimatorCharacterView>();
            SetRef(view, "animator", animator);
            SetRef(view, "rig", rig);
            return go;
        }

        private static void EnemyPrefabs()
        {
            Enemy<RiflemanBrain>("ENM_Rifleman", "Enemy_Rifleman", new Vector2(0.7f, 1.4f), false, new Color(0.5f, 0.5f, 0.55f), "Characters/Grunt_Legion.png");
            Enemy<GrenadierBrain>("ENM_Grenadier", "Enemy_Grenadier", new Vector2(0.7f, 1.4f), true, new Color(0.45f, 0.5f, 0.45f), "Characters/Grunt_Legion.png");
            Enemy<GatlingCartBrain>("ENM_GatlingCart", "Enemy_GatlingCart", new Vector2(1.8f, 1.2f), true, new Color(0.4f, 0.4f, 0.45f), "Characters/Mech_Legion.png");
        }

        private static void Enemy<TBrain>(string prefabName, string dataName, Vector2 size, bool kinematic, Color color, string sprite) where TBrain : MonoBehaviour
        {
            var go = Character(prefabName, Layers.Enemy, size, sprite, color, "AC_Enemy", out var rig, out var view, out var animator);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = kinematic ? RigidbodyType2D.Kinematic : RigidbodyType2D.Dynamic;
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            var mat = NoFriction();
            if (mat != null) rb.sharedMaterial = mat;
            Collider2D col;
            if (size.x > 1.2f) { var b = go.AddComponent<BoxCollider2D>(); b.size = size; b.offset = new Vector2(0, size.y * 0.5f); col = b; }
            else { var c = go.AddComponent<CapsuleCollider2D>(); c.size = size; c.offset = new Vector2(0, size.y * 0.5f); col = c; }
            var health = go.AddComponent<Health>();
            var hb = go.AddComponent<Hurtbox>();
            SetRef(hb, "receiver", health);
            var icon = SpriteChild(rig.gameObject, "TelegraphIcon", Spr("UI/Icon_Alert.png"), Color.red, new Vector2(0.4f, 0.6f), "Characters", new Vector3(0, size.y + 0.6f, 0));
            icon.gameObject.SetActive(false);
            SetRef(view, "telegraphIcon", icon.gameObject);
            var actor = go.AddComponent<EnemyActor>();
            SetRef(actor, "view", view);
            SetRef(actor, "bodyCollider", col);
            SetRef(actor, "enemyKilled", Ev<EnemyKilledEventChannel>("EnemyKilled"));
            SetRef(actor, "hitStop", Ev<FloatEventChannel>("HitStop"));
            SetRef(actor, "sfx", Ev<AudioCueEventChannel>("Sfx"));
            var brain = go.AddComponent<TBrain>();
            var data = Asset<EnemyData>("Enemies/" + dataName);
            SetRef(brain, "data", data);
            go.AddComponent<HitFlash>();
            var saved = Save(go, "Enemies/" + prefabName);
            SetRef(data, "prefab", saved.GetComponent<EnemyActor>());
        }

        private static void Boss()
        {
            var size = new Vector2(4f, 2.6f);
            var go = Character("BOSS_ScarabCrusher", Layers.Enemy, size, "Characters/Mech_Legion.png", new Color(0.35f, 0.3f, 0.3f), "AC_Boss", out var rig, out var view, out var animator);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.freezeRotation = true;
            var body = go.AddComponent<BoxCollider2D>();
            body.size = size;
            body.offset = new Vector2(0f, size.y * 0.5f);
            var health = go.AddComponent<Health>();
            var bodyHb = go.AddComponent<Hurtbox>();
            SetRef(bodyHb, "receiver", health);

            var weak = Child(go, "WeakSpot", new Vector3(0, 2.9f, 0));
            weak.layer = Layers.Enemy;
            var wc = weak.AddComponent<BoxCollider2D>();
            wc.size = new Vector2(1f, 0.8f);
            wc.isTrigger = true;
            var weakHb = weak.AddComponent<Hurtbox>();
            SetRef(weakHb, "receiver", health);
            weak.SetActive(false);

            var krane = SpriteChild(rig.gameObject, "Krane", Spr("Characters/Heroine.png"), new Color(0.6f, 0.2f, 0.5f), new Vector2(0.6f, 1f), "Characters", new Vector3(0, 3.1f, 0));
            var pivot = Child(go, "KraneEjectPivot", new Vector3(0, 3.1f, 0));
            krane.transform.SetParent(pivot.transform, false);
            krane.transform.localPosition = Vector3.zero;

            go.AddComponent<HitFlash>();
            var brain = go.AddComponent<ScarabCrusherBrain>();
            SetRef(brain, "data", Asset<BossData>("Enemies/Boss_ScarabCrusher"));
            SetRef(brain, "view", view);
            SetRef(brain, "bodyHurtbox", bodyHb);
            SetRef(brain, "weakSpotHurtbox", weakHb);
            SetRef(brain, "shellMarkerPrefab", Prefab<TimedVfx>("VFX/VFX_ShellMarker"));
            SetRef(brain, "kraneEjectPivot", pivot.transform);
            SetRef(brain, "bossDefeated", Ev<VoidEventChannel>("BossDefeated"));
            SetRef(brain, "bossHealthChanged", Ev<FloatEventChannel>("BossHealthChanged"));
            SetRef(brain, "scoreAward", Ev<ScoreAwardEventChannel>("ScoreAward"));
            SetRef(brain, "shakeChannel", Ev<CameraShakeEventChannel>("CameraShake"));
            SetRef(brain, "hitStop", Ev<FloatEventChannel>("HitStop"));
            SetRef(brain, "sfx", Ev<AudioCueEventChannel>("Sfx"));
            SetRef(brain, "music", Ev<MusicEventChannel>("Music"));
            SetRef(brain, "bossMusic", Cue<AudioCue>("Music_Boss"));
            Save(go, "Enemies/BOSS_ScarabCrusher");
        }

        private static void PlayerPrefab()
        {
            var size = new Vector2(0.7f, 1.4f);
            var go = Character("Player", Layers.Player, size, "Characters/Heroine.png", new Color(0.4f, 0.55f, 0.3f), "AC_Player", out var rig, out var view, out var animator);
            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            rb.freezeRotation = true;
            var mat = NoFriction();
            if (mat != null) rb.sharedMaterial = mat;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = size;
            box.offset = new Vector2(0f, 0.7f);

            var mF = Child(rig.gameObject, "MuzzleForward", new Vector3(0.6f, 0.95f, 0));
            var mU = Child(rig.gameObject, "MuzzleUp", new Vector3(0.1f, 1.6f, 0));
            var mD = Child(rig.gameObject, "MuzzleDown", new Vector3(0.1f, 0.2f, 0));
            var mC = Child(rig.gameObject, "MuzzleCrouch", new Vector3(0.6f, 0.55f, 0));
            var throwOrigin = Child(rig.gameObject, "ThrowOrigin", new Vector3(0.3f, 1.2f, 0));

            var health = go.AddComponent<Health>();
            health.Configure(1f, Team.Player);
            var hb = go.AddComponent<Hurtbox>();
            SetRef(hb, "receiver", health);

            var holder = go.AddComponent<WeaponHolder>();
            SetRef(holder, "sfx", Ev<AudioCueEventChannel>("Sfx"));
            SetRef(holder, "casingPrefab", Prefab<TimedVfx>("VFX/VFX_Casing"));
            var melee = go.AddComponent<MeleeAttack>();
            var thrower = go.AddComponent<GrenadeThrower>();
            SetRef(thrower, "throwOrigin", throwOrigin.transform);
            SetRef(thrower, "sfx", Ev<AudioCueEventChannel>("Sfx"));
            var blink = go.AddComponent<BlinkEffect>();
            var flash = go.AddComponent<HitFlash>();

            var data = Asset<PlayerData>("Player/PlayerData_Rhea");
            var controller = go.AddComponent<PlayerController>();
            SetRef(controller, "data", data);
            SetRef(controller, "view", view);

            var combat = go.AddComponent<PlayerCombat>();
            SetRef(combat, "data", data);
            SetRef(combat, "pistol", Asset<WeaponData>("Weapons/Weapon_Pistol"));
            SetRef(combat, "grenade", Asset<ThrowableData>("Weapons/Throwable_Grenade"));
            SetRef(combat, "weaponHolder", holder);
            SetRef(combat, "melee", melee);
            SetRef(combat, "thrower", thrower);
            SetRef(combat, "muzzleForward", mF.transform);
            SetRef(combat, "muzzleUp", mU.transform);
            SetRef(combat, "muzzleDown", mD.transform);
            SetRef(combat, "muzzleCrouch", mC.transform);
            SetRef(combat, "grenadesChanged", Ev<IntEventChannel>("GrenadesChanged"));
            SetRef(combat, "ammoChanged", Ev<AmmoEventChannel>("AmmoChanged"));

            var life = go.AddComponent<PlayerLifecycle>();
            SetRef(life, "data", data);
            SetRef(life, "health", health);
            SetRef(life, "controller", controller);
            SetRef(life, "combat", combat);
            SetRef(life, "blink", blink);
            SetRef(life, "view", view);
            SetRef(life, "playerDied", Ev<VoidEventChannel>("PlayerDied"));
            SetRef(life, "playerRespawned", Ev<VoidEventChannel>("PlayerRespawned"));
            SetRef(life, "sfx", Ev<AudioCueEventChannel>("Sfx"));
            SetRef(life, "deathCue", Cue<AudioCue>("SFX_PlayerDeath"));
            SetRef(life, "hitStop", Ev<FloatEventChannel>("HitStop"));
            Save(go, "Player/Player");
        }

        private static void UiPrefabs()
        {
            // Score popup (world-space TMP)
            var go = new GameObject("UI_ScorePopup");
            go.layer = Layers.Body;
            var tmp = go.AddComponent<TMPro.TextMeshPro>();
            tmp.text = "100";
            tmp.fontSize = 3f;
            tmp.alignment = TMPro.TextAlignmentOptions.Center;
            tmp.sortingLayerID = SortingLayer.NameToID("UIWorld");
            var popup = go.AddComponent<ScorePopup>();
            SetRef(popup, "label", tmp);
            Save(go, "UI/UI_ScorePopup");

            HudBuilder.Run();
        }

        private static void PoolPrewarm()
        {
            var data = Asset<PoolPrewarmData>("Rules/PoolPrewarm_Stage1");
            var list = new (string path, int pre, int max)[]
            {
                ("Projectiles/PRJ_PlayerBullet", 48, 128), ("Projectiles/PRJ_ShotgunPellet", 20, 60), ("Projectiles/PRJ_Rocket", 6, 16),
                ("Projectiles/PRJ_PlayerGrenade", 6, 12), ("Projectiles/PRJ_EnemyBullet", 32, 96), ("Projectiles/PRJ_EnemyGrenade", 6, 12),
                ("Projectiles/PRJ_BossShell", 6, 12), ("VFX/VFX_ExplosionSmall", 12, 24), ("VFX/VFX_ExplosionLarge", 4, 8),
                ("VFX/VFX_MuzzleFlash", 8, 16), ("VFX/VFX_Casing", 24, 64), ("VFX/VFX_HitSpark", 16, 32), ("VFX/VFX_SpiceCloud", 4, 8),
                ("VFX/VFX_Dust", 6, 12), ("VFX/VFX_ShellMarker", 4, 8), ("Pickups/Pickup", 8, 16), ("UI/UI_ScorePopup", 12, 24),
                ("Enemies/ENM_Rifleman", 8, 12), ("Enemies/ENM_Grenadier", 3, 5), ("Enemies/ENM_GatlingCart", 2, 3)
            };
            SetArraySize(data, "entries", list.Length);
            for (int i = 0; i < list.Length; i++)
            {
                SetArrayElementRef(data, "entries", i, "prefab", Prefab<PooledObject>(list[i].path));
                SetArrayElementInt(data, "entries", i, "prewarm", list[i].pre);
                SetArrayElementInt(data, "entries", i, "max", list[i].max);
            }
        }
    }
}
