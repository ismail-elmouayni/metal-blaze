using MetalSlugX.Core;
using TMPro;
using UnityEngine;

namespace MetalSlugX.UI
{
    /// <summary>Centre-screen banner (mission start, GO!, WARNING...). Unscaled time.</summary>
    public sealed class BannerView : MonoBehaviour, IBannerService
    {
        [SerializeField] private TMP_Text label;
        [SerializeField] private GameObject root;

        private float _remaining;

        private void Awake()
        {
            ServiceRegistry.Register<IBannerService>(this);
            SetVisible(false);
        }

        private void OnDestroy() => ServiceRegistry.Unregister<IBannerService>(this);

        public void Show(string text, float seconds)
        {
            if (label != null) label.text = text;
            _remaining = seconds;
            SetVisible(seconds > 0f);
        }

        public void Hide()
        {
            _remaining = 0f;
            SetVisible(false);
        }

        private void Update()
        {
            if (_remaining <= 0f) return;
            _remaining -= Time.unscaledDeltaTime;
            if (_remaining <= 0f) SetVisible(false);
        }

        private void SetVisible(bool on)
        {
            var target = root != null ? root : (label != null ? label.gameObject : null);
            if (target != null) target.SetActive(on);
        }
    }
}
