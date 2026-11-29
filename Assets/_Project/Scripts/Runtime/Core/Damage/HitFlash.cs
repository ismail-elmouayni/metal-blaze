using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>Short white/red flash when the sibling Health takes damage.</summary>
    public sealed class HitFlash : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer[] renderers;
        [SerializeField] private Material flashMaterial;
        [SerializeField, Min(0f)] private float duration = 0.05f;

        private static readonly Color Tint = new Color(1f, 0.4f, 0.4f);
        private Health _health;
        private Material[] _original;
        private Color[] _originalColor;
        private float _remaining;

        private void Awake()
        {
            _health = GetComponent<Health>();
            if (renderers == null || renderers.Length == 0) renderers = GetComponentsInChildren<SpriteRenderer>(true);
            _original = new Material[renderers.Length];
            _originalColor = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
            {
                _original[i] = renderers[i].sharedMaterial;
                _originalColor[i] = renderers[i].color;
            }
        }

        private void OnEnable()
        {
            if (_health != null) _health.Damaged += OnDamaged;
        }

        private void OnDisable()
        {
            if (_health != null) _health.Damaged -= OnDamaged;
            Restore();
        }

        private void OnDamaged(DamageInfo info)
        {
            _remaining = duration;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                if (flashMaterial != null) renderers[i].sharedMaterial = flashMaterial;
                else renderers[i].color = Tint;
            }
        }

        private void Update()
        {
            if (_remaining <= 0f) return;
            _remaining -= Time.deltaTime;
            if (_remaining <= 0f) Restore();
        }

        private void Restore()
        {
            _remaining = 0f;
            if (renderers == null || _original == null) return;
            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                renderers[i].sharedMaterial = _original[i];
                renderers[i].color = _originalColor[i];
            }
        }
    }
}
