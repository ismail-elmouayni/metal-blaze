using System;
using System.Collections.Generic;
using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>
    /// Minimal service locator for the few cross-scene services (input, audio, session, save, scene loading, time).
    /// Populated by the Systems prefab (see Bootstrapper). Tests register fakes. Gameplay broadcasts use event channels.
    /// </summary>
    public static class ServiceRegistry
    {
        private static readonly Dictionary<Type, object> Services = new Dictionary<Type, object>();

        public static void Register<T>(T service) where T : class
        {
            if (service == null) throw new ArgumentNullException(nameof(service));
            Services[typeof(T)] = service;
        }

        public static void Unregister<T>(T service) where T : class
        {
            if (Services.TryGetValue(typeof(T), out var current) && ReferenceEquals(current, service))
                Services.Remove(typeof(T));
        }

        public static bool TryGet<T>(out T service) where T : class
        {
            if (Services.TryGetValue(typeof(T), out var obj) && obj is T typed)
            {
                service = typed;
                return true;
            }
            service = null;
            return false;
        }

        public static T Get<T>() where T : class
        {
            if (TryGet<T>(out var service)) return service;
            throw new InvalidOperationException($"Service {typeof(T).Name} is not registered. Is the Systems prefab loaded?");
        }

        public static void Clear() => Services.Clear();

        // Enter Play Mode options disable domain reload in this project: statics must be reset explicitly.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Services.Clear();
    }
}
