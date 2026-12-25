using System.Collections.Generic;
using Darace.Sim;
using UnityEngine;

namespace Darace
{
    /// <summary>
    /// Draws the people of the race (Race.Walkers). One mesh holds 24 of them, each with their own clothes, and the shader People puts them in place and swings their limbs.
    /// So a full market street costs a few dozen draws instead of a thousand. The further away, the simpler they are; everybody who can be hit is always drawn.
    /// </summary>
    public class Crowd : MonoBehaviour
    {
        /// <summary>How somebody is shown: they grow in where the race first notices them, and glide when their place jumps.</summary>
        class Seen { public Vector2 At, To, Dir; public float Step, Swing, Fall, Grown, Height, Size; public Vector2 Measured; public int Frame; public bool Hidden; }
        class Batch { public MeshRenderer R; public Vector4[] At = new Vector4[Many], Go = new Vector4[Many]; public int Used; }
        const int Many = Passers.Looks, Levels = 4; const float Stride = 1.45f; // metres for two steps
        readonly Dictionary<int, Seen> seen = new Dictionary<int, Seen>(); readonly List<int> gone = new List<int>(); readonly List<Batch>[] batches = { new List<Batch>(), new List<Batch>(), new List<Batch>(), new List<Batch>() }; readonly int[,] next = new int[Levels, Many]; MaterialPropertyBlock block; int frame, close;
        static readonly Mesh[] meshes = new Mesh[Levels]; static readonly int AtId = Shader.PropertyToID("_At"), GoId = Shader.PropertyToID("_Go");

        /// <summary>All looks in one mesh. Level 0 is for far away, 3 for close by.</summary>
        static Mesh Everybody(int level)
        {
            if (meshes[level]) return meshes[level]; var all = new MeshLists(); for (int i = 0; i < Many; i++)
            {
                var m = Passers.Build(i, level - 1); int o = all.Count; all.Pos.AddRange(m.Pos); all.Nrm.AddRange(m.Nrm); all.Col.AddRange(m.Col); for (int k = 0; k < m.Count; k++) { all.Uv.Add(m.Uv[2 * k]); all.Uv.Add(m.Uv[2 * k + 1] + i * 256); } foreach (int t in m.Tri) all.Tri.Add(t + o);
            }
            var mesh = Art.ToMesh(all); mesh.bounds = new Bounds(Vector3.zero, new Vector3(240, 240, 80)); return meshes[level] = mesh; // the shader puts them all over the street, so the mesh's own size says nothing
        }
        /// <summary>Is there a building between the camera and somebody?</summary>
        static bool Behind(World w, Vector2 eye, Vector2 at, float far)
        {
            var step = (at - eye) / far * 3; var p = eye; for (float t = 3; t < far - 1; t += 3)
            {
                p += step; var near = w.BuildingsNear(p.x, -p.y); if (near == null) continue;
                foreach (int i in near) { var b = w.Buildings[i]; double x = p.x - b.X, y = -p.y - b.Y; if (b.H > 5 && System.Math.Abs(x * b.Ux + y * b.Uy) < b.W - 0.3 && System.Math.Abs(-x * b.Uy + y * b.Ux) < b.D - 0.3) return true; }
            }
            return false;
        }
        /// <summary>Another race: nobody has been seen yet.</summary>
        public void Forget() { seen.Clear(); }

