namespace MetalSlugX.Core
{
    public interface ITimeService
    {
        bool IsPaused { get; }
        void SetPaused(bool paused);
        void HitStop(float seconds);
    }
}
