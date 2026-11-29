using UnityEngine;

namespace MetalSlugX.Audio
{
    public enum AudioCategory : byte { Sfx = 0, Music = 1, Voice = 2 }

    [CreateAssetMenu(menuName = "MetalSlugX/Audio/Audio Cue")]
    public sealed class AudioCue : ScriptableObject
    {
        [SerializeField] private AudioClip[] clips = System.Array.Empty<AudioClip>();
        [SerializeField, Range(0f, 1f)] private float volume = 1f;
        [SerializeField] private Vector2 pitchRange = new Vector2(0.95f, 1.05f);
        [SerializeField] private bool loop;
        [SerializeField] private AudioCategory category = AudioCategory.Sfx;
        [SerializeField, Min(0f)] private float minInterval = 0.03f;

        public int ClipCount => clips == null ? 0 : clips.Length;
        public float Volume => volume;
        public Vector2 PitchRange => pitchRange;
        public bool Loop => loop;
        public AudioCategory Category => category;
        public float MinInterval => minInterval;

        public AudioClip PickClip()
        {
            if (clips == null || clips.Length == 0) return null;
            return clips.Length == 1 ? clips[0] : clips[Random.Range(0, clips.Length)];
        }
    }
}
