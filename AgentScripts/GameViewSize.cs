// Sets the Game view to a fixed 1280x720 so the pixel perfect camera renders at an exact 2x of the 640x360 reference (used for captures).
using System; using System.Reflection; using UnityEditor; using UnityEngine;
public static class GameViewSize {
  public static string Set720() {
    var T = typeof(Editor).Assembly;
    var sizesType = T.GetType("UnityEditor.GameViewSizes");
    var singleton = typeof(ScriptableSingleton<>).MakeGenericType(sizesType);
    var instance = singleton.GetProperty("instance").GetValue(null);
    var group = sizesType.GetMethod("GetGroup").Invoke(instance, new object[]{ 0 }); // Standalone
    var gType = group.GetType();
    var sizeType = T.GetType("UnityEditor.GameViewSize");
    var enumType = T.GetType("UnityEditor.GameViewSizeType");
    var size = Activator.CreateInstance(sizeType, new object[]{ Enum.ToObject(enumType, 1), 1280, 720, "MB 1280x720" });
    int count = (int)gType.GetMethod("GetTotalCount").Invoke(group, null);
    int idx = -1;
    for (int i = 0; i < count; i++) { var s = gType.GetMethod("GetGameViewSize").Invoke(group, new object[]{ i }); if ((string)sizeType.GetProperty("baseText").GetValue(s) == "MB 1280x720") { idx = i; break; } }
    if (idx < 0) { gType.GetMethod("AddCustomSize").Invoke(group, new object[]{ size }); idx = count; }
    var gv = EditorWindow.GetWindow(T.GetType("UnityEditor.GameView"));
    gv.GetType().GetProperty("selectedSizeIndex", BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(gv, idx);
    gv.Repaint();
    return "game view size index " + idx;
  }
}
