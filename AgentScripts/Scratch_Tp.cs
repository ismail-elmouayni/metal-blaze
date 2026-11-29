using UnityEngine; using MetalSlugX.Player;
public static class ScratchTp {
  public static string To(float x, float y) {
    var p = Object.FindAnyObjectByType<PlayerController>();
    if (p == null) return "no player";
    var rb = p.GetComponent<Rigidbody2D>();
    rb.position = new Vector2(x, y); rb.linearVelocity = Vector2.zero; p.transform.position = new Vector3(x, y, 0);
    var h = p.GetComponent<MetalSlugX.Core.Health>();
    return $"player at {p.transform.position} dead={(h!=null && h.Model!=null? (!h.Model.IsAlive).ToString():"?")}";
  }
}
