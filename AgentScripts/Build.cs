using MetalSlugX.EditorTools;

/// <summary>
/// Agent entry points for the Metal Blitz builders. Each returns the number of errors (0 = success).
/// Run: unity command script run --file AgentScripts/Build.cs --entry Build.All
/// </summary>
public static class Build
{
    public static int Data() => DataAssetBuilder.Run();
    public static int Prefabs() => PrefabBuilder.Run();
    public static int Animators() => AnimatorBuilder.Run();
    public static int Scenes() => SceneBuilder.Run();
    public static int Validate() => ProjectValidator.Run();

    /// <summary>Project setup (layers, matrix, input) and placeholder art live in the content scripts
    /// (AgentScripts/ProjectSetup.cs, AgentScripts/PlaceholderArt); run those first.</summary>
    public static int All()
    {
        int errors = 0;
        errors += Data();
        errors += Animators();
        errors += Prefabs();
        errors += Data(); // second pass wires data assets that reference prefabs
        errors += Scenes();
        errors += Validate();
        return errors;
    }
}
