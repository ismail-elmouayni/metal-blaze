namespace MetalSlugX.Core
{
    /// <summary>Logic talks to this; sprites/animators are swappable art.</summary>
    public interface ICharacterView
    {
        void SetFacing(int sign);
        void SetLocomotion(float speed, bool grounded, float verticalSpeed);
        void SetCrouch(bool on);
        void SetAim(int aimIndex);
        void SetTelegraph(bool on);
        void PlayAttack(int attackId);
        void PlayMelee();
        void PlayThrow();
        void PlayDeath(int variant);
        void SetPhase(int phase);
        void SetPanic(bool on);
        void ResetView();
    }
}
