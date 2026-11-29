using UnityEngine;

namespace MetalSlugX.Core
{
    /// <summary>Instantiates Resources/Systems.prefab once so Play works from any scene.</summary>
    public static class Bootstrapper
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Boot()
        {
            if (SystemsRoot.Instance != null) return;
            var prefab = Resources.Load<SystemsRoot>("Systems");
            if (prefab == null)
            {
                Debug.LogWarning("Bootstrapper: Resources/Systems.prefab not found (run MetalBlitz/Build prefabs).");
                return;
            }
            var instance = Object.Instantiate(prefab);
            instance.name = "Systems";
            Object.DontDestroyOnLoad(instance.gameObject);
        }
    }
}
