using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>
    /// Feeds the horizontal speed of a transform (enemies, boss, prisoners move kinematically / by transform) into the
    /// animator's <c>Speed</c> parameter so Idle/Run states switch. The player sets its own locomotion via the view.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AnimatorVelocityDriver : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [SerializeField, Min(1f)] private float smoothing = 20f;

        private Vector3 _last;
        private float _speed;
        private bool _hasSpeed;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            if (animator == null || animator.runtimeAnimatorController == null) return;
            var ps = animator.parameters;
            for (int i = 0; i < ps.Length; i++)
                if (ps[i].nameHash == AnimParams.Speed) { _hasSpeed = true; break; }
        }

        private void OnEnable()
        {
            _last = transform.position;
            _speed = 0f;
        }

        private void Update()
        {
            if (!_hasSpeed) return;
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            Vector3 p = transform.position;
            float v = Mathf.Abs(p.x - _last.x) / dt;
            _last = p;
            if (v > 40f) { _speed = 0f; return; } // teleport (spawn / respawn), not movement
            _speed = Mathf.Lerp(_speed, v, 1f - Mathf.Exp(-smoothing * dt));
            animator.SetFloat(AnimParams.Speed, _speed);
        }
    }
}
