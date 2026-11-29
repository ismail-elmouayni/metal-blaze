using MetalSlugX.Core;

namespace MetalSlugX.Enemies
{
    /// <summary>Implemented by the three brain MonoBehaviours so EnemyActor can drive them without knowing the type.</summary>
    public interface IEnemyBrain
    {
        StateMachine Machine { get; }
        void Begin(IEnemyContext context, EnemyData data, SpawnKind kind);
        void OnDeath();
    }
}
