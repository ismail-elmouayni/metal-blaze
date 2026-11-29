namespace MetalSlugX.Core
{
    /// <summary>Plain C# state. No MonoBehaviour inside states: context is injected via constructor so EditMode tests can drive them.</summary>
    public interface IState
    {
        void Enter();
        void Tick(float dt);
        void FixedTick(float dt);
        void Exit();
    }
}
