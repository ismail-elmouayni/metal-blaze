using System.Collections.Generic;
using MetalSlugX.Core;
using UnityEngine;

namespace MetalSlugX.Audio
{
    /// <summary>16 round-robin SFX voices + 2 crossfading music sources. Unscaled time.</summary>
    public sealed class AudioService : MonoBehaviour, IAudioService
    {
        [SerializeField, Min(4)] private int voices = 16;
        [SerializeField] private AudioCueEventChannel sfxChannel;
        [SerializeField] private MusicEventChannel musicChannel;
        [SerializeField] private VoidEventChannel bossDefeated;

        private AudioSource[] _sfx;
        private readonly AudioSource[] _music = new AudioSource[2];
        private readonly float[] _gain = new float[2];   // current fade fraction per music source (0..1)
        private readonly int[] _dir = new int[2];        // +1 fading in, -1 fading out, 0 steady
        private int _nextVoice;
        private float _fadeDuration = 0.5f;
        private float _musicCueVolume = 1f;
        private AudioCue _currentMusic;
        private readonly Dictionary<AudioCue, float> _lastPlayed = new Dictionary<AudioCue, float>();
        private ISettingsStore _store;
        private VolumeModel _volumes;

        public VolumeModel Volumes
        {
            get { EnsureInit(); return _volumes; }
        }

        private void Awake() => EnsureInit();

        private void EnsureInit()
        {
            if (_volumes != null) return;
            _volumes = new VolumeModel();
            _store = new PlayerPrefsSettingsStore();
            _store.LoadVolumes(_volumes);

            _sfx = new AudioSource[Mathf.Max(4, voices)];
            for (int i = 0; i < _sfx.Length; i++) _sfx[i] = CreateSource("Sfx" + i);
            for (int i = 0; i < _music.Length; i++)
            {
                _music[i] = CreateSource("Music" + i);
                _music[i].loop = true;
            }
            ApplyVolumes();
        }

        private AudioSource CreateSource(string sourceName)
        {
            var go = new GameObject(sourceName);
            go.transform.SetParent(transform, false);
            var src = go.AddComponent<AudioSource>();
            src.playOnAwake = false;
            src.spatialBlend = 0f;
            src.ignoreListenerPause = true;
            return src;
        }

        private void OnEnable()
        {
            if (sfxChannel != null) sfxChannel.Raised += OnSfx;
            if (musicChannel != null) musicChannel.Raised += OnMusic;
            if (bossDefeated != null) bossDefeated.Raised += OnBossDefeated;
        }

        private void OnDisable()
        {
            if (sfxChannel != null) sfxChannel.Raised -= OnSfx;
            if (musicChannel != null) musicChannel.Raised -= OnMusic;
            if (bossDefeated != null) bossDefeated.Raised -= OnBossDefeated;
        }

        private void OnSfx(AudioCueRequest r) => Play(r.Cue, r.Position);
        private void OnMusic(AudioCue cue) => PlayMusic(cue);
        private void OnBossDefeated() => PlayMusic(null, 1f);

        public void Play(AudioCue cue, Vector2 pos)
        {
            if (cue == null) return;
            EnsureInit();
            float now = Time.unscaledTime;
            if (_lastPlayed.TryGetValue(cue, out var last) && now - last < cue.MinInterval) return;
            var clip = cue.PickClip();
            if (clip == null) return;
            _lastPlayed[cue] = now;

            var src = _sfx[_nextVoice];
            _nextVoice = (_nextVoice + 1) % _sfx.Length;
            src.Stop();
            src.clip = clip;
            src.loop = cue.Loop;
            src.volume = _volumes.EffectiveSfx(cue.Volume);
            src.pitch = Random.Range(cue.PitchRange.x, cue.PitchRange.y);
            src.Play();
        }

        /// <summary>
        /// Crossfades to a new track. Each source keeps its own fade fraction, so switching mid-fade continues from the
        /// current levels instead of cutting the old track or restarting the fade at full volume.
        /// </summary>
        public void PlayMusic(AudioCue track, float fade = 0.5f)
        {
            EnsureInit();
            if (track == _currentMusic && track != null) return;
            _currentMusic = track;
            _fadeDuration = Mathf.Max(0.01f, fade);

            var clip = track != null ? track.PickClip() : null;
            if (clip == null)
            {
                _dir[0] = _dir[1] = -1; // fade everything out
                return;
            }

            // The new track takes the quieter source; the other one fades out.
            int next = _gain[0] <= _gain[1] ? 0 : 1;
            _musicCueVolume = track.Volume;
            _dir[next] = 1;
            _dir[1 - next] = -1;
            var src = _music[next];
            src.clip = clip;
            src.Play();
        }

        public void SetDuck(float duck)
        {
            EnsureInit();
            _volumes.Duck = duck;
            ApplyMusicVolumes();
        }

        public void ApplyVolumes()
        {
            EnsureInit();
            AudioListener.volume = _volumes.Master;
            ApplyMusicVolumes();
        }

        private void ApplyMusicVolumes()
        {
            float target = _volumes.EffectiveMusic(_musicCueVolume);
            for (int i = 0; i < _music.Length; i++)
                if (_music[i].isPlaying) _music[i].volume = target * _gain[i];
        }

        private void Update()
        {
            if (_volumes == null || (_dir[0] == 0 && _dir[1] == 0)) return;
            float step = Time.unscaledDeltaTime / _fadeDuration;
            for (int i = 0; i < _music.Length; i++)
            {
                if (_dir[i] == 0) continue;
                _gain[i] = Mathf.Clamp01(_gain[i] + _dir[i] * step);
                if (_dir[i] > 0 && _gain[i] >= 1f) _dir[i] = 0;
                else if (_dir[i] < 0 && _gain[i] <= 0f)
                {
                    _dir[i] = 0;
                    _music[i].Stop();
                }
            }
            ApplyMusicVolumes();
        }

        public void SaveVolumes() => _store?.SaveVolumes(_volumes);
    }
}
