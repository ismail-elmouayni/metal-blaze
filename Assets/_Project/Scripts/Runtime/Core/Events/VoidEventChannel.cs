using System;
using UnityEngine;

namespace MetalSlugX.Core
{
    [CreateAssetMenu(menuName = "MetalSlugX/Events/Void Event", fileName = "VoidEvent")]
    public sealed class VoidEventChannel : ScriptableObject
    {
        public event Action Raised;

        public void Raise() => Raised?.Invoke();

        private void OnDisable() => Raised = null;
    }
}
