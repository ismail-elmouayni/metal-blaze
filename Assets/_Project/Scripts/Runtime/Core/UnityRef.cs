namespace MetalSlugX.Core
{
    /// <summary>Null check that respects Unity fake-null for interface-typed references to destroyed objects.</summary>
    public static class UnityRef
    {
        public static bool IsAlive(object o) => o is UnityEngine.Object u ? u != null : o != null;
    }
}
