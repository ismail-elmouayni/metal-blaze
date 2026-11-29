using System;
using System.Collections.Generic;
using MetalSlugX.Core;
using MetalSlugX.Game;
using TMPro;
using UnityEngine;

namespace MetalSlugX.UI
{
    /// <summary>Top-N table with the new entry highlighted. Start/Submit/Cancel dismiss it.</summary>
    public sealed class HighScoreView : MonoBehaviour
    {
        [SerializeField] private TMP_Text[] rows = Array.Empty<TMP_Text>();
        [SerializeField] private Color normalColor = Color.white;
        [SerializeField] private Color highlightColor = Color.yellow;

        private ISystemInput _input;

        public event Action Dismissed;

        public void Show(IReadOnlyList<HighScoreEntry> entries, int highlightRank)
        {
            gameObject.SetActive(true);
            for (int i = 0; i < rows.Length; i++)
            {
                if (rows[i] == null) continue;
                if (i < entries.Count)
                {
                    rows[i].gameObject.SetActive(true);
                    rows[i].text = (i + 1) + ".  " + entries[i].name + "  " + entries[i].score;
                    rows[i].color = i == highlightRank ? highlightColor : normalColor;
                }
                else rows[i].gameObject.SetActive(false);
            }
        }

        public void Hide() => gameObject.SetActive(false);

        private void OnEnable()
        {
            if (ServiceRegistry.TryGet(out _input))
            {
                _input.StartPressed += OnDismiss;
                _input.SubmitPressed += OnDismiss;
                _input.CancelPressed += OnDismiss;
            }
        }

        private void OnDisable()
        {
            if (_input == null) return;
            _input.StartPressed -= OnDismiss;
            _input.SubmitPressed -= OnDismiss;
            _input.CancelPressed -= OnDismiss;
            _input = null;
        }

        private void OnDismiss() => Dismissed?.Invoke();
    }
}
