using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetalSlugX.Game
{
    [Serializable]
    public struct HighScoreEntry
    {
        public string name;
        public int score;

        public HighScoreEntry(string name, int score)
        {
            this.name = name;
            this.score = score;
        }
    }

    public sealed class HighScoreTable
    {
        private readonly int _capacity;
        private readonly List<HighScoreEntry> _entries = new List<HighScoreEntry>();

        public HighScoreTable(int capacity, IEnumerable<HighScoreEntry> entries)
        {
            _capacity = Mathf.Max(1, capacity);
            if (entries != null)
            {
                foreach (var e in entries) Insert(e);
            }
        }

        public IReadOnlyList<HighScoreEntry> Entries => _entries;

        public bool Qualifies(int score)
        {
            if (score <= 0) return false;
            return _entries.Count < _capacity || score > _entries[_entries.Count - 1].score;
        }

        /// <summary>Returns rank 0..capacity-1 or -1. Ties: older entry stays ahead.</summary>
        public int Insert(HighScoreEntry e)
        {
            int index = _entries.Count;
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].score < e.score) { index = i; break; }
            }
            if (index >= _capacity) return -1;
            _entries.Insert(index, e);
            if (_entries.Count > _capacity) _entries.RemoveAt(_entries.Count - 1);
            return index;
        }
    }

    public interface IHighScoreStore
    {
        HighScoreTable Load();
        void Save(HighScoreTable table);
    }

    public sealed class PlayerPrefsHighScoreStore : IHighScoreStore
    {
        [Serializable]
        private sealed class Wrapper
        {
            public HighScoreEntry[] entries;
        }

        private readonly string _key;
        private readonly int _capacity;

        public PlayerPrefsHighScoreStore(string key = "mbx.highscores.v1", int capacity = 5)
        {
            _key = key;
            _capacity = capacity;
        }

        public HighScoreTable Load()
        {
            try
            {
                string json = PlayerPrefs.GetString(_key, string.Empty);
                if (!string.IsNullOrEmpty(json))
                {
                    var w = JsonUtility.FromJson<Wrapper>(json);
                    if (w != null && w.entries != null && w.entries.Length > 0)
                        return new HighScoreTable(_capacity, w.entries);
                }
            }
            catch (Exception)
            {
                // corrupt data falls through to defaults
            }
            return new HighScoreTable(_capacity, Defaults());
        }

        public void Save(HighScoreTable table)
        {
            var list = table.Entries;
            var w = new Wrapper { entries = new HighScoreEntry[list.Count] };
            for (int i = 0; i < list.Count; i++) w.entries[i] = list[i];
            PlayerPrefs.SetString(_key, JsonUtility.ToJson(w));
            PlayerPrefs.Save();
        }

        private static HighScoreEntry[] Defaults() => new[]
        {
            new HighScoreEntry("RHE", 50000), new HighScoreEntry("BLZ", 40000), new HighScoreEntry("SPK", 30000),
            new HighScoreEntry("JKL", 20000), new HighScoreEntry("ORS", 10000)
        };
    }
}
