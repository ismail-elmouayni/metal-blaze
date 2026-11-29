using UnityEngine;

namespace MetalSlugX.Audio
{
    /// <summary>Volume settings (0..1). Master is applied through AudioListener.volume; duck lowers music only.</summary>
    public sealed class VolumeModel
    {
        public float Master = 0.8f, Music = 0.7f, Sfx = 0.9f;
        public float Duck = 1f;

        public float EffectiveMusic(float cueVolume) => cueVolume * Music * Duck;
        public float EffectiveSfx(float cueVolume) => cueVolume * Sfx;

        public void SetPercent(AudioCategory c, int percent)
        {
            float v = Mathf.Clamp(percent, 0, 100) / 100f;
            if (c == AudioCategory.Music) Music = v; else Sfx = v;
        }

        public int GetPercent(AudioCategory c) => Mathf.RoundToInt((c == AudioCategory.Music ? Music : Sfx) * 100f);

        public void SetMasterPercent(int percent) => Master = Mathf.Clamp(percent, 0, 100) / 100f;
        public int GetMasterPercent() => Mathf.RoundToInt(Master * 100f);
    }
}
