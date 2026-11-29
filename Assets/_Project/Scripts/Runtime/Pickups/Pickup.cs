using MetalSlugX.Audio;
using MetalSlugX.Core;
using MetalSlugX.Game;
using MetalSlugX.Player;
using UnityEngine;

namespace MetalSlugX.Pickups
{
    /// <summary>Pooled (drops) or scene-placed collectible. Root on layer Body; trigger child on layer Pickup.</summary>
    public sealed class Pickup : PooledObject
    {
        [SerializeField] private SpriteRenderer spriteRenderer;
        [SerializeField] private Rigidbody2D body;
        [SerializeField] private AudioCueEventChannel sfx;
        [SerializeField] private ScoreAwardEventChannel scoreAward;

        [Tooltip("Scene-placed pickups (lanterns, crates) set their data here; pooled drops use Setup().")]
        [SerializeField] private PickupData placedData;

        [SerializeField, Min(1f)] private float dropLifetime = 12f;

        private PickupData _data;
        private bool _collected;
        private float _age;
        private ICameraBounds _bounds;

        public PickupData Data => _data;

        private void Start()
        {
            if (placedData != null && _data == null && !IsSpawned) SetupPlaced(placedData);
        }

        public void Setup(PickupData data, Vector2 popVelocity)
        {
            Apply(data);
            if (body != null)
            {
                body.bodyType = RigidbodyType2D.Dynamic;
                body.linearVelocity = popVelocity;
            }
        }

        public void SetupPlaced(PickupData data)
        {
            Apply(data);
            if (body != null)
            {
                body.linearVelocity = Vector2.zero;
                body.bodyType = RigidbodyType2D.Kinematic;
            }
        }

        private void Apply(PickupData data)
        {
            _data = data;
            _collected = false;
            if (spriteRenderer != null) spriteRenderer.sprite = data.Sprite;
        }

        public override void OnSpawned()
        {
            base.OnSpawned();
            _collected = false;
            _age = 0f;
            if (_bounds == null) ServiceRegistry.TryGet(out _bounds);
        }

        private void Update()
        {
            if (!IsSpawned) return; // scene-placed pickups never expire
            _age += Time.deltaTime;
            bool behindCamera = _bounds != null && _bounds.LeftEdge - transform.position.x > 6f;
            if (_age >= dropLifetime || behindCamera) ReturnToPool();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (_collected || _data == null || other.gameObject.layer != Layers.Player) return;
            _collected = true;

            ServiceRegistry.TryGet<PlayerCombat>(out var combat);
            ServiceRegistry.TryGet<IGameSession>(out var session);
            Vector2 pos = transform.position;

            if (_data.Kind == PickupKind.Score)
            {
                if (scoreAward != null) scoreAward.Raise(new ScoreAward(_data.Points, pos));
                else session?.AddScore(_data.Points);
            }
            else
            {
                PickupApplier.Apply(_data, combat != null ? combat.Loadout : null, session);
            }

            if (sfx != null)
            {
                sfx.Play(_data.Cue, pos);
                sfx.Play(_data.AnnouncerCue, pos);
            }

            if (IsSpawned) ReturnToPool();
            else gameObject.SetActive(false);
        }
    }
}
