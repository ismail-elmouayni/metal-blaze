using UnityEngine;

namespace MetalSlugX.Core
{
    public interface IPlayerInput
    {
        Vector2 Move { get; }
        bool JumpHeld { get; }
        bool FireHeld { get; }
        bool ConsumeJumpPressed();
        bool ConsumeFirePressed();
        bool ConsumeGrenadePressed();
        /// <summary>False during death/respawn/cutscenes/menus: all reads return neutral values.</summary>
        bool Enabled { get; set; }
    }
}
