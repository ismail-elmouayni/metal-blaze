using System;
using System.Collections.Generic;
using UnityEngine;
using MetalSlugX.Audio;
using MetalSlugX.Core;
using MetalSlugX.Enemies;
using MetalSlugX.Game;
using MetalSlugX.Pickups;
using MetalSlugX.Weapons;

namespace MetalSlugX.Tests.EditMode.Fakes
{
    public sealed class FakeCharacterView : ICharacterView
    {
        public bool Telegraph;
        public int Phase;
        public readonly List<string> Log = new List<string>();
        public void SetFacing(int sign) { }
        public void SetLocomotion(float speed, bool grounded, float verticalSpeed) { }
        public void SetCrouch(bool on) { }
        public void SetAim(int aimIndex) { }
        public void SetTelegraph(bool on) { Telegraph = on; Log.Add("telegraph:" + on); }
        public void PlayAttack(int attackId) { }
        public void PlayMelee() { }
        public void PlayThrow() { }
        public int Deaths; public int LastDeathVariant = -1;
        public void PlayDeath(int variant) { Deaths++; LastDeathVariant = variant; }
        public void SetPhase(int phase) { Phase = phase; }
        public void SetPanic(bool on) { }
        public void ResetView() { }
    }

    /// <summary>Records every projectile creation with the fake clock time so telegraph guarantees (AC-10) can be asserted.</summary>
    public class FakeEnemyContext : IEnemyContext
    {
        public readonly FakeCharacterView FakeView = new FakeCharacterView();
        public float Clock;                       // advanced by the test
        public readonly List<float> FireTimes = new List<float>();
        public readonly List<float> LobTimes = new List<float>();
        public float LastMoveSpeed;
        public bool OnScreen = true;

        public Vector2 Position { get; set; }
        public int Facing { get; set; } = 1;
        public bool IsGrounded { get; set; } = true;
        public Vector2 PlayerPosition { get; set; } = new Vector2(-5f, 0f);
        public bool PlayerAlive { get; set; } = true;
        public ICharacterView View => FakeView;
        public float Gravity { get; set; } = 20f;

        public bool IsOnScreen(float margin) => OnScreen;
        public void MoveHorizontal(float speed) { LastMoveSpeed = speed; }
        public void Face(int sign) { Facing = sign; }
        public void FireProjectile(ProjectileData data, Vector2 localMuzzle, Vector2 direction) { FireTimes.Add(Clock); }
        public void LobProjectile(ProjectileData data, Vector2 localMuzzle, Vector2 velocity) { LobTimes.Add(Clock); }
    }

    public sealed class FakeBossContext : FakeEnemyContext, IBossContext
    {
        public float ArenaMinX { get; set; } = 350f;
        public float ArenaMaxX { get; set; } = 370f;
        public bool ContactDamage, WeakSpot, Invulnerable;
        public float WeakSpotMultiplier;
        public int Summoned;
        public readonly List<float> MarkerTimes = new List<float>();
        public void SetContactDamage(bool on) { ContactDamage = on; }
        public void SetWeakSpotActive(bool active, float multiplier) { WeakSpot = active; WeakSpotMultiplier = multiplier; }
        public void ShowShellMarker(Vector2 groundPoint, float seconds) { MarkerTimes.Add(Clock); }
        public void SummonRiflemen(int count) { Summoned += count; }
        public void SetInvulnerable(bool on) { Invulnerable = on; }
    }

    public sealed class FakeHighScoreStore : IHighScoreStore
    {
        public HighScoreTable Table;
        public int SaveCount;
        public FakeHighScoreStore(int capacity = 5)
        {
            Table = new HighScoreTable(capacity, new[]
            {
                new HighScoreEntry { name = "RHE", score = 50000 }, new HighScoreEntry { name = "BLZ", score = 40000 },
                new HighScoreEntry { name = "SPK", score = 30000 }, new HighScoreEntry { name = "JKL", score = 20000 },
                new HighScoreEntry { name = "ORS", score = 10000 },
            });
        }
        public HighScoreTable Load() => Table;
        public void Save(HighScoreTable table) { Table = table; SaveCount++; }
    }

    public sealed class FakePickupReceiver : IPickupReceiver
    {
        public WeaponData Weapon; public int WeaponAmmo; public int Grenades;
        public void ReceiveWeapon(WeaponData w, int ammo) { Weapon = w; WeaponAmmo = ammo; }
        public void ReceiveGrenades(int n) { Grenades += n; }
    }

    public sealed class FakeSession : IGameSession
    {
        public int Score { get; set; }
        public int Lives { get; set; } = 3;
        public int Credits { get; set; } = 3;
        public int PrisonersRescued { get; set; }
        public int RunBestScore { get; set; }
        public float ElapsedSeconds { get; set; }
        public int ShotsFired { get; set; }
        public int ShotsHit { get; set; }
        public int AccuracyPercent { get; set; }
#pragma warning disable 67
        public event Action<int> ScoreChanged, LivesChanged, CreditsChanged, PrisonersChanged;
        public event Action ExtraLifeAwarded;
#pragma warning restore 67
        public void AddScore(int points) { Score += points; }
        public void AddLife() { Lives++; }
        public void RecordShot() { ShotsFired++; }
        public void RecordHit() { ShotsHit++; }
        public void RecordPrisoner() { PrisonersRescued++; }
        public void Tick(float dt) { ElapsedSeconds += dt; }
    }

    public sealed class FakeFlowHost : IGameFlowHost
    {
        public readonly List<string> Calls = new List<string>();
        public Action PendingSceneLoaded;
        public bool AutoLoadScenes = true;
        public TallyResult LastTally;
        public int ContinueSecondsShown;

        public void LoadScene(string sceneName, Action onLoaded) { Calls.Add("LoadScene:" + sceneName); if (AutoLoadScenes) onLoaded?.Invoke(); else PendingSceneLoaded = onLoaded; }
        public void SetGameplayInput(bool on) { Calls.Add("SetGameplayInput:" + on); }
        public void SetPaused(bool paused) { Calls.Add("SetPaused:" + paused); }
        public void ShowBanner(string text, float seconds) { Calls.Add("ShowBanner:" + text); }
        public void ShowContinue(int seconds, int credits) { ContinueSecondsShown = seconds; Calls.Add("ShowContinue"); }
        public void HideContinue() { Calls.Add("HideContinue"); }
        public void ShowTally(TallyResult r, float lineInterval) { LastTally = r; Calls.Add("ShowTally"); }
        public void ShowNameEntry() { Calls.Add("ShowNameEntry"); }
        public void ShowHighScores(IReadOnlyList<HighScoreEntry> e, int highlightRank) { Calls.Add("ShowHighScores:" + highlightRank); }
        public void ShowGameOver() { Calls.Add("ShowGameOver"); }
        public void RespawnPlayer() { Calls.Add("RespawnPlayer"); }
        public void PlayMusic(AudioCue track) { Calls.Add("PlayMusic"); }
        public void ShowPauseMenu(bool on) { Calls.Add("ShowPauseMenu:" + on); }
        public void HideAllOverlays() { Calls.Add("HideAllOverlays"); }

        public int Count(string prefix) { int n = 0; foreach (var c in Calls) if (c.StartsWith(prefix, StringComparison.Ordinal)) n++; return n; }
        public int IndexOf(string prefix, int from = 0) { for (int i = from; i < Calls.Count; i++) if (Calls[i].StartsWith(prefix, StringComparison.Ordinal)) return i; return -1; }
    }
}
