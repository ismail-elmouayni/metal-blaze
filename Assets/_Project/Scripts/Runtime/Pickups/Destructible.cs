using MetalSlugX.Audio;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Pickups
{
    /// <summary>Market stall: breaks after N hits, awards score and drops exactly one pickup.</summary>
    [RequireComponent(typeof(Health))]
    public sealed class Destructible : MonoBehaviour
    {
        [SerializeField] private DestructibleData data;
        [SerializeField] private SpriteRenderer intact;
        [SerializeField] private SpriteRenderer broken;
        [SerializeField] private Pickup pickupPrefab;
        [SerializeField] private ScoreAwardEventChannel scoreAward;
        [SerializeField] private AudioCueEventChannel sfx;

        private Health _health;
        private Collider2D[] _colliders;
        private IPoolService _pool;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _colliders = GetComponents<Collider2D>();
            if (data == null) { Debug.LogError("Destructible: data missing.", this); return; }
            _health.Configure(data.MaxHp, Team.Neutral);
            if (broken != null) broken.enabled = false;
        }

        private void Start() => ServiceRegistry.TryGet(out _pool);
        private void OnEnable() { if (_health != null) _health.Died += OnDied; }
        private void OnDisable() { if (_health != null) _health.Died -= OnDied; }

        private void OnDied(DamageInfo info)
        {
            Vector2 pos = transform.position;
            if (scoreAward != null) scoreAward.Raise(new ScoreAward(data.Score, pos));
            if (_pool != null)
            {
                if (pickupPrefab != null && data.Drop != null)
                    _pool.Spawn(pickupPrefab, pos + Vector2.up * 0.8f, Quaternion.identity).Setup(data.Drop, new Vector2(0.5f, 4f));
                if (data.BreakVfx != null) _pool.Spawn(data.BreakVfx, pos + Vector2.up * 0.5f, Quaternion.identity);
            }
            if (sfx != null) sfx.Play(data.BreakCue, pos);
            for (int i = 0; i < _colliders.Length; i++) _colliders[i].enabled = false;
            if (intact != null) intact.enabled = false;
            if (broken != null) broken.enabled = true;
        }
    }
}
