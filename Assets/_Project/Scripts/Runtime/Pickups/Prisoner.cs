using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Pickups
{
    /// <summary>Bound hostage: freed by touch, knife or any hit (Team.Neutral). Drops exactly one pickup.</summary>
    public sealed class Prisoner : MonoBehaviour, IDamageable
    {
        [SerializeField] private PrisonerData data;
        [SerializeField] private AnimatorCharacterView view;
        [SerializeField] private Transform dropPoint;
        [SerializeField] private PrisonerRescuedEventChannel rescued;
        [SerializeField] private Pickup pickupPrefab;
        [SerializeField] private bool startHidden;

        private PrisonerModel _model;
        private IPoolService _pool;
        private bool _forced;

        public bool IsAlive => _model != null && _model.Current == PrisonerModel.State.Bound;
        public Team Team => Team.Neutral;
        public PrisonerModel Model => _model;

        private void Awake()
        {
            if (data == null) { Debug.LogError("Prisoner: PrisonerData missing.", this); enabled = false; return; }
            _model = new PrisonerModel(data);
            if (startHidden && !_forced) gameObject.SetActive(false);
        }

        private void Start() => ServiceRegistry.TryGet(out _pool);

        public DamageResult TakeDamage(in DamageInfo info) => Free() ? DamageResult.Interacted : DamageResult.Ignored;

        public void ForceRescue()
        {
            _forced = true;
            if (!gameObject.activeSelf) gameObject.SetActive(true);
            if (_pool == null) ServiceRegistry.TryGet(out _pool);
            Free();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.gameObject.layer == Layers.Player) Free();
        }

        private bool Free()
        {
            if (_model == null || !_model.TryFree()) return false;
            Vector2 pos = transform.position;
            if (rescued != null) rescued.Raise(new PrisonerRescuedEvent(data.DisplayName, pos, data.Points));
            if (view != null) view.PlayDeath(0); // "freed" animation slot of the placeholder controller
            if (_pool != null && pickupPrefab != null && data.Drop != null)
            {
                Vector2 dropPos = dropPoint != null ? (Vector2)dropPoint.position : pos + Vector2.up * 0.5f;
                var drop = _pool.Spawn(pickupPrefab, dropPos, Quaternion.identity);
                drop.Setup(data.Drop, new Vector2(1.5f, 5f));
            }
            return true;
        }

        private void Update()
        {
            if (_model == null || _model.Current == PrisonerModel.State.Bound) return;
            _model.Tick(Time.deltaTime);
            if (_model.Current == PrisonerModel.State.Leaving)
                transform.position += Vector3.left * (data.LeaveSpeed * Time.deltaTime);
            else if (_model.Current == PrisonerModel.State.Gone)
                gameObject.SetActive(false);
        }
    }
}
