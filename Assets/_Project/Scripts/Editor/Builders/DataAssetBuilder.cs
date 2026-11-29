using MetalSlugX.Audio;
using MetalSlugX.Cameras;
using MetalSlugX.Core;
using MetalSlugX.Enemies;
using MetalSlugX.Game;
using MetalSlugX.Level;
using MetalSlugX.Pickups;
using MetalSlugX.Player;
using MetalSlugX.Weapons;
using UnityEditor;
using UnityEngine;
using static MetalSlugX.EditorTools.BuilderUtil;

namespace MetalSlugX.EditorTools
{
    /// <summary>Creates/updates every ScriptableObject of spec section 4 (idempotent: load-or-create, then set fields).</summary>
    public static class DataAssetBuilder
    {
        public const string Root = "Assets/_Project/Data/";

        public static int Run()
        {
            ResetErrors();
            AssetDatabase.StartAssetEditing();
            try
            {
                Events();
                Cues();
                Rules();
                Explosions();
                Projectiles();
                Weapons();
                PlayerAndCamera();
                Pickups();
                Enemies();
                Level();
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Log($"DataAssetBuilder done, errors: {Errors}");
            return Errors;
        }

        private static T A<T>(string rel) where T : ScriptableObject => LoadOrCreate<T>(Root + rel + ".asset");
        private static T Get<T>(string rel) where T : Object => Load<T>(Root + rel + ".asset");

        // ---- events -------------------------------------------------------------------------------------
        private static void Events()
        {
            foreach (var n in new[] { "PlayerDied", "PlayerRespawned", "BossDefeated", "EncounterLocked", "EncounterCleared",
                                      "MissionStarted", "PlayerShotFired", "PlayerShotHit" })
                A<VoidEventChannel>("Events/EVT_" + n);
            foreach (var n in new[] { "BossHealthChanged", "HitStop" }) A<FloatEventChannel>("Events/EVT_" + n);
            foreach (var n in new[] { "ScoreChanged", "LivesChanged", "CreditsChanged", "PrisonersChanged", "GrenadesChanged" })
                A<IntEventChannel>("Events/EVT_" + n);
            A<AmmoEventChannel>("Events/EVT_AmmoChanged");
            A<EnemyKilledEventChannel>("Events/EVT_EnemyKilled");
            A<ScoreAwardEventChannel>("Events/EVT_ScoreAward");
            A<PrisonerRescuedEventChannel>("Events/EVT_PrisonerRescued");
            A<CameraShakeEventChannel>("Events/EVT_CameraShake");
            A<AudioCueEventChannel>("Events/EVT_Sfx");
            A<MusicEventChannel>("Events/EVT_Music");
        }

        // ---- audio cue shells (clips are assigned by the asset pass) -------------------------------------
        private static void Cues()
        {
            string[] sfx =
            {
                "SFX_Pistol", "SFX_HeavyMG", "SFX_Shotgun", "SFX_Rocket", "SFX_GrenadeThrow", "SFX_ExplosionSmall",
                "SFX_ExplosionLarge", "SFX_Knife", "SFX_EnemyHit", "SFX_EnemyDeath", "SFX_PlayerDeath", "SFX_Telegraph",
                "SFX_SpinUp", "SFX_BossRev", "SFX_Pickup", "SFX_Coin", "SFX_OneUp", "SFX_Checkpoint", "SFX_RescueJingle",
                "SFX_StallBreak", "SFX_UIMove", "SFX_UIConfirm"
            };
            foreach (var n in sfx)
            {
                var cue = A<AudioCue>("Audio/Cues/" + n);
                if (n == "SFX_HeavyMG") SetFloat(cue, "minInterval", 0.07f);
            }
            foreach (var n in new[] { "VO_MissionStart", "VO_HeavyMachineGun", "VO_Shotgun", "VO_RocketLauncher", "VO_MissionComplete" })
                SetEnum(A<AudioCue>("Audio/Cues/" + n), "category", (int)AudioCategory.Voice);
            foreach (var n in new[] { "Music_Title", "Music_Medina", "Music_Boss", "Music_Results" })
            {
                var cue = A<AudioCue>("Audio/Cues/" + n);
                SetEnum(cue, "category", (int)AudioCategory.Music);
                SetBool(cue, "loop", true);
                SetFloat(cue, "minInterval", 0f);
            }
        }

        private static AudioCue Cue(string n) => Get<AudioCue>("Audio/Cues/" + n);

        // ---- rules ---------------------------------------------------------------------------------------
        private static void Rules()
        {
            var rules = A<GameRules>("Rules/GameRules");
            SetRef(rules, "titleMusic", Cue("Music_Title"));
            SetRef(rules, "resultsMusic", Cue("Music_Results"));
            A<ScoringRules>("Rules/ScoringRules");
            A<CameraData>("Rules/CameraData");
        }

        // ---- weapons -------------------------------------------------------------------------------------
        private static void Explosions()
        {
            Explosion("Expl_Rocket", 6f, 1.5f, Layers.PlayerBlastMask, 0.15f, 0.1f, 0f, "SFX_ExplosionSmall");
            Explosion("Expl_Grenade", 5f, 2f, Layers.PlayerBlastMask, 0.15f, 0.1f, 0f, "SFX_ExplosionSmall");
            Explosion("Expl_EnemyGrenade", 1f, 1f, Layers.EnemyBlastMask, 0.1f, 0.1f, 0f, "SFX_ExplosionSmall");
            Explosion("Expl_BossShell", 1f, 1.2f, Layers.EnemyBlastMask, 0.2f, 0.15f, 0f, "SFX_ExplosionLarge");
            Explosion("Expl_CartDeath", 0f, 1.2f, Layers.PlayerBlastMask, 0.15f, 0.2f, 0.04f, "SFX_ExplosionLarge");
            Explosion("Expl_BossChain", 0f, 1.5f, Layers.PlayerBlastMask, 0.5f, 0.4f, 0f, "SFX_ExplosionLarge");
        }

        private static void Explosion(string name, float dmg, float radius, LayerMask mask, float shakeAmp, float shakeDur, float hitStop, string cue)
        {
            var e = A<ExplosionData>("Weapons/Explosions/" + name);
            SetFloat(e, "damage", dmg);
            SetFloat(e, "radius", radius);
            SetMask(e, "damageMask", mask.value);
            SetVector2(e, "shake", new Vector2(shakeAmp, shakeDur));
            SetFloat(e, "hitStop", hitStop);
            SetRef(e, "cue", Cue(cue));
        }

        private static ExplosionData Expl(string n) => Get<ExplosionData>("Weapons/Explosions/" + n);
        private static ProjectileData Proj(string n) => Get<ProjectileData>("Weapons/Projectiles/" + n);

        private static void Projectiles()
        {
            Projectile("Proj_PistolBullet", 1f, 18f, 14f, 0f, 0, 0, Layers.PlayerShotMask, null, false);
            Projectile("Proj_MGBullet", 1f, 22f, 16f, 0f, 0, 0, Layers.PlayerShotMask, null, false);
            Projectile("Proj_ShotgunPellet", 1f, 16f, 6f, 0f, 1, 0, Layers.PlayerShotMask, null, false);
            Projectile("Proj_Rocket", 0f, 12f, 20f, 0f, 0, 0, Layers.PlayerShotMask, "Expl_Rocket", true);
            var g = Projectile("Proj_PlayerGrenade", 0f, 0f, 0f, 20f, 0, 1, (Layers.GroundMask.value & ~(1 << Layers.Platform)) | (1 << Layers.Enemy) | (1 << Layers.Destructible), "Expl_Grenade", true);
            SetFloat(g, "restitution", 0.45f); SetFloat(g, "fuseAfterBounce", 0.6f); SetFloat(g, "lifetime", 3f); SetBool(g, "spin", true);
            Projectile("Proj_EnemyBullet", 1f, 7f, 20f, 0f, 0, 0, Layers.EnemyShotMask, null, false);
            Projectile("Proj_CartBullet", 1f, 6f, 20f, 0f, 0, 0, Layers.EnemyShotMask, null, false);
            var eg = Projectile("Proj_EnemyGrenade", 0f, 0f, 0f, 20f, 0, 0, Layers.EnemyShotMask, "Expl_EnemyGrenade", true);
            SetFloat(eg, "lifetime", 3f); SetBool(eg, "spin", true);
            var bs = Projectile("Proj_BossShell", 0f, 0f, 0f, 20f, 0, 0, Layers.EnemyShotMask, "Expl_BossShell", true);
            SetFloat(bs, "lifetime", 4f);
            Projectile("Proj_BossShrapnel", 1f, 6f, 20f, 0f, 0, 0, Layers.EnemyShotMask, null, false);
        }

        private static ProjectileData Projectile(string name, float dmg, float speed, float range, float gravity, int pierce, int bounces,
            LayerMask mask, string explosion, bool explodeOnTimeout)
        {
            var p = A<ProjectileData>("Weapons/Projectiles/" + name);
            SetFloat(p, "damage", dmg);
            SetFloat(p, "speed", speed);
            SetFloat(p, "maxRange", range);
            SetFloat(p, "gravity", gravity);
            SetInt(p, "pierceCount", pierce);
            SetInt(p, "maxBounces", bounces);
            SetMask(p, "hitMask", mask.value);
            SetRef(p, "explosion", explosion != null ? Expl(explosion) : null);
            SetBool(p, "explodeOnTimeout", explodeOnTimeout);
            return p;
        }

        private static void Weapons()
        {
            Weapon("Weapon_Pistol", "PISTOL", 4f, 1, 0f, SpreadMode.None, true, 0, 0, "Proj_PistolBullet", "SFX_Pistol", null);
            Weapon("Weapon_HeavyMG", "HEAVY MACHINE GUN", 12f, 1, 2f, SpreadMode.Random, false, 200, 300, "Proj_MGBullet", "SFX_HeavyMG", "VO_HeavyMachineGun");
            Weapon("Weapon_Shotgun", "SHOTGUN", 2f, 5, 12f, SpreadMode.Fan, false, 30, 50, "Proj_ShotgunPellet", "SFX_Shotgun", "VO_Shotgun");
            Weapon("Weapon_Rocket", "ROCKET LAUNCHER", 2.5f, 1, 0f, SpreadMode.None, false, 30, 40, "Proj_Rocket", "SFX_Rocket", "VO_RocketLauncher");

            var t = A<ThrowableData>("Weapons/Throwable_Grenade");
            SetRef(t, "projectile", Proj("Proj_PlayerGrenade"));
            SetFloat(t, "throwSpeed", 9f); SetFloat(t, "throwAngleDeg", 50f); SetFloat(t, "lockout", 0.3f);
            SetInt(t, "startCount", 10); SetInt(t, "cap", 20);
            SetRef(t, "throwCue", Cue("SFX_GrenadeThrow"));
        }

        private static void Weapon(string name, string display, float rate, int pellets, float spread, SpreadMode mode, bool infinite,
            int pickupAmmo, int maxAmmo, string projectile, string fireCue, string announcer)
        {
            var w = A<WeaponData>("Weapons/" + name);
            SetString(w, "displayName", display);
            SetFloat(w, "fireRate", rate);
            SetInt(w, "pelletCount", pellets);
            SetFloat(w, "spreadDegrees", spread);
            SetEnum(w, "spreadMode", (int)mode);
            SetBool(w, "infiniteAmmo", infinite);
            SetInt(w, "pickupAmmo", pickupAmmo);
            SetInt(w, "maxAmmo", maxAmmo);
            SetRef(w, "projectile", Proj(projectile));
            SetRef(w, "fireCue", Cue(fireCue));
            SetRef(w, "announcerCue", announcer != null ? Cue(announcer) : null);
        }

        private static WeaponData Wpn(string n) => Get<WeaponData>("Weapons/" + n);

        // ---- player / camera -----------------------------------------------------------------------------
        private static void PlayerAndCamera()
        {
            A<PlayerData>("Player/PlayerData_Rhea");
        }

        // ---- pickups / prisoners / destructible -----------------------------------------------------------
        private static void Pickups()
        {
            WeaponPickup("Pickup_HeavyMG", "HEAVY MACHINE GUN", "Weapon_HeavyMG", 200, "VO_HeavyMachineGun");
            WeaponPickup("Pickup_Shotgun", "SHOTGUN", "Weapon_Shotgun", 30, "VO_Shotgun");
            WeaponPickup("Pickup_Rocket", "ROCKET LAUNCHER", "Weapon_Rocket", 30, "VO_RocketLauncher");

            var gb = A<PickupData>("Pickups/Pickup_GrenadeBox");
            SetEnum(gb, "kind", (int)PickupKind.Grenades); SetString(gb, "displayName", "GRENADES"); SetInt(gb, "amount", 10);
            SetRef(gb, "cue", Cue("SFX_Pickup"));

            ScorePickup("Pickup_Fruit", "FRUIT", 100);
            ScorePickup("Pickup_Saffron", "SAFFRON", 1000);
            ScorePickup("Pickup_GoldLantern", "GOLD LANTERN", 2000);
            ScorePickup("Pickup_Medal", "MEDAL", 500);

            var up = A<PickupData>("Pickups/Pickup_1Up");
            SetEnum(up, "kind", (int)PickupKind.ExtraLife); SetString(up, "displayName", "1UP"); SetRef(up, "cue", Cue("SFX_OneUp"));

            Prisoner("Prisoner_P1", "Youssef the Tea-Seller", "Pickup_HeavyMG");
            Prisoner("Prisoner_P2", "Hamid the Spice Merchant", "Pickup_GrenadeBox");
            Prisoner("Prisoner_P3", "Driss the Weaver", "Pickup_Shotgun");
            Prisoner("Prisoner_P4", "Nadia the Musician", "Pickup_Rocket");
            Prisoner("Prisoner_P5", "Omar the Fountain Keeper", "Pickup_Saffron");

            var d = A<DestructibleData>("Level/Destructible_Stall");
            SetFloat(d, "maxHp", 3f); SetInt(d, "score", 50);
            SetRef(d, "drop", Get<PickupData>("Pickups/Pickup_Fruit"));
            SetRef(d, "breakCue", Cue("SFX_StallBreak"));
        }

        private static void WeaponPickup(string name, string display, string weapon, int amount, string announcer)
        {
            var p = A<PickupData>("Pickups/" + name);
            SetEnum(p, "kind", (int)PickupKind.Weapon);
            SetString(p, "displayName", display);
            SetRef(p, "weapon", Wpn(weapon));
            SetInt(p, "amount", amount);
            SetRef(p, "cue", Cue("SFX_Pickup"));
            SetRef(p, "announcerCue", Cue(announcer));
        }

        private static void ScorePickup(string name, string display, int points)
        {
            var p = A<PickupData>("Pickups/" + name);
            SetEnum(p, "kind", (int)PickupKind.Score);
            SetString(p, "displayName", display);
            SetInt(p, "points", points);
            SetRef(p, "cue", Cue("SFX_Pickup"));
        }

        private static void Prisoner(string name, string display, string drop)
        {
            var p = A<PrisonerData>("Prisoners/" + name);
            SetString(p, "displayName", display);
            SetRef(p, "drop", Get<PickupData>("Pickups/" + drop));
            SetInt(p, "points", 500);
        }

        // ---- enemies -------------------------------------------------------------------------------------
        private static void Enemies()
        {
            var r = A<RiflemanData>("Enemies/Enemy_Rifleman");
            SetFloat(r, "maxHp", 1f); SetFloat(r, "moveSpeed", 2.5f); SetFloat(r, "telegraph", 0.5f); SetFloat(r, "cooldown", 2f);
            SetInt(r, "score", 100); SetInt(r, "deathVariants", 3); SetFloat(r, "stopDistance", 7f);
            SetRef(r, "bullet", Proj("Proj_EnemyBullet")); SetVector2(r, "muzzle", new Vector2(0.5f, 0.9f));
            SetRef(r, "deathCue", Cue("SFX_EnemyDeath"));

            var g = A<GrenadierData>("Enemies/Enemy_Grenadier");
            SetFloat(g, "maxHp", 2f); SetFloat(g, "moveSpeed", 0f); SetFloat(g, "telegraph", 1.2f); SetFloat(g, "cooldown", 3f);
            SetInt(g, "score", 200); SetFloat(g, "aggroRange", 12f); SetFloat(g, "flightTime", 1f);
            SetRef(g, "grenade", Proj("Proj_EnemyGrenade"));
            SetRef(g, "deathCue", Cue("SFX_EnemyDeath"));

            var c = A<GatlingCartData>("Enemies/Enemy_GatlingCart");
            SetFloat(c, "maxHp", 10f); SetFloat(c, "moveSpeed", 0f); SetFloat(c, "telegraph", 1f); SetFloat(c, "cooldown", 2.5f);
            SetInt(c, "score", 500); SetFloat(c, "hitStopOnKill", 0.04f); SetInt(c, "volleys", 3);
            SetFloat(c, "volleyDuration", 0.5f); SetFloat(c, "shotsPerSecond", 8f); SetFloat(c, "volleyGap", 0.3f);
            SetRef(c, "bullet", Proj("Proj_CartBullet")); SetRef(c, "deathExplosion", Expl("Expl_CartDeath"));
            SetRef(c, "deathCue", Cue("SFX_ExplosionLarge"));

            var b = A<BossData>("Enemies/Boss_ScarabCrusher");
            SetFloat(b, "maxHp", 240f); SetInt(b, "score", 10000);
            SetRef(b, "shell", Proj("Proj_BossShell")); SetRef(b, "shrapnel", Proj("Proj_BossShrapnel"));
            SetRef(b, "summonEnemy", r); SetRef(b, "chainExplosion", Expl("Expl_BossChain"));
        }

        // ---- level ---------------------------------------------------------------------------------------
        private static void Level()
        {
            var m = A<MissionData>("Level/Mission_Stage1_Medina");
            SetString(m, "displayName", "MISSION 1 - MEDINA");
            SetString(m, "sceneName", "Stage1_Medina");
            SetRef(m, "music", Cue("Music_Medina"));
            SetRef(m, "bossMusic", Cue("Music_Boss"));
            A<PoolPrewarmData>("Rules/PoolPrewarm_Stage1");
        }
    }
}
