using System;
using System.Collections.Generic;
using Darace.Sim;
using UnityEngine;

namespace Darace
{
    /// <summary>
    /// Water that mirrors the town (planar reflection): before the picture is drawn, the town is drawn once more, small, as seen from under the water. Sea.shader and Puddle.shader read that picture.
    /// Only one level can be mirrored at a time, so the nearest water wins: the sea, a river, or on a computer the puddles in the road ahead. Where no water is near it draws nothing and costs nothing.
    /// </summary>
    [DefaultExecutionOrder(100)] // after everything has moved
    public class Mirror : MonoBehaviour
    {
        /// <summary>What must not be in the mirror: the water itself, everything that lies flat on the ground (it would cover the mirror from below), grass, and the names floating over the town.</summary>
        public const int Hidden = 4;
        World world; List<Pothole> pools; Camera main, eye; RenderTexture picture; float nextLook; Vector4 plane; bool near; readonly float[] reach = new float[32];
        public static Mirror On(Camera c) { var m = c.GetComponent<Mirror>(); if (!m) { m = c.gameObject.AddComponent<Mirror>(); m.main = c; } return m; }
        public void Town(World w, List<Pothole> puddles) { world = w; pools = puddles; nextLook = 0; }

        /// <summary>A level through a point on the ground that slopes like the ground there.</summary>
        Vector4 Level(double x, double y)
        {
            double sx = (world.Ground(x + 4, y) - world.Ground(x - 4, y)) / 8, sy = (world.Ground(x, y + 4) - world.Ground(x, y - 4)) / 8; var up = new Vector3((float)-sx, (float)sy, -1).normalized; // Unity: x east, y north, up is -z
            var p = Art.At(x, y, (float)world.Ground(x, y)); return new Vector4(up.x, up.y, up.z, -Vector3.Dot(up, p));
        }
        /// <summary>Finds the nearest water. Not every frame: water does not move.</summary>
        bool Look()
        {
            Vector2 at = main.transform.position; double x = at.x, y = -at.y, best = 1e9; Vector2 ahead = main.transform.forward;
            if (Effects.Level == Effects.Full) foreach (var h in pools) { double dx = h.X - x, dy = h.Y - y, d = dx * dx + dy * dy; if (d < 45 * 45 && d < best && dx * ahead.x - dy * ahead.y > 0) { best = d; plane = Level(h.X, h.Y); } }
            if (best < 1e9) return true;
            foreach (var r in world.Rivers) { var l = r.Line; if (x < l.MinX - 90 || x > l.MaxX + 90 || y < l.MinY - 90 || y > l.MaxY + 90) continue; double d = 1e9, px = 0, py = 0; for (double s = 0; s <= l.Length; s += 5) { l.Sample(s, out var qx, out var qy, out _, out _); double e = Math.Sqrt((qx - x) * (qx - x) + (qy - y) * (qy - y)); if (e < d) { d = e; px = qx; py = qy; } } if (d < 90 && d < best) { best = d; plane = Level(px, py); } }
            double sea = Shore(x, y); if (sea < 320 && sea < best) { best = sea; plane = new Vector4(0, 0, -1, 0); } return best < 1e9;
        }
        /// <summary>How far the sea is, 0 above it.</summary>
        double Shore(double x, double y)
        {
            if (world.InWater(x, y)) return 0; var X = world.Shore.X; var Y = world.Shore.Y; double best = 1e18; for (int i = 0; i < X.Length; i++) { int j = (i + 1) % X.Length; double dx = X[j] - X[i], dy = Y[j] - Y[i], l = dx * dx + dy * dy, t = l < 1e-9 ? 0 : Math.Max(0, Math.Min(1, ((x - X[i]) * dx + (y - Y[i]) * dy) / l)), ex = X[i] + dx * t - x, ey = Y[i] + dy * t - y; best = Math.Min(best, ex * ex + ey * ey); }
            return Math.Sqrt(best);
        }

        void LateUpdate()
        {
            if (world == null || Effects.Level == Effects.None) { Shader.SetGlobalFloat("_DaraceMirrorOn", 0); if (picture) { picture.Release(); Destroy(picture); picture = null; } return; }
            if (Time.unscaledTime > nextLook) { nextLook = Time.unscaledTime + 0.25f; near = Look(); } bool over = near && Vector3.Dot(plane, main.transform.position) + plane.w > 0.3f; Shader.SetGlobalFloat("_DaraceMirrorOn", over ? 1 : 0); if (over) Draw();
        }
        void Draw()
        {
            bool full = Effects.Level == Effects.Full; int w = Mathf.Max(64, Screen.width / (full ? 2 : 4)), h = Mathf.Max(64, Screen.height / (full ? 2 : 4));
            if (!picture || picture.width != w || picture.height != h) { if (picture) { picture.Release(); Destroy(picture); } picture = new RenderTexture(w, h, 16) { name = "Mirror", filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp }; }
            if (!eye) { eye = new GameObject("Mirror camera").AddComponent<Camera>(); eye.transform.SetParent(transform.parent, false); eye.enabled = false; eye.allowHDR = false; eye.allowMSAA = false; eye.clearFlags = CameraClearFlags.SolidColor; }
            Vector3 n = plane; float d = plane.w; eye.CopyFrom(main); eye.enabled = false; eye.targetTexture = picture; eye.allowMSAA = false; eye.cullingMask = main.cullingMask & ~(1 << Hidden); eye.depth = main.depth - 1; reach[0] = full ? 0 : 220; eye.layerCullDistances = reach;

            var flip = Matrix4x4.identity; // everything to the other side of the water
            flip.m00 = 1 - 2 * n.x * n.x; flip.m01 = -2 * n.x * n.y; flip.m02 = -2 * n.x * n.z; flip.m03 = -2 * d * n.x; flip.m10 = -2 * n.y * n.x; flip.m11 = 1 - 2 * n.y * n.y; flip.m12 = -2 * n.y * n.z; flip.m13 = -2 * d * n.y; flip.m20 = -2 * n.z * n.x; flip.m21 = -2 * n.z * n.y; flip.m22 = 1 - 2 * n.z * n.z; flip.m23 = -2 * d * n.z;
            eye.transform.position = flip.MultiplyPoint(main.transform.position); eye.worldToCameraMatrix = main.worldToCameraMatrix * flip;
            // cut off what is under the water, or the river bed would be in the mirror
            var m = eye.worldToCameraMatrix; var on = m.MultiplyPoint(n * (-d + 0.04f)); var away = m.MultiplyVector(n).normalized; eye.projectionMatrix = main.projectionMatrix; eye.projectionMatrix = eye.CalculateObliqueMatrix(new Vector4(away.x, away.y, away.z, -Vector3.Dot(on, away)));

            var shadows = QualitySettings.shadows; var you = Shader.GetGlobalVector("_DaraceYou"); var fancy = Shader.GetGlobalVector("_DaraceFancy"); QualitySettings.shadows = ShadowQuality.Disable; Shader.SetGlobalVector("_DaraceYou", new Vector4(you.x, you.y, you.z, 0)); Shader.SetGlobalVector("_DaraceFancy", new Vector4(fancy.x, 0, 0, 0)); // no window in the trees, no depth in walls
            GL.invertCulling = true; eye.Render(); GL.invertCulling = false;
            QualitySettings.shadows = shadows; Shader.SetGlobalVector("_DaraceYou", you); Shader.SetGlobalVector("_DaraceFancy", fancy); Shader.SetGlobalTexture("_DaraceMirror", picture); Shader.SetGlobalVector("_DaraceMirrorPlane", plane);
        }
    }
}
