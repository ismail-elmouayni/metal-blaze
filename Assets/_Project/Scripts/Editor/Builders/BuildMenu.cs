using UnityEditor;
using UnityEngine;

namespace MetalSlugX.EditorTools
{
    public static class BuildMenu
    {
        [MenuItem("MetalBlitz/Build/Data Assets")] private static void Data() => Report("Data", DataAssetBuilder.Run());
        [MenuItem("MetalBlitz/Build/Animators")] private static void Animators() => Report("Animators", AnimatorBuilder.Run());
        [MenuItem("MetalBlitz/Build/Prefabs")] private static void Prefabs() => Report("Prefabs", PrefabBuilder.Run());
        [MenuItem("MetalBlitz/Build/Scenes")] private static void Scenes() => Report("Scenes", SceneBuilder.Run());

        [MenuItem("MetalBlitz/Build/All")]
        public static void BuildAll()
        {
            int errors = DataAssetBuilder.Run();
            errors += AnimatorBuilder.Run();
            errors += PrefabBuilder.Run();
            errors += DataAssetBuilder.Run();
            errors += SceneBuilder.Run();
            errors += ProjectValidator.Run();
            Report("All", errors);
        }

        private static void Report(string step, int errors) => Debug.Log($"[MetalBlitz] Build {step}: {errors} error(s)");
    }
}
