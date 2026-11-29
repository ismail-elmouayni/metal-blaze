// Adds a stickDeadzone processor to the <Joystick>/stick Move binding (idempotent).
// Run: unity command script run --file AgentScripts/InputDeadzone.cs --entry InputDeadzone.Run
using System.IO;
using UnityEditor;
using UnityEngine.InputSystem;

public static class InputDeadzone
{
    const string InputPath = "Assets/Settings/InputSystem_Actions.inputactions";

    public static string Run()
    {
        var asset = InputActionAsset.FromJson(File.ReadAllText(InputPath));
        var move = asset.FindActionMap("Player", true).FindAction("Move", true);
        int changed = 0;
        for (int i = 0; i < move.bindings.Count; i++)
        {
            var b = move.bindings[i];
            if (b.isComposite || b.isPartOfComposite || b.path != "<Joystick>/stick") continue;
            if (b.processors != null && b.processors.Contains("stickDeadzone")) continue;
            string processors = string.IsNullOrEmpty(b.processors) ? "stickDeadzone" : b.processors + ",stickDeadzone";
            move.ChangeBinding(i).WithProcessors(processors);
            changed++;
        }
        if (changed > 0)
        {
            File.WriteAllText(InputPath, asset.ToJson());
            AssetDatabase.ImportAsset(InputPath, ImportAssetOptions.ForceUpdate);
        }
        return "joystick bindings updated: " + changed;
    }
}
