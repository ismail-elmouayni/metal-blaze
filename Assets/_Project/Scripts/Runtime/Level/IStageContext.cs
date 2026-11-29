namespace MetalSlugX.Level
{
    public interface IStageContext
    {
        void ReportPlayerDeath();
        MissionData Mission { get; }
    }
}
