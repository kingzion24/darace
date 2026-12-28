using System.Collections.Generic;
using Darace.Sim;
using UnityEngine;

namespace Darace
{
    /// <summary>
    /// Leaves out what stands behind buildings (occlusion culling). Unity's own way needs a town that is finished in the editor; ours is built while you drive. The sums are in Sim/Skyline.cs.
    /// It looks round again after every 1.2 m, from where it will be in a moment, and hides only what is hidden from there and from the point before. So you always drive between two points that were looked at, and what comes into view round a corner is there in time. Only a slit between two houses, narrower than a dot on the screen, can stay empty for a moment.
    /// </summary>
    public class Cover
    {
        /// <summary>For comparing speed and picture: false draws everything, as before.</summary>
        public static bool On = true;
        const float Step = 1.2f, Ahead = 2.4f, Jump = 5; const int Frames = 3, Wait = 8; // metres; and in how many pictures everything is asked again, so that no single one takes long; after Wait pictures it looks again even if the camera hardly moved
        class Part { public MeshRenderer R; public Bulk[] Boxes; public Bulk Whole; public float[] Tall; public float Tallest; public bool Shades, Hidden, Shadow; public bool Lost, Falls, WasLost, WasFalls; } // Tall: how high each box ends above the ground, for its shadow. Lost: cannot be seen from the last point looked from; Falls: its shadow can. Was: the same from the point before
        readonly Dictionary<Transform, List<Part>> parts = new Dictionary<Transform, List<Part>>(); World world; Skyline before = new Skyline(), ahead = new Skyline(); bool[] standing; Vector3 at, last; bool any; readonly List<Part> line = new List<Part>(); int next, idle; Vector3 seenFrom;

        /// <summary>Another town.</summary>
        public void Town(World w) { world = w; parts.Clear(); line.Clear(); next = 0; standing = new bool[w.Buildings.Length]; any = false; }
        /// <summary>Buildings hide things only while they are on screen themselves. Landmarks, which count down from -1, hide nothing.</summary>
        public void Stand(List<int> block, bool up) { foreach (int i in block) if (i >= 0) standing[i] = up; }

        /// <summary>From now on this is left out when it cannot be seen.</summary>
        public void Add(Transform block, MeshRenderer r, MeshLists shape)
        {
            if (!parts.TryGetValue(block, out var l)) parts[block] = l = new List<Part>(); var p = new Part { R = r, Boxes = Skyline.Boxes(shape), Shades = r.shadowCastingMode != UnityEngine.Rendering.ShadowCastingMode.Off }; if (p.Boxes.Length == 0) return;
            if (p.Shades) { p.Tall = new float[p.Boxes.Length]; for (int i = 0; i < p.Tall.Length; i++) { var b = p.Boxes[i]; p.Tall[i] = b.Top - (float)world.Ground((b.X0 + b.X1) / 2, (b.Y0 + b.Y1) / 2) + 1.5f; } }
            var all = p.Boxes[0]; foreach (var b in p.Boxes) { all.X0 = Mathf.Min(all.X0, b.X0); all.X1 = Mathf.Max(all.X1, b.X1); all.Y0 = Mathf.Min(all.Y0, b.Y0); all.Y1 = Mathf.Max(all.Y1, b.Y1); all.Top = Mathf.Max(all.Top, b.Top); } p.Whole = all; if (p.Shades) foreach (float t in p.Tall) p.Tallest = Mathf.Max(p.Tallest, t);
            l.Add(p); if (!any) return; float shadows = Shadows; Judge(p, before, shadows, out p.WasLost, out p.WasFalls); Judge(p, ahead, shadows, out p.Lost, out p.Falls); Show(p);
        }
        public void Remove(Transform block) { parts.Remove(block); }

        /// <summary>Is a round thing behind buildings? Height counts from the sea.</summary>
        public bool Hides(Vector2 p, float radius, float top) { if (!On || !any) return false; var q = new Bulk { X0 = p.x - radius, X1 = p.x + radius, Y0 = -p.y - radius, Y1 = -p.y + radius, Top = top }; return before.Hides(q) && ahead.Hides(q); }

