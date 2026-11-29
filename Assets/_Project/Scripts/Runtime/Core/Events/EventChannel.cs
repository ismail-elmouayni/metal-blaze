using System;
using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>ScriptableObject event channel. Listeners subscribe in OnEnable and unsubscribe in OnDisable.</summary>
    public abstract class EventChannel<T> : ScriptableObject
    {
        public event Action<T> Raised;

        public void Raise(T value) => Raised?.Invoke(value);

        // Domain reload is disabled in this project: drop stale subscribers when the asset is unloaded.
        protected virtual void OnDisable() => Raised = null;
    }
}
