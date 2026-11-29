using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetalSlugX.Core
{
    [CreateAssetMenu(menuName = "MetalSlugX/Core/Pool Prewarm")]
    public sealed class PoolPrewarmData : ScriptableObject
    {
        [Serializable]
        public struct Entry
        {
            public PooledObject prefab;
            public int prewarm;
            public int max;
        }

        [SerializeField] private Entry[] entries = Array.Empty<Entry>();

        public IReadOnlyList<Entry> Entries => entries;
    }
}
