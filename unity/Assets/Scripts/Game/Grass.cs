using System;
using System.Collections.Generic;
using Darace.Sim;
using UnityEngine;

namespace Darace
{
    /// <summary>
    /// Grass and weeds on open ground near the camera. One small mesh, a patch of 16 tufts, is drawn hundreds of times in a few draws (GPU instancing), and Grass.shader grows each tuft from the place where it stands, so nothing is stored for them.
    /// Here is only decided which patches are near, how the ground slopes under them, and which of their 16 spots are road, paving, yard, house or water. Picture only: the race knows nothing of it.
    /// </summary>
    public class Grass : MonoBehaviour
    {
        const float Wide = 2; const int Many = 120; // metres a patch is wide; patches in one draw, which must fit in what WebGL allows
        class Patch { public Matrix4x4 At; public float Bare; public bool Empty; public Vector3 Middle; public int Seen; }
        World world; readonly Dictionary<long, Patch> patches = new Dictionary<long, Patch>(); readonly List<long> old = new List<long>(); Dictionary<long, List<Building>> houses; Material look; Mesh fine, plain; MaterialPropertyBlock block; readonly Matrix4x4[] at = new Matrix4x4[Many]; readonly float[] bare = new float[Many]; int frame;
        static readonly int Bare = Shader.PropertyToID("_Bare"); static long Key(int i, int j) => (long)i << 32 | (uint)j;
        /// <summary>How far grass is drawn, in metres.</summary>
        static float Reach => Effects.Level == Effects.Full ? 44 : Effects.Level == Effects.Light ? 24 : 0;

        public void Town(World w)
        {
            world = w; patches.Clear(); houses = new Dictionary<long, List<Building>>(); foreach (var b in w.Buildings)
            {   // all of them, also those you cannot bump into
                double r = b.W + b.D + 7; for (int i = Cell(b.X - r); i <= Cell(b.X + r); i++) for (int j = Cell(b.Y - r); j <= Cell(b.Y + r); j++) { if (!houses.TryGetValue(Key(i, j), out var l)) houses[Key(i, j)] = l = new List<Building>(); l.Add(b); }
            }
        }
        static int Cell(double v) => (int)Math.Floor(v / 24);

        /// <summary>Does grass grow here? The same places where MapMesh lays no road, paving, yard or water over the ground, and the strip between kerb and paving, but not where streets meet.</summary>
        bool Grows(double x, double y)
        {
            double gap = world.RoadGap(x, y, out int on); var road = on < 0 ? null : world.Strips[on]; if (gap < 0.12) return false; if (road != null && gap < (MapMesh.HasVerge(road) ? 2.25 + MapMesh.Behind : 2.25)) { if (road.Class == "service") { if (gap < 0.6) return false; } else if (!(gap < 0.6 && MapMesh.HasVerge(road)) || Ends(road, x, y) || world.RoadGapExcept(x, y, on) < 3) return false; }
            if (world.InWater(x, y) || world.OverRiver(x, y)) return false; if (!houses.TryGetValue(Key(Cell(x), Cell(y)), out var near)) return true;
            foreach (var b in near) { double dx = x - b.X, dy = y - b.Y, more = b.Style <= 3 ? 5.15 : 0.2; if (Math.Abs(dx * b.Ux + dy * b.Uy) < b.W + more && Math.Abs(-dx * b.Uy + dy * b.Ux) < b.D + more) return false; } return true;
        }
        /// <summary>Is this round the end of a road, where the strip beside the kerb stops?</summary>
        static bool Ends(Strip s, double x, double y) { var X = s.Line.X; var Y = s.Line.Y; int n = X.Length - 1; double far = (s.Half + 1.2) * (s.Half + 1.2); return (x - X[0]) * (x - X[0]) + (y - Y[0]) * (y - Y[0]) < far || (x - X[n]) * (x - X[n]) + (y - Y[n]) * (y - Y[n]) < far; }
        Patch Make(int i, int j)
        {
            double x = (i + 0.5) * Wide, y = (j + 0.5) * Wide, z = world.Ground(x, y); int shut = 0; for (int k = 0; k < 16; k++) if (!Grows(x + (k % 4 - 1.5) * Wide / 4, y - (k / 4 - 1.5) * Wide / 4)) shut |= 1 << k; // Unity's y points north
            var p = new Patch { Empty = shut == 0xFFFF, Bare = shut }; if (p.Empty) return p; float sx = (float)(world.Ground(x + 1, y) - world.Ground(x - 1, y)) / 2, sy = (float)(world.Ground(x, y - 1) - world.Ground(x, y + 1)) / 2;
            p.Middle = Art.At(x, y, (float)z); p.At = Matrix4x4.identity; p.At.m20 = -sx; p.At.m21 = -sy; p.At.m03 = p.Middle.x; p.At.m13 = p.Middle.y; p.At.m23 = p.Middle.z; return p; // leans the patch onto the slope
        }
        /// <summary>16 tufts. Each blade carries the number of its spot, which way it leans, how far out it stands and how long it is; see BladeVert in Grass.shader.</summary>
        static Mesh Tufts(int blades, int bends)
        {
            var m = new MeshLists(); for (int s = 0; s < 16; s++) for (int b = 0; b < blades; b++)
            {
                double x = (s % 4 - 1.5) * Wide / 4, y = -(s / 4 - 1.5) * Wide / 4; uint c = (uint)s << 24 | (uint)(255.0 * b / blades) << 16 | (uint)(40 + (b * 97 + s * 31) % 215) << 8 | (uint)(60 + (b * 59 + s * 83) % 195);
                int left = -1; for (int k = 0; k < bends; k++) { double up = (double)k / bends; int a = m.Vert(x, y, 0, -1, up, c); m.Vert(x, y, 0, 1, up, c); if (left >= 0) m.Quad(left, left + 1, a + 1, a); left = a; } int tip = m.Vert(x, y, 0, 0, 1, c); m.Tri.Add(left); m.Tri.Add(left + 1); m.Tri.Add(tip);
            }
            return Art.ToMesh(m);
        }

