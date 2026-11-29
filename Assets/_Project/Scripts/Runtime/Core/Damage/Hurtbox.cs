using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>Marks a collider as hittable and forwards damage to its receiver (Health, Prisoner...).</summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class Hurtbox : MonoBehaviour
    {
        [SerializeField] private MonoBehaviour receiver;
        [SerializeField, Min(0f)] private float damageMultiplier = 1f;

        private Collider2D[] _colliders;
        private IDamageable _receiver;

        public IDamageable Receiver
        {
            get
            {
                if (_receiver == null && receiver != null) _receiver = receiver as IDamageable;
                return _receiver;
            }
        }

        public float Multiplier => damageMultiplier;

        public void SetMultiplier(float m) => damageMultiplier = m;

        /// <summary>Runtime binding (tests, procedural setup). The behaviour must implement IDamageable.</summary>
        public void Bind(MonoBehaviour newReceiver)
        {
            receiver = newReceiver;
            _receiver = newReceiver as IDamageable;
        }

        public DamageResult Hit(in DamageInfo info)
        {
            var r = Receiver;
            if (r == null) return DamageResult.Ignored;
            return r.TakeDamage(info.WithAmount(info.Amount * damageMultiplier));
        }

        private void Awake() => _colliders = GetComponents<Collider2D>();

        private void OnEnable()
        {
            if (_colliders == null) _colliders = GetComponents<Collider2D>();
            for (int i = 0; i < _colliders.Length; i++) HurtboxRegistry.Register(_colliders[i], this);
        }

        private void OnDisable()
        {
            if (_colliders == null) return;
            for (int i = 0; i < _colliders.Length; i++) HurtboxRegistry.Unregister(_colliders[i], this);
        }
    }
}
