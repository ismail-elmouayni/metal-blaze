using UnityEngine;

namespace MetalSlugX.Audio
{
    public interface IAudioService
    {
        VolumeModel Volumes { get; }
        void Play(AudioCue cue, Vector2 pos);
        void PlayMusic(AudioCue track, float fade = 0.5f);
        void SetDuck(float duck);
        void ApplyVolumes();
    }
}
