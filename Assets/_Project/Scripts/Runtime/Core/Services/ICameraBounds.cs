using UnityEngine;

namespace MetalSlugX.Core
{
    public interface ICameraBounds
    {
        Rect View { get; }
        /// <summary>True if p is inside the view expanded by margin (positive margin = more tolerant, outward).</summary>
        bool IsOnScreen(Vector2 p, float margin = 0f);
        float LeftEdge { get; }
        float RightEdge { get; }
    }
}
