using UnityEditor; using UnityEngine; using System.Text;
public static class ScratchInfo {
  public static string Dump(string path) {
    var sb = new StringBuilder();
    foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite s) sb.AppendLine($"{s.name} {s.rect.width}x{s.rect.height} pv=({s.pivot.x/s.rect.width:F2},{s.pivot.y/s.rect.height:F2}) ppu={s.pixelsPerUnit}");
    if (sb.Length==0) { var t=AssetDatabase.LoadAssetAtPath<Texture2D>(path); sb.AppendLine(t? $"tex {t.width}x{t.height}":"none"); }
    return sb.ToString();
  }
}