        void LateUpdate()
        {
            float reach = Reach; if (world == null || reach <= 0 || !SystemInfo.supportsInstancing) return; var cam = Camera.main; if (!cam) return;
            if (!look) { var made = Resources.Load<Material>("Shaders/GrassBlades"); if (!made) { enabled = false; return; } look = new Material(made) { mainTexture = Resources.Load<Texture2D>("Surfaces/grass"), enableInstancing = true }; look.SetTexture("_Detail", Resources.Load<Texture2D>("Surfaces/grass_m")); block = new MaterialPropertyBlock(); fine = Tufts(7, 3); plain = Tufts(5, 1); }
            Shader.SetGlobalVector("_DaraceGrass", new Vector4(reach, 0, 0, 0)); frame++; var eye = cam.transform.position; Vector3 ahead = cam.transform.forward; float half = Mathf.Atan(Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * Mathf.Sqrt(1 + cam.aspect * cam.aspect)) + 0.05f, edge = Mathf.Cos(Mathf.Min(half, 1.5f));
            int ci = Mathf.FloorToInt(eye.x / Wide), cj = Mathf.FloorToInt(-eye.y / Wide), r = Mathf.CeilToInt(reach / Wide), fresh = 40, n = 0; // at most so many new patches a frame, nearest rings first
            for (int ring = 0; ring <= r; ring++) for (int i = -ring; i <= ring; i++) for (int j = -ring; j <= ring; j += Math.Abs(i) == ring || ring == 0 ? 1 : 2 * ring)
            {
                if (i * i + j * j > r * r) continue; long key = Key(ci + i, cj + j); if (!patches.TryGetValue(key, out var p)) { if (fresh-- <= 0) continue; patches[key] = p = Make(ci + i, cj + j); } p.Seen = frame; if (p.Empty) continue;
                var to = p.Middle - eye; float far = to.magnitude; if (far > reach + Wide || far > 4 && Vector3.Dot(to, ahead) < far * edge - 1.5f) continue; at[n] = p.At; bare[n++] = p.Bare; if (n == Many) { Send(n); n = 0; }
            }
            if (n > 0) Send(n); if (frame % 90 != 0) return; old.Clear(); foreach (var p in patches) if (p.Value.Seen < frame - 60) old.Add(p.Key); foreach (var k in old) patches.Remove(k);
        }
        void Send(int n)
        {
            block.Clear(); block.SetFloatArray(Bare, bare); Graphics.DrawMeshInstanced(Effects.Level == Effects.Full ? fine : plain, 0, look, at, n, block, UnityEngine.Rendering.ShadowCastingMode.Off, true, Mirror.Hidden);
        }
    }
}
