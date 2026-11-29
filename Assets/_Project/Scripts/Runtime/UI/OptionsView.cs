using System;
using MetalSlugX.Audio;
using MetalSlugX.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MetalSlugX.UI
{
    /// <summary>Master / music / sfx sliders (0..100). Saved when closed.</summary>
    public sealed class OptionsView : MonoBehaviour
    {
        [SerializeField] private Slider masterSlider, musicSlider, sfxSlider;
        [SerializeField] private TMP_Text masterLabel, musicLabel, sfxLabel;
        [SerializeField] private Button closeButton;

        private IAudioService _audio;
        private bool _loading;

        public event Action CloseClicked;

        private void OnEnable()
        {
            ServiceRegistry.TryGet(out _audio);
            if (_audio != null)
            {
                _loading = true;
                Setup(masterSlider, _audio.Volumes.GetMasterPercent());
                Setup(musicSlider, _audio.Volumes.GetPercent(AudioCategory.Music));
                Setup(sfxSlider, _audio.Volumes.GetPercent(AudioCategory.Sfx));
                _loading = false;
                RefreshLabels();
            }
            if (masterSlider != null) masterSlider.onValueChanged.AddListener(OnChanged);
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(OnChanged);
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(OnChanged);
            if (closeButton != null) closeButton.onClick.AddListener(OnClose);
            if (masterSlider != null) masterSlider.Select();
        }

        private void OnDisable()
        {
            if (masterSlider != null) masterSlider.onValueChanged.RemoveListener(OnChanged);
            if (musicSlider != null) musicSlider.onValueChanged.RemoveListener(OnChanged);
            if (sfxSlider != null) sfxSlider.onValueChanged.RemoveListener(OnChanged);
            if (closeButton != null) closeButton.onClick.RemoveListener(OnClose);
            Save();
        }

        private static void Setup(Slider s, int percent)
        {
            if (s == null) return;
            s.wholeNumbers = true;
            s.minValue = 0;
            s.maxValue = 100;
            s.value = percent;
        }

        private void OnChanged(float _)
        {
            if (_loading || _audio == null) return;
            _audio.Volumes.SetMasterPercent((int)masterSlider.value);
            _audio.Volumes.SetPercent(AudioCategory.Music, (int)musicSlider.value);
            _audio.Volumes.SetPercent(AudioCategory.Sfx, (int)sfxSlider.value);
            _audio.ApplyVolumes();
            RefreshLabels();
        }

        private void RefreshLabels()
        {
            if (masterLabel != null) masterLabel.text = "MASTER " + (int)masterSlider.value;
            if (musicLabel != null) musicLabel.text = "MUSIC " + (int)musicSlider.value;
            if (sfxLabel != null) sfxLabel.text = "SFX " + (int)sfxSlider.value;
        }

        private void Save()
        {
            if (_audio != null && ServiceRegistry.TryGet<ISettingsStore>(out var store)) store.SaveVolumes(_audio.Volumes);
        }

        private void OnClose() => CloseClicked?.Invoke();
    }
}
