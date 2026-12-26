using UnityEngine;

namespace Darace
{
    /// <summary>Works on the finished picture: the glow round lamps and glints, and shafts of light from the sun. Sits on the main camera; switched off it costs nothing. The passes are in Lens.shader.</summary>
    public class Lens : MonoBehaviour
    {
        Material look; Camera cam; readonly RenderTexture[] steps = new RenderTexture[5];
        static readonly int Bloom = Shader.PropertyToID("_Bloom"), Shafts = Shader.PropertyToID("_Shafts"), SunAt = Shader.PropertyToID("_SunAt"), Mixed = Shader.PropertyToID("_Mixed");
        /// <summary>Which way the sun or moon is, and how strong it shines. TownView sets them.</summary>
        public static Vector3 Sun = Vector3.up; public static float SunLight;

        void Awake() { cam = GetComponent<Camera>(); var s = Resources.Load<Shader>("Shaders/Lens"); if (s && s.isSupported) look = new Material(s); enabled = false; }
        /// <summary>Called every frame by TownView. While this is off, Unity draws straight to the screen.</summary>
        public void Wanted() { bool on = look && Effects.Level > Effects.None; if (enabled != on) enabled = on; }

        void OnRenderImage(RenderTexture from, RenderTexture to)
        {
            int w = Mathf.Max(8, from.width / 4), h = Mathf.Max(8, from.height / 4), n = Effects.Level == Effects.Full ? 5 : 4; RenderTexture Small(int a, int b) { var t = RenderTexture.GetTemporary(Mathf.Max(2, a), Mathf.Max(2, b), 0); t.filterMode = FilterMode.Bilinear; t.wrapMode = TextureWrapMode.Clamp; return t; }
            steps[0] = Small(w, h); Graphics.Blit(from, steps[0], look, 0);

            // where the sun is on the screen. Seen from the side or from behind there are no shafts
            var ahead = Vector3.Dot(Sun, cam.transform.forward); float shine = SunLight * Mathf.Clamp01((ahead - 0.45f) * 3); RenderTexture shafts = null;
            if (shine > 0.02f)
            {
                var at = cam.WorldToViewportPoint(cam.transform.position + Sun * 100); float outside = Mathf.Max(Mathf.Abs(at.x - 0.5f), Mathf.Abs(at.y - 0.5f)); shine *= Mathf.Clamp01(1.9f - outside);
                var a = Small(w / 2, h / 2); shafts = Small(w / 2, h / 2); look.SetVector(SunAt, new Vector4(at.x, at.y, 0.75f, 0)); Graphics.Blit(steps[0], a, look, 3); look.SetVector(SunAt, new Vector4(at.x, at.y, 0.75f / 8, 0)); Graphics.Blit(a, shafts, look, 3); RenderTexture.ReleaseTemporary(a);
            }
            for (int i = 1; i < n; i++) { steps[i] = Small(w >> i, h >> i); Graphics.Blit(steps[i - 1], steps[i], look, 1); }
            for (int i = n - 1; i > 0; i--) Graphics.Blit(steps[i], steps[i - 1], look, 2);

            look.SetTexture(Bloom, steps[0]); look.SetTexture(Shafts, shafts ? (Texture)shafts : Texture2D.blackTexture); look.SetVector(Mixed, new Vector4(0.9f / n * 1.6f, shafts ? shine * Config.Shafts : 0, Config.Corners, 0)); Graphics.Blit(from, to, look, 4);
            for (int i = 0; i < n; i++) { RenderTexture.ReleaseTemporary(steps[i]); steps[i] = null; } if (shafts) RenderTexture.ReleaseTemporary(shafts);
        }
    }
}
