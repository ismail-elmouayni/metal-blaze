using UnityEngine;

namespace MetalSlugX.Audio
{
    public readonly struct AudioCueRequest
    {
        public readonly AudioCue Cue;
        public readonly Vector2 Position;
        public AudioCueRequest(AudioCue cue, Vector2 position) { Cue = cue; Position = position; }
    }
}