        /// <summary>Call this once a frame, when the camera stands where it will be.</summary>
        public void Look(Vector3 eye)
        {
            if (world == null) return; if (!On) { if (any) { any = false; line.Clear(); foreach (var l in parts.Values) foreach (var p in l) Set(p, false, false); } return; }
            var went = eye - last; last = eye; bool jumped = !any || went.sqrMagnitude > Jump * Jump;
            if (!jumped && (eye - at).sqrMagnitude < Step * Step && (++idle < Wait || (eye - seenFrom).sqrMagnitude < 0.04f)) { Ask(line.Count / Frames + 1); return; }
            if (!jumped) Ask(line.Count); any = true; at = eye; idle = 0; line.Clear(); next = 0; foreach (var l in parts.Values) line.AddRange(l);
            if (jumped) { seenFrom = eye; before.Look(world, eye.x, -eye.y, -eye.z, standing); ahead.Look(world, eye.x, -eye.y, -eye.z, standing); Ask(line.Count); foreach (var p in line) { p.WasLost = p.Lost; p.WasFalls = p.Falls; Show(p); } return; }
            var to = seenFrom = eye + Vector3.ClampMagnitude(went * Wait, Ahead); var t = before; before = ahead; ahead = t; ahead.Look(world, to.x, -to.y, -to.z, standing); // standing still: from right here
        }
        /// <summary>Asks the next few whether they can be seen.</summary>
        void Ask(int many)
        {
            float shadows = Shadows; for (; many > 0 && next < line.Count; many--) { var p = line[next++]; if (!p.R) continue; p.WasLost = p.Lost; p.WasFalls = p.Falls; Judge(p, ahead, shadows, out p.Lost, out p.Falls); Show(p); }
        }
        /// <summary>How far away shadows are drawn now, in metres.</summary>
        static float Shadows => QualitySettings.shadows == ShadowQuality.Disable ? 0 : QualitySettings.shadowDistance;
        void Judge(Part p, Skyline from, float shadows, out bool lost, out bool falls) { lost = true; if (!from.Hides(p.Whole)) for (int i = 0; i < p.Boxes.Length; i++) if (!from.Hides(p.Boxes[i])) { lost = false; First(p, i); break; } falls = lost && p.Shades && shadows > 0 && Falls(p, from, shadows); }
        /// <summary>What was seen last is asked first next time: most likely it still is, and that settles it.</summary>
        static void First(Part p, int i) { var b = p.Boxes[i]; p.Boxes[i] = p.Boxes[0]; p.Boxes[0] = b; if (p.Tall != null) { float t = p.Tall[i]; p.Tall[i] = p.Tall[0]; p.Tall[0] = t; } }
        static void Show(Part p) { bool hidden = p.Lost && p.WasLost; Set(p, hidden, hidden && (p.Falls || p.WasFalls)); }
        /// <summary>Does the shadow of something hidden reach a place that you can see? Then only the shadow is drawn.</summary>
        bool Falls(Part p, Skyline from, float shadows)
        {
            Vector2 away = new Vector2(-Lens.Sun.x, Lens.Sun.y) / Mathf.Max(0.05f, -Lens.Sun.z); if (!Falls(p.Whole, away * p.Tallest, from, shadows)) return false; // in game directions, y south; Unity's up is -z
            for (int i = 0; i < p.Boxes.Length; i++) if (Falls(p.Boxes[i], away * p.Tall[i], from, shadows)) return true; return false;
        }
        bool Falls(Bulk b, Vector2 d, Skyline from, float shadows)
        {
            if (d.x < 0) b.X0 += d.x; else b.X1 += d.x; if (d.y < 0) b.Y0 += d.y; else b.Y1 += d.y;
            float nx = Mathf.Max(0, Mathf.Max(b.X0 - at.x, at.x - b.X1)), ny = Mathf.Max(0, Mathf.Max(b.Y0 + at.y, -at.y - b.Y1)); return nx * nx + ny * ny < shadows * shadows && !from.Hides(b);
        }
        static void Set(Part p, bool hidden, bool shadow)
        {
            if (p.Hidden == hidden && p.Shadow == shadow) return; p.Hidden = hidden; p.Shadow = shadow; if (!p.R) return; p.R.enabled = !hidden || shadow;
            if (p.Shades) p.R.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
        }
    }
}
