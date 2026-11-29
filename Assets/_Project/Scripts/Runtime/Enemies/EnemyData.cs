using MetalSlugX.Audio;
using MetalSlugX.Weapons;
using UnityEngine;

namespace MetalSlugX.Enemies
{
    /// <summary>Common enemy tuning. Subclasses set their own defaults in the constructor.</summary>
    public abstract class EnemyData : ScriptableObject
    {
        [SerializeField] private string displayName = "Enemy";
        [SerializeField] private EnemyActor prefab;
        [SerializeField, Min(0.1f)] private float maxHp = 1f;
        [SerializeField, Min(0f)] private float moveSpeed;
        [SerializeField, Min(0)] private int score = 100;
        [SerializeField, Min(1)] private int deathVariants = 3;
        [SerializeField, Min(0f)] private float corpseSeconds = 1.5f;
        [SerializeField, Min(0f)] private float hitStopOnKill;
        [SerializeField] private AudioCue deathCue;
        [SerializeField] private AnimatorOverrideController visualOverride;
        [SerializeField, Min(0f)] private float telegraph = 0.5f;
        [SerializeField, Min(0f)] private float cooldown = 2f;
        [SerializeField] private ExplosionData deathExplosion;

        public string DisplayName => displayName;
        public EnemyActor Prefab => prefab;
        public float MaxHp => maxHp;
        public float MoveSpeed => moveSpeed;
        public int Score => score;
        public int DeathVariants => deathVariants;
        public float CorpseSeconds => corpseSeconds;
        public float HitStopOnKill => hitStopOnKill;
        public AudioCue DeathCue => deathCue;
        public AnimatorOverrideController VisualOverride => visualOverride;
        public float Telegraph => telegraph;
        public float Cooldown => cooldown;
        public ExplosionData DeathExplosion => deathExplosion;

        protected void SetBase(string name, float hp, float speed, int points, int variants, float tele, float cool, float hitStop)
        {
            displayName = name;
            maxHp = hp;
            moveSpeed = speed;
            score = points;
            deathVariants = variants;
            telegraph = tele;
            cooldown = cool;
            hitStopOnKill = hitStop;
        }
    }
}