        public void Draw(Race race, Camera cam, Vector2 middle, float dt)
        {
            if (block == null) block = new MaterialPropertyBlock(); frame++; bool light = StreetKit.Light; float near = light ? 8 : 20, some = light ? 24 : 45; close = light ? 0 : 6;
            System.Array.Clear(next, 0, next.Length); foreach (var l in batches) foreach (var b in l) if (b.Used > 0) { System.Array.Clear(b.At, 0, Many); b.Used = 0; }
            Vector2 eye = cam.transform.position, ahead = cam.transform.forward; ahead = ahead.sqrMagnitude > 0.01f ? ahead.normalized : Vector2.up; float half = Mathf.Atan(Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * Mathf.Max(1, cam.aspect)) + 0.12f, edge = Mathf.Cos(Mathf.Min(half, 1.5f)); var home = new Vector3(middle.x, middle.y, -(float)race.World.Ground(middle.x, -middle.y));
            foreach (var k in race.Walkers)
            {
                bool born = !seen.TryGetValue(k.F.Id, out var v); if (born) seen[k.F.Id] = v = new Seen { Size = 0.94f + 0.11f * (float)k.F.Luck, Step = (float)k.F.Luck * 6.28f, Grown = seen.Count < 40 || frame < 3 ? 1 : 0 };
                var dir = new Vector2((float)k.Hx, (float)-k.Hy); v.To = new Vector2((float)k.X, (float)-k.Y); var was = v.At; bool down = k.Down > 0; if (born || (v.To - v.At).sqrMagnitude > 25) { v.At = was = v.To; v.Dir = dir; v.Height = (float)race.World.Ground(k.X, k.Y); v.Measured = v.At; }
                else v.At = Vector2.Lerp(v.At, v.To, 1 - Mathf.Exp(-dt * 14));
                if (down && v.Fall < 0.02f && k.SlideX * k.SlideX + k.SlideY * k.SlideY > 0.1) v.Dir = new Vector2((float)k.SlideX, (float)-k.SlideY).normalized; // they fall the way they are pushed
                else if (!down) { v.Dir = Vector2.Lerp(v.Dir, dir, 1 - Mathf.Exp(-dt * 9)); v.Dir = v.Dir.sqrMagnitude > 0.01f ? v.Dir.normalized : dir; }
                float went = (v.At - was).magnitude; v.Step += went / Stride * 6.2832f; if (v.Step > 628.32f) v.Step -= 628.32f; v.Swing = Mathf.MoveTowards(v.Swing, Mathf.Clamp01((float)k.Now * 0.95f), dt * 4); v.Fall = Mathf.MoveTowards(v.Fall, k.Down > 0.7 ? 1 : 0, dt * (down && k.Down > 0.7 ? 3.6f : 1.4f)); v.Grown = Mathf.Min(1, v.Grown + dt * 2); v.Frame = frame;
                var from = v.At - eye; float far = from.magnitude; if (far > 9 && from.x * ahead.x + from.y * ahead.y < far * edge) continue; if ((v.At - v.Measured).sqrMagnitude > 0.25f) { v.Measured = v.At; v.Height = (float)race.World.Ground(v.At.x, -v.At.y); }
                if (far < 20) v.Hidden = false; else if (born || (frame + k.F.Id) % 16 == 0) v.Hidden = Behind(race.World, eye, v.At, far); if (v.Hidden) continue; // most of Kariakoo is round the corner
                int look = k.F.Id % Many, level = far < near ? 2 : far < some ? 1 : 0; if (level == 2 && far < 9 && close > 0) { close--; level = 3; } int n = next[level, look]++; var list = batches[level];
                if (n == list.Count) { var r = Art.Solid(transform, "People", Everybody(level), Art.Surface("people")); if (level == 0) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; list.Add(new Batch { R = r }); }
                var b = list[n]; b.Used++; b.At[look] = new Vector4(v.At.x - home.x, v.At.y - home.y, -v.Height - home.z, v.Size * v.Grown); b.Go[look] = new Vector4(v.Dir.x, v.Dir.y, v.Step, v.Fall > 0.001f ? -Mathf.SmoothStep(0, 1, v.Fall) : v.Swing);
            }
            foreach (var l in batches) foreach (var b in l) { bool on = b.Used > 0; if (b.R.enabled != on) b.R.enabled = on; if (!on) continue; b.R.transform.localPosition = home; block.Clear(); block.SetVectorArray(AtId, b.At); block.SetVectorArray(GoId, b.Go); b.R.SetPropertyBlock(block); }
            if (frame % 60 != 0) return; gone.Clear(); foreach (var s in seen) if (s.Value.Frame < frame - 2) gone.Add(s.Key); foreach (int i in gone) seen.Remove(i);
        }
    }
}
