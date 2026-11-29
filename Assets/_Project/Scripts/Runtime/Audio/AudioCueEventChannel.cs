using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Audio
{
    [CreateAssetMenu(menuName = "MetalSlugX/Events/Audio Cue Event")]
    public sealed class AudioCueEventChannel : EventChannel<AudioCueRequest>
    {
        /// <summary>Null-safe helper for fire-and-forget cues.</summary>
        public void Play(AudioCue cue, Vector2 position)
        {
            if (cue != null) Raise(new AudioCueRequest(cue, position));
        }
    }
}
