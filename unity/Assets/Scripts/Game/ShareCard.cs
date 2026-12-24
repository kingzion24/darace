using Darace.Sim;
using UnityEngine;
using UnityEngine.UI;

namespace Darace
{
    /// <summary>Makes the tall picture people post to TikTok, Instagram or WhatsApp.</summary>
    public static class ShareCard
    {
        public static byte[] Make(World w, Route r, Polyline driven, int vehicle, int ms, string name, string line)
        {
            const int Layer = 9; var top = new Vector2(0.5f, 1); var low = new Vector2(0.5f, 0); var g = new GameObject("Share card") { layer = Layer }; g.transform.position = new Vector3(0, 0, 5000);
            var cam = new GameObject("Camera").AddComponent<Camera>(); cam.transform.SetParent(g.transform, false); cam.enabled = false; cam.orthographic = true; cam.cullingMask = 1 << Layer; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Config.Sea; var rt = RenderTexture.GetTemporary(1080, 1920, 16); cam.targetTexture = rt;
            var cg = new GameObject("Canvas") { layer = Layer }; cg.transform.SetParent(g.transform, false); var canvas = cg.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = cam; canvas.planeDistance = 10; var p = cg.transform;

            Ui.Picture(p, "logo", top, 0, -70, 820, 442); var pic = new MapPicture(w, r, 720, 760, driven); var tex = new Texture2D(pic.W, pic.H, TextureFormat.RGBA32, false); tex.LoadRawTextureData(pic.Pixels); tex.Apply();
            var frame = Ui.Panel(p, top, -120, -540, 760, 790, Config.Cream); var raw = Ui.Box(frame.transform, "Map", Vector2.one / 2, 0, 0, 712, 751).gameObject.AddComponent<RawImage>(); raw.texture = tex; // the vehicle stands beside the map, because a road can run anywhere on it
            var v = Ui.Picture(p, VehicleSpec.All[vehicle].Id, top, 400, -935, 190, 444); v.rectTransform.pivot = Vector2.one / 2; v.rectTransform.localRotation = Quaternion.Euler(0, 0, -8);
            Ui.Label(p, $"{r.From} to {r.To}", 64, Config.Cream, top, 0, -1345, 1000, 86); Ui.Label(p, Config.Clock(ms), 210, Config.Sun, top, 0, -1420, 1040, 230, TextAnchor.MiddleCenter, Art.Display); Ui.Label(p, $"{name}, {VehicleSpec.All[vehicle].Name}. {line}", 50, Config.Cream, top, 0, -1650, 1000, 76);
            var band = Ui.Panel(p, low, 0, -40, 1160, 190, Config.Ink); string at = Address(); Ui.Label(band.transform, (at == "" ? "" : "Beat me at " + at + "\n") + "Powered by " + Config.Studio, at == "" ? 56 : 50, Config.Sun, Vector2.one / 2, 0, 14, 1000, 136);

            Canvas.ForceUpdateCanvases(); cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt; var shot = new Texture2D(1080, 1920, TextureFormat.RGB24, false); shot.ReadPixels(new Rect(0, 0, 1080, 1920), 0, 0); shot.Apply(); RenderTexture.active = old; var png = shot.EncodeToPNG();
            cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); Object.Destroy(shot); Object.Destroy(tex); Object.Destroy(g); return png;
        }
        public static string Address()
        {
            if (Config.PlayAt != "" || Application.platform != RuntimePlatform.WebGLPlayer) return Config.PlayAt; string u = Application.absoluteURL; int a = u.IndexOf("://"); if (a >= 0) u = u.Substring(a + 3); int b = u.IndexOfAny(new[] { '/', '?', '#' }); return b >= 0 ? u.Substring(0, b) : u;
        }
    }
}
