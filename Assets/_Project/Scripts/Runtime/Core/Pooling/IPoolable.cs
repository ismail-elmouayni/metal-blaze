namespace MetalSlugX.Core
{
    /// <summary>Pooled objects reset themselves here instead of in Awake/OnEnable.</summary>
    public interface IPoolable
    {
        void OnSpawned();
        void OnDespawned();
    }
}
