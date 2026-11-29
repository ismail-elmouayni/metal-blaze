namespace MetalSlugX.Audio
{
    public interface ISettingsStore
    {
        void LoadVolumes(VolumeModel m);
        void SaveVolumes(VolumeModel m);
    }
}
