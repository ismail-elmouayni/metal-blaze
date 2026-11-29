using UnityEngine;

namespace MetalSlugX.Audio
{
    public sealed class PlayerPrefsSettingsStore : ISettingsStore
    {
        public const string MasterKey = "mbx.vol.master", MusicKey = "mbx.vol.music", SfxKey = "mbx.vol.sfx";

        public void LoadVolumes(VolumeModel m)
        {
            m.Master = PlayerPrefs.GetFloat(MasterKey, 0.8f);
            m.Music = PlayerPrefs.GetFloat(MusicKey, 0.7f);
            m.Sfx = PlayerPrefs.GetFloat(SfxKey, 0.9f);
        }

        public void SaveVolumes(VolumeModel m)
        {
            PlayerPrefs.SetFloat(MasterKey, m.Master);
            PlayerPrefs.SetFloat(MusicKey, m.Music);
            PlayerPrefs.SetFloat(SfxKey, m.Sfx);
            PlayerPrefs.Save();
        }
    }
}
