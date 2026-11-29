using System.Collections.Generic;
using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>Animator-driven <see cref="ICharacterView"/>. Only sets parameters that exist in the controller.</summary>
    public sealed class AnimatorCharacterView : MonoBehaviour, ICharacterView
    {
        [SerializeField] private Animator animator;
        [SerializeField] private Transform rig;
        [SerializeField] private GameObject telegraphIcon;
        [SerializeField] private AnimatorOverrideController overrideController;

        private readonly HashSet<int> _params = new HashSet<int>();
        private bool _hasLocomotionSample;
        private bool _wasGrounded;

        public Transform Rig => rig;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>(true);
            if (overrideController != null) ApplyOverride(overrideController);
            CacheParams();
        }

        public void ApplyOverride(AnimatorOverrideController controller)
        {
            if (animator == null || controller == null) return;
            animator.runtimeAnimatorController = controller;
            CacheParams();
        }

        private void CacheParams()
        {
            _params.Clear();
            if (animator == null || animator.runtimeAnimatorController == null) return;
            var ps = animator.parameters;
            for (int i = 0; i < ps.Length; i++) _params.Add(ps[i].nameHash);
        }

        private bool Has(int hash) => animator != null && _params.Contains(hash);

        public void SetFacing(int sign)
        {
            if (rig == null || sign == 0) return;
            var s = rig.localScale;
            s.x = Mathf.Abs(s.x) * (sign > 0 ? 1f : -1f);
            rig.localScale = s;
        }

        public void SetLocomotion(float speed, bool grounded, float verticalSpeed)
        {
            if (_hasLocomotionSample && grounded && !_wasGrounded && Has(AnimParams.Land))
                animator.SetTrigger(AnimParams.Land);
            if (!grounded && Has(AnimParams.Land)) animator.ResetTrigger(AnimParams.Land);
            _hasLocomotionSample = true;
            _wasGrounded = grounded;
            if (Has(AnimParams.Speed)) animator.SetFloat(AnimParams.Speed, speed);
            if (Has(AnimParams.Grounded)) animator.SetBool(AnimParams.Grounded, grounded);
            if (Has(AnimParams.VelocityY)) animator.SetFloat(AnimParams.VelocityY, verticalSpeed);
        }

        public void SetCrouch(bool on) { if (Has(AnimParams.Crouch)) animator.SetBool(AnimParams.Crouch, on); }
        public void SetAim(int aimIndex) { if (Has(AnimParams.Aim)) animator.SetInteger(AnimParams.Aim, aimIndex); }

        public void SetTelegraph(bool on)
        {
            if (Has(AnimParams.Telegraph)) animator.SetBool(AnimParams.Telegraph, on);
            if (telegraphIcon != null) telegraphIcon.SetActive(on);
        }

        public void PlayAttack(int attackId)
        {
            if (Has(AnimParams.AttackId)) animator.SetInteger(AnimParams.AttackId, attackId);
            if (Has(AnimParams.Attack)) animator.SetTrigger(AnimParams.Attack);
            if (Has(AnimParams.Fire)) animator.SetTrigger(AnimParams.Fire);
        }

        public void PlayMelee() { if (Has(AnimParams.Melee)) animator.SetTrigger(AnimParams.Melee); }
        public void PlayThrow() { if (Has(AnimParams.Throw)) animator.SetTrigger(AnimParams.Throw); }

        public void PlayDeath(int variant)
        {
            if (Has(AnimParams.DeathVariant)) animator.SetInteger(AnimParams.DeathVariant, variant);
            if (Has(AnimParams.Dead)) animator.SetBool(AnimParams.Dead, true);
        }

        public void SetPhase(int phase) { if (Has(AnimParams.Phase)) animator.SetInteger(AnimParams.Phase, phase); }
        public void SetPanic(bool on) { if (Has(AnimParams.Panic)) animator.SetBool(AnimParams.Panic, on); }

        public void ResetView()
        {
            _hasLocomotionSample = false;
            if (animator != null && animator.runtimeAnimatorController != null && animator.isActiveAndEnabled) animator.Rebind();
            if (Has(AnimParams.Dead)) animator.SetBool(AnimParams.Dead, false);
            if (Has(AnimParams.Telegraph)) animator.SetBool(AnimParams.Telegraph, false);
            if (Has(AnimParams.Panic)) animator.SetBool(AnimParams.Panic, false);
            if (Has(AnimParams.Crouch)) animator.SetBool(AnimParams.Crouch, false);
            if (telegraphIcon != null) telegraphIcon.SetActive(false);
        }
    }
}
