using UnityEngine; using UnityEngine.Rendering.Universal;
public static class ScratchCam { public static string Dump() {
  var c = Camera.main; var p = c.GetComponent<PixelPerfectCamera>();
  return $"screen={Screen.width}x{Screen.height} pixelRect={c.pixelRect} rect={c.rect} ortho={c.orthographicSize} aspect={c.aspect} pos={c.transform.position} ppc={(p==null?"null":p.refResolutionX+"x"+p.refResolutionY+" ppu="+p.assetsPPU+" crop="+p.cropFrame+" zoom="+p.pixelRatio+" upscaleRT="+p.upscaleRT+" enabled="+p.enabled)} scene={UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}";
}}
