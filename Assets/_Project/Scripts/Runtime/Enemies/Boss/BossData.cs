using System;
using MetalSlugX.Weapons;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    public enum BossAttack : byte { Charge, Shells, Spray, Summon }

    [Serializable]
    public struct BossPhaseData
    {
        public float attackInterval, chargeSpeed, telegraph, shellMarkerLead, weakSpotMultiplier, recoverTime;

        public BossPhaseData(float attackInterval, float chargeSpeed, float telegraph, float shellMarkerLead, float weakSpotMultiplier, float recoverTime)
        {
            this.attackInterval = attackInterval;
            this.chargeSpeed = chargeSpeed;
            this.telegraph = telegraph;
            this.shellMarkerLead = shellMarkerLead;
            this.weakSpotMultiplier = weakSpotMultiplier;
            this.recoverTime = recoverTime;
        }
    }

    [CreateAssetMenu(menuName = "MetalSlugX/Enemies/Boss Data")]
    public sealed class BossData : ScriptableObject
    {
        [SerializeField] private string displayName = "Scarab Crusher";
        [SerializeField, Min(1f)] private float maxHp = 240f;
        [SerializeField, Range(0f, 1f)] private float phase2Threshold = 0.6f;
        [SerializeField, Range(0f, 1f)] private float phase3Threshold = 0.3f;
        [SerializeField, Min(0)] private int score = 10000;
        [SerializeField] private BossPhaseData[] phases =
        {
            new BossPhaseData(3.5f, 8f, 1.0f, 0.8f, 1.0f, 0.8f),
            new BossPhaseData(2.8f, 9f, 0.8f, 0.8f, 1.0f, 0.6f),
            new BossPhaseData(2.0f, 10f, 0.6f, 0.6f, 1.5f, 0.4f)
        };
        [SerializeField, Min(1)] private int shellCount = 3;
        [SerializeField, Min(0f)] private float shellSpacing = 0.3f;
        [SerializeField, Min(0f)] private float shellOffset = 2.5f;
        [SerializeField, Min(0.2f)] private float shellFlight = 1.2f;
        [SerializeField] private ProjectileData shell;
        [SerializeField] private Vector2 shellMuzzle = new Vector2(0f, 3f);
        [SerializeField, Min(1)] private int sprayCount = 5;
        [SerializeField, Min(0f)] private float spraySpreadDeg = 60f;
        [SerializeField] private ProjectileData shrapnel;
        [SerializeField] private Vector2 sprayMuzzle = new Vector2(1.5f, 2f);
        [SerializeField, Min(1f)] private float summonInterval = 15f;
        [SerializeField, Min(1)] private int summonCount = 2;
        [SerializeField] private EnemyData summonEnemy;
        [SerializeField, Min(0f)] private float deathDuration = 3f;
        [SerializeField, Range(0f, 1f)] private float panicAt = 0.1f;
        [SerializeField, Min(5f)] private float arenaWidth = 20f;
        [SerializeField, Min(0f)] private float contactDamage = 1f;
        [SerializeField, Min(0f)] private float introSeconds = 2f;
        [SerializeField, Min(0f)] private float armourBreakSeconds = 1f;
        [SerializeField, Min(0f)] private float chargeEdgeMargin = 2.5f;
        [SerializeField, Min(0.1f)] private float introWalkSpeed = 1.5f;
        [SerializeField, Min(0.05f)] private float chainInterval = 0.25f;
        [SerializeField] private ExplosionData chainExplosion;
        [SerializeField] private Vector2 deathShake = new Vector2(0.5f, 0.4f);
        [SerializeField] private AnimatorOverrideController visualOverride;

        public string DisplayName => displayName;
        public float MaxHp => maxHp;
        public float Phase2Threshold => phase2Threshold;
        public float Phase3Threshold => phase3Threshold;
        public int Score => score;
        public BossPhaseData[] Phases => phases;
        public int ShellCount => shellCount;
        public float ShellSpacing => shellSpacing;
        public float ShellOffset => shellOffset;
        public float ShellFlight => shellFlight;
        public ProjectileData Shell => shell;
        public Vector2 ShellMuzzle => shellMuzzle;
        public int SprayCount => sprayCount;
        public float SpraySpreadDeg => spraySpreadDeg;
        public ProjectileData Shrapnel => shrapnel;
        public Vector2 SprayMuzzle => sprayMuzzle;
        public float SummonInterval => summonInterval;
        public int SummonCount => summonCount;
        public EnemyData SummonEnemy => summonEnemy;
        public float DeathDuration => deathDuration;
        public float PanicAt => panicAt;
        public float ArenaWidth => arenaWidth;
        public float ContactDamage => contactDamage;
        public float IntroSeconds => introSeconds;
        public float ArmourBreakSeconds => armourBreakSeconds;
        public float ChargeEdgeMargin => chargeEdgeMargin;
        public float IntroWalkSpeed => introWalkSpeed;
        public float ChainInterval => chainInterval;
        public ExplosionData ChainExplosion => chainExplosion;
        public Vector2 DeathShake => deathShake;
        public AnimatorOverrideController VisualOverride => visualOverride;
    }
}
