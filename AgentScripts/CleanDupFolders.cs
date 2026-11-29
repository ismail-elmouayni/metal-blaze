// Removes empty "Name N" duplicate folders (created by BuilderUtil.EnsureFolder races) under Assets/_Project.
using System.IO; using System.Text.RegularExpressions; using UnityEditor; using UnityEngine;
public static class CleanDupFolders {
  public static string Run() {
    int del=0, skipped=0;
    var re = new Regex(@" \d+$");
    foreach (var guid in AssetDatabase.FindAssets("", new[]{"Assets/_Project"})) {
      var p = AssetDatabase.GUIDToAssetPath(guid);
      if (!AssetDatabase.IsValidFolder(p) || !re.IsMatch(p)) continue;
      if (Directory.GetFileSystemEntries(p).Length > 0 && Directory.GetFiles(p, "*", SearchOption.AllDirectories).Length > 0) { skipped++; continue; }
      if (AssetDatabase.DeleteAsset(p)) del++;
    }
    AssetDatabase.Refresh();
    return $"deleted={del} skippedNonEmpty={skipped}";
  }
}
