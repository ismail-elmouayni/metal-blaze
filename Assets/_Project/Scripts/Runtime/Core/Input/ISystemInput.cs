using System;
using UnityEngine;

namespace MetalSlugX.Core
{
    public interface ISystemInput
    {
        event Action StartPressed;
        event Action PausePressed;
        event Action CancelPressed;
        event Action GamepadLost;
        event Action SubmitPressed;
        Vector2 Navigate { get; }
    }
}
