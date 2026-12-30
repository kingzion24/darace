using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>What a mesh stands on. Heights are counted from the ground under each point, or, for a building, all from one floor.</summary>
    public class Footing
    {
        readonly World w; bool held; double floor; public Footing(World world) { w = world; }
        /// <summary>From here on everything stands level on one floor. What touches the ground goes down into it, so nothing hangs over a slope.</summary>
        public void Hold(double at) { held = true; floor = at; }
        public void Follow() { held = false; }
        public double Lift(double x, double y, double z) => !held ? w.Ground(x, y) + z : z <= 0.011 ? Math.Min(floor, w.Ground(x, y) - 0.25) + z : floor + z;
    }

    /// <summary>Plain vertex lists. x is east, y is NORTH here (flipped from game coordinates), z is up towards the camera as a negative number.</summary>
    public class MeshLists
    {
        public readonly List<float> Pos = new List<float>(), Uv = new List<float>(); public readonly List<byte> Col = new List<byte>(); public readonly List<int> Tri = new List<int>();
        /// <summary>Which way the surface faces, x y z per point. Empty means: work it out from the shape.</summary>
        public readonly List<float> Nrm = new List<float>();
        /// <summary>Only vehicles have it, four numbers per point: its wheel's place (x, y in Unity's directions) and radius, which is 0 for what does not roll, and how much it steers, 0 to 1. See Turned in Sway.cginc.</summary>
        public readonly List<float> Turn = new List<float>();
        public int Count => Pos.Count / 3;
        /// <summary>Null for things that are moved about, and for the flat corner map.</summary>
        public readonly Footing On; public MeshLists(Footing on = null) { On = on; }
        /// <summary>Where the soft dark edges on the ground go for what stands in this mesh. Null: it leaves none.</summary>
        public Func<MeshLists> Edges;
        public int Vert(double x, double y, double z, double u, double v, uint rgba)
        {
            if (On != null) z = On.Lift(x, y, z); Pos.Add((float)x); Pos.Add((float)-y); Pos.Add((float)-z); Uv.Add((float)u); Uv.Add((float)v);
            Col.Add((byte)(rgba >> 24)); Col.Add((byte)(rgba >> 16)); Col.Add((byte)(rgba >> 8)); Col.Add((byte)rgba); return Count - 1;
        }
        public void Quad(int a, int b, int c, int d) { Tri.Add(a); Tri.Add(b); Tri.Add(c); Tri.Add(a); Tri.Add(c); Tri.Add(d); }
        /// <summary>A flat rectangle: centre, unit direction, half sizes along and across. The picture's top points along the direction. climb: how much higher its far end is.</summary>
        public void Rect(double x, double y, double ux, double uy, double hl, double hw, double z, uint col, double climb = 0)
        {
            int a = Vert(x - ux * hl + uy * hw, y - uy * hl - ux * hw, z - climb / 2, 0, 0, col), b = Vert(x + ux * hl + uy * hw, y + uy * hl - ux * hw, z + climb / 2, 0, 1, col);
            int c = Vert(x + ux * hl - uy * hw, y + uy * hl + ux * hw, z + climb / 2, 1, 1, col), d = Vert(x - ux * hl - uy * hw, y - uy * hl + ux * hw, z - climb / 2, 1, 0, col); Quad(a, b, c, d);
        }
    }

    /// <summary>Builds the town's geometry from the map: road surfaces, markings, buildings, trees.</summary>
    public static class MapMesh
    {
        public const double Chunk = 256; const double Tile = 8;

        /// <summary>Every road, made wider by pad. With along, the picture follows the road instead of the compass, for paving.</summary>
        public static MeshLists Roads(World w, double pad, Func<Strip, uint> colour, double tile = Tile, bool along = false, bool ends = true, bool flat = false)
        {
            var m = new MeshLists(flat ? null : new Footing(w)); int self = -1; // on a bridge there is no paving, only the road
            foreach (var s in w.Strips)
            {
                self++; uint c = colour(s); if (c == 0) continue; double h = s.Half + pad + (along && HasVerge(s) ? Behind : 0); var l = s.Line; double Up(int i) => s.Up == null || flat ? 0 : s.Up[i]; bool Bridge(int i) => pad > 0 && Up(i) > 0.05;
                for (int i = 0; i < l.X.Length; i++)
                {   // rounds off the bends and, if asked, the ends
                    bool end = i == 0 || i == l.X.Length - 1; if (end && !ends || Bridge(i)) continue; double z = Up(i);
                    if (!end) { double ax = l.X[i] - l.X[i - 1], ay = l.Y[i] - l.Y[i - 1], bx = l.X[i + 1] - l.X[i], by = l.Y[i + 1] - l.Y[i]; if (ax * bx + ay * by > 0 && Math.Abs(ax * by - ay * bx) < 0.003 * (l.S[i] - l.S[i - 1]) * (l.S[i + 1] - l.S[i])) continue; }
                    l.Sample(l.S[i], out _, out _, out double ax0, out double ay0); int o = m.Vert(l.X[i], l.Y[i], z, l.X[i] / tile, l.Y[i] / tile, c), n = 12;
                    double wide = end && pad == 0 && w.RoadGapExcept(l.X[i], l.Y[i], self) < 1 ? h + 1.7 : h; // where streets meet the corners are cut, and no scrap of grass is left between the lanes
                    for (int k = 0; k < n; k++) { double a = k * Math.PI * 2 / n, x = l.X[i] + Math.Cos(a) * wide, y = l.Y[i] + Math.Sin(a) * wide; m.Vert(x, y, s.Up == null || flat ? z : Slanted(s, l.S[i] + (Math.Cos(a) * ax0 + Math.Sin(a) * ay0) * wide), x / tile, y / tile, c); } // on a ramp the round part slopes too
                    for (int k = 0; k < n; k++) { m.Tri.Add(o); m.Tri.Add(o + 1 + k); m.Tri.Add(o + 1 + (k + 1) % n); }
                    }
                for (int i = 1; i < l.X.Length; i++)
                {
                    if (Bridge(i) && Bridge(i - 1)) continue; double len = l.S[i] - l.S[i - 1], tx = (l.X[i] - l.X[i - 1]) / len, ty = (l.Y[i] - l.Y[i - 1]) / len, z0 = Up(i - 1), z1 = Up(i); int right = -1, left = -1;
                    void Row(double t)
                    {
                        double at = len * t, z = z0 + (z1 - z0) * t; int V(double sd) { double x = l.X[i - 1] + tx * at - ty * sd, y = l.Y[i - 1] + ty * at + tx * sd; return along ? m.Vert(x, y, z, (l.S[i - 1] + at) / tile, sd / tile, c) : m.Vert(x, y, z, x / tile, y / tile, c); }
                        int a = V(h), mid = pad == 0 && !flat ? V(0) : -1, b = V(-h); if (right >= 0) { if (mid < 0) m.Quad(right, a, b, left); else { m.Quad(right, a, mid, right + 1); m.Quad(right + 1, mid, b, left); } } right = a; left = b;
                    }
                    Row(0); if (!flat) Bends(w, l.X[i - 1], l.Y[i - 1], l.X[i], l.Y[i], 0, 1, Row); Row(1);
                }
            }
            return m;
        }

        /// <summary>How high a road runs. Past its ends it dips a little, so that it lies under the road that goes on from there and never sticks out above it.</summary>
        static double Slanted(Strip s, double at) { double end = Math.Max(0, Math.Min(s.Line.Length, at)); return Math.Max(0, s.LiftAt(end) - 0.09 * Math.Abs(at - end)); }

        /// <summary>Calls row for each place where a straight line over the ground has to bend to stay close to it.</summary>
        static void Bends(World w, double ax, double ay, double bx, double by, double t0, double t1, Action<double> row)
        {
            double Z(double t) => w.Ground(ax + (bx - ax) * t, ay + (by - ay) * t); double l = Math.Sqrt((bx - ax) * (bx - ax) + (by - ay) * (by - ay)) * (t1 - t0); if (l < 6) return; double z0 = Z(t0), z1 = Z(t1); bool bent = l > 60;
            for (int k = 1; k < 8 && !bent; k++) bent = Math.Abs(Z(t0 + (t1 - t0) * k / 8) - z0 - (z1 - z0) * k / 8) > 0.02; if (!bent) return; double mid = (t0 + t1) / 2; Bends(w, ax, ay, bx, by, t0, mid, row); row(mid); Bends(w, ax, ay, bx, by, mid, t1, row);
        }

        /// <summary>The ground with its hills, on the grid of the map, and flat beyond it.</summary>
        public static MeshLists Ground(World w)
        {
            const double tile = 7, far = 9000; var g = w.Data.ground; var m = new MeshLists(); int n = g == null ? 0 : g.cols, r = g == null ? 0 : g.rows; if (g == null) { m.Rect(0, 0, 1, 0, far, far, 0, 0xFFFFFFFF); for (int k = 0; k < 4; k++) { m.Uv[2 * k] = m.Pos[3 * k] / (float)tile; m.Uv[2 * k + 1] = m.Pos[3 * k + 1] / (float)tile; } return m; }
            double x0 = g.x / 10.0, y0 = g.y / 10.0, step = g.step / 10.0; for (int j = -1; j <= r; j++) for (int i = -1; i <= n; i++)
            {
                double x = i < 0 ? x0 - far : i == n ? x0 + (n - 1) * step + far : x0 + i * step, y = j < 0 ? y0 - far : j == r ? y0 + (r - 1) * step + far : y0 + j * step; int a = Math.Max(0, Math.Min(n - 1, i)), b = Math.Max(0, Math.Min(r - 1, j));
                m.Vert(x, y, g.h[b * n + a] / 100.0, x / tile, -y / tile, 0xFFFFFFFF);
            }
            int wide = n + 2; for (int j = 0; j <= r; j++) for (int i = 0; i <= n; i++) { int a = j * wide + i; m.Tri.Add(a); m.Tri.Add(a + 1); m.Tri.Add(a + wide); m.Tri.Add(a + wide + 1); m.Tri.Add(a + wide); m.Tri.Add(a + 1); } // the two triangles of World.Ground
            return m;
        }

        /// <summary>How thick the slab of a bridge is.</summary>
        public const double Thick = 0.75;
        /// <summary>Bridges and flyovers: the slab the road lies on, and in "solid" its sides, underside, parapets and columns.</summary>
        public static MeshLists Decks(World w, SurfaceSet solid)
        {
            const double Step = 4; const uint pale = 0xC9C6BDFF, grey = 0xA9A69DFF, top = 0xDCD9D0FF; var m = new MeshLists(new Footing(w)); var c = solid.On("concrete");
            for (int i = 0; i < w.Strips.Length; i++)
            {
                var s = w.Strips[i]; if (s.Up == null) continue; double h = s.Half + (s.Class == "busway" ? 0.45 : 0.9); bool was = false; double wz = 0; var edge = new double[4]; var free = new bool[2]; var parapet = new[] { -1, -1 }; bool wasOpen = false; int n = (int)Math.Ceiling(s.Line.Length / Step), a = 0;
                for (int k = 0; k <= n; k++)
                {
                    double d = Math.Min(s.Line.Length, k * Step), z = s.LiftAt(d); s.Line.Sample(d, out var x, out var y, out var tx, out var ty); { s.Line.Sample(Math.Min(s.Line.Length, d + 1.5), out _, out _, out var ax, out var ay); s.Line.Sample(Math.Max(0, d - 1.5), out _, out _, out var bx, out var by); double l = Math.Sqrt((ax + bx) * (ax + bx) + (ay + by) * (ay + by)); if (l > 0.1) { tx = (ax + bx) / l; ty = (ay + by) / l; } }
                    if (z < 0.05) { was = false; continue; } int v = m.Vert(x - ty * h, y + tx * h, z, (x - ty * h) / 4, (y + tx * h) / 4, 0xF4F1E8FF); m.Vert(x + ty * h, y - tx * h, z, (x + ty * h) / 4, (y - tx * h) / 4, 0xF4F1E8FF); if (was) m.Quad(a, v, v + 1, a + 1); a = v;
                    var now = new[] { x - ty * h, y + tx * h, x + ty * h, y - tx * h }; var open = new bool[2]; for (int e = 0; e < 2; e++) { double o = e == 0 ? 1 : -1, qx = x - ty * o * (h + 0.7), qy = y + tx * o * (h + 0.7); open[e] = w.RoadGapExcept(qx, qy, i, z) > 0.35; }
                    int Q(double px, double py, double pz, double u, uint col) => c.Vert(px, py, pz, u * 0.3, pz * 0.3, col);
                    bool isOpen = z > Open || z > 1.2 && w.OverRiver(x, y); // over a river the bridge is open underneath, also a low one
                    if (was)
                    {
                        bool high = isOpen && wasOpen; if (high) { int q = Q(edge[0], edge[1], wz - Thick, 0, grey); Q(now[0], now[1], z - Thick, Step, grey); Q(now[2], now[3], z - Thick, Step + 9, grey); Q(edge[2], edge[3], wz - Thick, 9, grey); c.Quad(q, q + 1, q + 2, q + 3); }
                        else if (isOpen || wasOpen) { double qz = (isOpen ? wz : z) - Thick; /* only up to the underside of the slab: Earth.shader draws the slab a little further away, so a wall just below the road would show through it */ var at = isOpen ? edge : now; int q = Q(at[0], at[1], -0.3, 0, pale); Q(at[0], at[1], qz, 0, pale); Q(at[2], at[3], qz, 2 * h, pale); Q(at[2], at[3], -0.3, 2 * h, pale); c.Quad(q, q + 1, q + 2, q + 3); }
                        for (int e = 0; e < 2; e++)
                        {
                            if (!open[e] || !free[e]) continue; double o = e == 0 ? 1 : -1, ix = -ty * -o * 0.28, iy = tx * -o * 0.28, d0 = d - Step; double ax = edge[2 * e], ay = edge[2 * e + 1], bx = now[2 * e], by = now[2 * e + 1], la = high ? wz - Thick : -0.3, lb = high ? z - Thick : -0.3; double tall = high && z <= Open && wz <= Open ? 0.14 : 0.95;
                            void Face(double px, double py, double z0, double z1, double qx, double qy, double z2, double z3, uint col) { int q = Q(px, py, z0, d0, col); Q(px, py, z1, d0, col); Q(qx, qy, z3, d, col); Q(qx, qy, z2, d, col); c.Quad(q, q + 1, q + 2, q + 3); }
                            Face(ax, ay, la, wz + tall, bx, by, lb, z + tall, pale); Face(ax + ix, ay + iy, wz, wz + tall, bx + ix, by + iy, z, z + tall, pale); int t = Q(ax, ay, wz + tall, d0, top); Q(ax + ix, ay + iy, wz + tall, d0, top); Q(bx + ix, by + iy, z + tall, d, top); Q(bx, by, z + tall, d, top); c.Quad(t, t + 1, t + 2, t + 3);
                            if (tall < 0.5)
                            {   // over a river: rails you can look through, down to the water
                                double lx = bx - ax, ly = by - ay, run = Math.Sqrt(lx * lx + ly * ly); if (run < 0.1) continue; var rail = new ModelMaker(solid.On("paint")).Place(ax + ix / 2, ay + iy / 2, lx / run, ly / run); const uint iron = 0xCDD0D109; // galvanised pipe
                                for (int k2 = 0; k2 < 2; k2++) { double at = run * k2 / 2, zz = wz + (z - wz) * k2 / 2; rail.Slab(at, 0, 0.09, 0.09, zz, zz + 1.05, iron); } foreach (double up in new[] { 0.45, 0.75, 1.05 }) rail.Bar(0, 0, wz + up, run, 0, z + up, 0.045, iron);
                            }
                        }
                    }
                    if (was && isOpen && wasOpen) Contact.Under(solid.On("contact"), edge, now, 0.45);
                    was = true; wasOpen = isOpen; wz = z; edge = now; free = open;
                }
            }
            foreach (var q in Columns(w)) { double h = q.Half; var p = new ModelMaker(c) { Uv = 0.3 }.Place(q.X, q.Y, q.Tx, q.Ty); p.Rod(0, 0, -0.4, 0, 0, q.Top - 1.3, 0.62, 0.62, pale, 12); p.Box(-0.7, 0.7, h * 0.5, q.Top - 1.35, q.Top - Thick + 0.02, pale, tw: h * 0.85); }
            return m;
        }
        /// <summary>Lower than this the space under a raised road is walled up. Higher, it stands on columns.</summary>
        public const double Open = 2.7;
        public class Column { public double X, Y, Tx, Ty, Top, Half; }
        /// <summary>The columns under flyovers, never on a road below.</summary>
        public static List<Column> Columns(World w)
        {
            var list = new List<Column>(); for (int i = 0; i < w.Strips.Length; i++)
            {
                var s = w.Strips[i]; if (s.Up == null || s.Class == "busway") continue; for (int k = 0; k * 20 <= s.Line.Length; k++)
                {
                    double z = s.LiftAt(k * 20); if (z < Open + 0.8) continue; s.Line.Sample(k * 20, out var x, out var y, out var tx, out var ty); if (k % 2 != 0 && w.InWater(x, y)) continue;
                    bool clear = true; foreach (int r in w.RoadsNear(x, y)) { var o = w.Strips[r >> 12]; if (r >> 12 == i) continue; double near = w.Net.Nearest(r >> 12, x, y, out double q); if (near < o.Half + 1.1 && o.LiftAt(q) < z - 1.5) { clear = false; break; } }
                    if (clear) list.Add(new Column { X = x, Y = y, Tx = tx, Ty = ty, Top = z, Half = s.Half + 0.9 });
                }
            }
            return list;
        }

        /// <summary>Cuts something as big as the town into squares, so that only what the camera sees is drawn.</summary>
        public static List<MeshLists> Split(MeshLists m, double size = 384)
        {
            var o = new Dictionary<long, MeshLists>(); var list = new List<MeshLists>(); bool shaded = m.Nrm.Count > 0; var home = new int[m.Count]; var owner = new MeshLists[m.Count];
            for (int t = 0; t < m.Tri.Count; t += 3)
            {
                double x = 0, y = 0; for (int k = 0; k < 3; k++) { x += m.Pos[3 * m.Tri[t + k]] / 3; y += m.Pos[3 * m.Tri[t + k] + 1] / 3; } long key = Models.Block(x, y, size); if (!o.TryGetValue(key, out var to)) { o[key] = to = new MeshLists(); list.Add(to); }
                for (int k = 0; k < 3; k++)
                {
                    int v = m.Tri[t + k]; if (owner[v] != to) { owner[v] = to; home[v] = to.Count; for (int e = 0; e < 3; e++) { to.Pos.Add(m.Pos[3 * v + e]); if (shaded) to.Nrm.Add(m.Nrm[3 * v + e]); } to.Uv.Add(m.Uv[2 * v]); to.Uv.Add(m.Uv[2 * v + 1]); for (int e = 0; e < 4; e++) to.Col.Add(m.Col[4 * v + e]); }
                    to.Tri.Add(home[v]);
                }
            }
            return list;
        }

        /// <summary>Painted lines: dashes between lanes going the same way, a line down the middle of two-way roads, and edges on the wide ones.</summary>
        public static MeshLists Markings(World w)
        {
            const uint white = 0xF4F0E4E0, soft = 0xF4F0E4C0, yellow = 0xE8B83AE0, joint = 0x3E4044D0; var m = new MeshLists(new Footing(w));
            for (int i = 0; i < w.Strips.Length; i++)
            {
                var s = w.Strips[i]; bool small = s.Class == "residential" || s.Class == "unclassified"; if (small && !Painted.Town(w) || s.Class.EndsWith("_link")) continue; int self = i;
                void Line(double across, double step, double half, double thick, uint col)
                { for (double d = step / 2; d < s.Line.Length - half; d += step) { s.Line.Sample(d, out var x, out var y, out var tx, out var ty); x -= ty * across; y += tx * across; double z = s.LiftAt(d); if (!Crossed(w, self, x, y, z)) m.Rect(x, y, tx, ty, half, thick, z, col, s.LiftAt(d + half) - s.LiftAt(d - half)); } }
                if (small) { if (!s.OneWay) Line(0, 5, 0.9, 0.07, soft); continue; }
                if (Slabs(s))
                {   // yellow edges, and the joints between the concrete slabs: one across every 5 metres
                    for (int e = -1; e <= 1; e += 2) Line(e * (s.Half - 0.15), 4, 2.02, 0.07, yellow); Line(0, 5, 0.06, s.Half - 0.25, joint);
                    for (double d = 2.5; d + 5 < s.Line.Length; d += 5) { int k = (int)(d / 5) * 7 + i * 3; if (k % 5 > 2) continue; s.Line.Sample(d + 2.5, out var x, out var y, out var tx, out var ty); double z = s.LiftAt(d + 2.5); if (!Crossed(w, self, x, y, z)) m.Rect(x, y, tx, ty, 2.44, s.Half - 0.25, z, k % 5 == 0 ? 0x70747A30u : k % 5 == 1 ? 0xFFFFFF2Cu : 0x8E929818u, s.LiftAt(d + 5) - s.LiftAt(d)); } // no two slabs are quite the same grey
                    continue;
                }
                for (int k = 1; k < s.Each; k++) { double at = (s.LaneAt(k - 1) + s.LaneAt(k)) / 2; Line(at, 7, 1.6, 0.09, white); if (!s.OneWay) Line(-at, 7, 1.6, 0.09, white); }
                if (!s.OneWay) { if (s.Each > 1) { Line(-0.14, 4, 2.02, 0.07, white); Line(0.14, 4, 2.02, 0.07, white); } else Line(0, 6, 1.5, 0.09, white); }
                if (s.OneWay || s.Each > 1) for (int e = -1; e <= 1; e += 2) Line(e * (s.Half - 0.35), 4, 2.02, 0.07, soft);
            }
            // at traffic lights: the stop line, and stripes for people crossing behind it
            foreach (var q in w.Lights)
            {
                var s = w.Strips[q.Strip]; double half = s.OneWay ? s.Half - 0.3 : s.Half / 2 - 0.2, off = s.OneWay ? 0 : -s.Half / 2; m.Rect(q.X - q.Ty * off, q.Y + q.Tx * off, q.Tx, q.Ty, 0.2, half, 0, white); if (q.Group == 2 && q.Dir < 0 && !s.OneWay) continue;
                s.Line.Sample(q.S + q.Dir * 2.2, out var x, out var y, out var tx, out var ty); int n = (int)((s.Half - 0.4) / 0.5); for (int k = -n; k <= n; k += 2) m.Rect(x - ty * k * 0.5, y + tx * k * 0.5, tx, ty, 1.15, 0.27, 0, white);
            }
            return m;
        }
        static bool Crossed(World w, int self, double x, double y, double level) => w.RoadGapExcept(x, y, self, level) < 0.6;

        public static MeshLists Holes(World w)
        {
            var m = new MeshLists(new Footing(w)); int i = 0; foreach (var h in w.Holes) { double a = i++ * 2.4; m.Rect(h.X, h.Y, Math.Cos(a), Math.Sin(a), h.R * 1.1, h.R * 1.1, 0, 0xFFFFFFFF); }
            return m;
        }

        /// <summary>Where water stands: in half of the potholes, and here and there beside the kerb of a small street. Never over the kerb. Only looked at.</summary>
        public static List<Pothole> Pools(World w)
        {
            var o = new List<Pothole>(); for (int i = 0; i < w.Holes.Length; i += 2) { var h = w.Holes[i]; double r = Math.Min(h.R * 0.95, -w.RoadGap(h.X, h.Y, out _)); if (r > 0.4 && !w.InWater(h.X, h.Y)) o.Add(new Pothole { X = h.X, Y = h.Y, R = r }); }
            for (int i = 0; i < w.Strips.Length; i++)
            {
                var s = w.Strips[i]; if (s.Up != null || s.Class == "busway" || s.Half > 5) continue; for (double d = 14 + i * 37 % 40; d < s.Line.Length - 12; d += 60 + (i * 13 + (int)d) % 50)
                {
                    int e = (i + (int)d) % 2 == 0 ? 1 : -1; double r = 0.7 + (i * 7 + (int)d) % 10 * 0.09, at = e * (s.Half - r); s.Line.Sample(d, out var x, out var y, out var tx, out var ty); x -= ty * at; y += tx * at; if (w.RoadGapExcept(x, y, i) > 2 && !w.InWater(x, y)) o.Add(new Pothole { X = x, Y = y, R = r });
                }
            }
            return o;
        }
        public static MeshLists Puddles(World w, List<Pothole> pools) { var m = new MeshLists(new Footing(w)); foreach (var h in pools) m.Rect(h.X, h.Y, 1, 0, h.R * 1.25, h.R * 1.25, 0.012, 0xFFFFFFFF); return m; }

        /// <summary>Speed humps: a low rounded ridge across the street, painted in stripes.</summary>
        public static MeshLists Humps(World w)
        {
            var m = new MeshLists(new Footing(w)); foreach (var h in w.Humps)
            {
                int blocks = Math.Max(4, (int)(h.Half * 2 / 0.8)); double half = h.Half - 0.15, wide = 2 * half / blocks;
                for (int b = 0; b < blocks; b++)
                {
                    uint col = b % 2 == 0 ? 0xF0ECE0FFu : 0x3A3A3CFFu; int last = -1; for (int k = 0; k <= 6; k++)
                    {
                        double t = k / 6.0 * 2 - 1, up = 0.11 * (1 - t * t), slope = 0.22 * t, l = Math.Sqrt(1 + slope * slope), x = h.X + h.Tx * t, y = h.Y + h.Ty * t, a = -half + b * wide; int v = m.Vert(x - h.Ty * a, y + h.Tx * a, up, a, t, col); m.Vert(x - h.Ty * (a + wide), y + h.Tx * (a + wide), up, a + wide, t, col);
                        for (int e = 0; e < 2; e++) { m.Nrm.Add((float)(h.Tx * slope / l)); m.Nrm.Add((float)(-h.Ty * slope / l)); m.Nrm.Add((float)(-1 / l)); }
                        if (last >= 0) m.Quad(last, last + 1, v + 1, v); last = v;
                    }
                }
            }
            return m;
        }

        /// <summary>A vehicle's lights as glowing spots, in its own space: x right, y forward. Brake lights alone, or head and tail lights with a patch of light on the road.</summary>
        public static MeshLists Lights(Models.Fitting on, bool brake)
        {
            var m = new MeshLists(); void Spot(double x, double y, double z, double r, uint col) { int a = m.Vert(x - r, -y, z - r, 0, 0, col); m.Vert(x + r, -y, z - r, 1, 0, col); m.Vert(x + r, -y, z + r, 1, 1, col); m.Vert(x - r, -y, z + r, 0, 1, col); m.Quad(a, a + 1, a + 2, a + 3); }
            double[] h = on.Head, t = on.Tail; for (int e = on.Single ? 0 : -1; e <= (on.Single ? 0 : 1); e += 2)
            {
                double x = e * t[0]; if (brake) { Spot(x, t[1] - 0.03, t[2], 0.42, 0xFF301800); Spot(x, t[1] - 0.04, t[2], 0.15, 0xFFB09000); continue; }
                Spot(x, t[1] - 0.03, t[2], 0.3, 0xC01208FF); Spot(x, t[1] - 0.04, t[2], 0.1, 0xFF6040FF); x = e * h[0]; Spot(x, h[1] + 0.03, h[2], 0.6, 0xB0A080FF); Spot(x, h[1] + 0.04, h[2], 0.17, 0xFFFFF0FF);
            }
            return m;
        }
        /// <summary>The burning lamp of a traffic light, for the middle of its box, which looks forward: 0 green, 1 amber, 2 red.</summary>
        public static MeshLists Lamp(int shows)
        {
            var m = new MeshLists(); double z0 = Models.Lens[shows]; uint[] halo = { 0x0C6A3000, 0x80480400, 0x8A0C0800 }, disc = { 0x30FF9000, 0xFFB01800, 0xFF301800 }; void Spot(double r, double y, uint col) { int a = m.Vert(-r, -y, z0 - r, 0, 0, col); m.Vert(r, -y, z0 - r, 1, 0, col); m.Vert(r, -y, z0 + r, 1, 1, col); m.Vert(-r, -y, z0 + r, 0, 1, col); m.Quad(a, a + 1, a + 2, a + 3); }
            Spot(0.95, 0.1, halo[shows]); for (int i = 0; i < 2; i++) Spot(0.35, 0.06 + i * 0.01, disc[shows]); return m;
        }
        /// <summary>The light in the air in front of headlights, for Shaft.shader.</summary>
        public static MeshLists Air(Models.Fitting on) { var m = new MeshLists(); for (int e = on.Single ? 0 : -1; e <= (on.Single ? 0 : 1); e += 2) Cone(m, e * on.Head[0], on.Head[1] + 0.08, on.Head[2], 0, 1, -0.045, 13, 0.1, 1.9, 0x5A503EFF); return m; }
        /// <summary>A cone of light: where it begins, which way it goes, how long it is, how wide at both ends. The second part of the picture place says how far along it a point is. With the mesh standing on the ground, all of it counts from the ground.</summary>
        public static void Cone(MeshLists m, double x, double y, double z, double dx, double dy, double dz, double length, double r0, double r1, uint col, bool south = false)
        {
            const int n = 14; double l = Math.Sqrt(dx * dx + dy * dy + dz * dz); dx /= l; dy /= l; dz /= l; double ax = Math.Abs(dz) > 0.8 ? 1 : 0, ay = 0, az = ax > 0 ? 0 : 1, d = ax * dx + ay * dy + az * dz; ax -= dx * d; ay -= dy * d; az -= dz * d; l = Math.Sqrt(ax * ax + ay * ay + az * az); ax /= l; ay /= l; az /= l;
            double bx = dy * az - dz * ay, by = dz * ax - dx * az, bz = dx * ay - dy * ax, f = south ? 1 : -1; int o = m.Count; for (int i = 0; i <= n; i++) { double t = i * 2 * Math.PI / n, c = Math.Cos(t), s = Math.Sin(t), nx = ax * c + bx * s, ny = ay * c + by * s, nz = az * c + bz * s; for (int k = 0; k < 2; k++) { double r = k == 0 ? r0 : r1, q = k * length; m.Vert(x + dx * q + nx * r, f * (y + dy * q + ny * r), z + dz * q + nz * r, 0, k, col); m.Nrm.Add((float)nx); m.Nrm.Add((float)(-f * ny)); m.Nrm.Add((float)-nz); } }
            for (int i = 0; i < n; i++) m.Quad(o + 2 * i, o + 2 * i + 1, o + 2 * i + 3, o + 2 * i + 2);
        }
        public static MeshLists Beam(double halfL, double halfW) { var m = new MeshLists(); for (int k = 0; k < 2; k++) m.Rect(0, -halfL - 5.5 - k * 2, 0, -1, 6 + k * 3, halfW + 1 + k, 0.04, 0xA0907AFF); return m; }

        /// <summary>A band that lies on the ground along a line: a river, its banks, or a road that is dug up.</summary>
        static void Band(World w, MeshLists m, Polyline l, double half, double tile, uint col)
        {
            int n = (int)Math.Ceiling(l.Length / 4), across = 2, before = -1; for (int i = 0; i <= n; i++)
            {
                double d = l.Length * i / n; l.Sample(d, out var x, out var y, out _, out _); l.Sample(Math.Max(0, d - 3), out var ax, out var ay, out _, out _); l.Sample(Math.Min(l.Length, d + 3), out var bx, out var by, out _, out _); double tx = bx - ax, ty = by - ay, k = Math.Max(1e-6, Math.Sqrt(tx * tx + ty * ty)); tx /= k; ty /= k;
                double wide = half * (0.95 + 0.07 * Math.Sin(i * 1.7 + l.X[0])); int row = m.Count; for (int c = 0; c <= across; c++) { double o = -wide + 2 * wide * c / across, px = x - ty * o, py = y + tx * o; m.Vert(px, py, 0, px / tile, py / tile, col); }
                if (before >= 0) for (int c = 0; c < across; c++) m.Quad(before + c, before + c + 1, row + c + 1, row + c); before = row;
            }
        }
        /// <summary>The rivers, or with banks the bare earth beside them and the lanes that are dug up.</summary>
        public static MeshLists Rivers(World w, bool banks, bool flat = false)
        {
            var m = new MeshLists(flat ? null : new Footing(w)); foreach (var r in w.Rivers) Band(w, m, r.Line, r.Half + (banks ? 1.4 : 0), 5, banks ? 0xD8CDB8FF : 0xFFFFFFFF);
            if (banks) foreach (var q in w.Data.works ?? new BandData[0]) Band(w, m, new Polyline(q.p), q.hw / 10.0, 5, 0xFFF4E8FF); return m;
        }
        public static MeshLists Water(World w)
        {
            var m = new MeshLists(); var X = w.Shore.X; var Y = w.Shore.Y; int n = X.Length; for (int i = 0; i < n; i++) m.Vert(X[i], Y[i], 0, X[i] / 16, Y[i] / 16, 0xFFFFFFFF);
            var left = new List<int>(); double area = 0; for (int i = 0; i < n; i++) { left.Add(i); int j = (i + 1) % n; area += X[i] * Y[j] - X[j] * Y[i]; } if (area < 0) left.Reverse();
            for (int guard = 0; left.Count > 2 && guard < 9999; guard++) // ear clipping
            {
                int k = guard % left.Count, a = left[(k + left.Count - 1) % left.Count], b = left[k], c = left[(k + 1) % left.Count];
                double cr = (X[b] - X[a]) * (Y[c] - Y[a]) - (Y[b] - Y[a]) * (X[c] - X[a]); if (cr <= 0) continue; bool ear = true;
                foreach (int p in left) if (p != a && p != b && p != c && Side(X, Y, a, b, p) >= 0 && Side(X, Y, b, c, p) >= 0 && Side(X, Y, c, a, p) >= 0) { ear = false; break; }
                if (ear) { m.Tri.Add(a); m.Tri.Add(b); m.Tri.Add(c); left.RemoveAt(k); }
            }
            return m;
        }
        static double Side(double[] X, double[] Y, int a, int b, int p) => (X[b] - X[a]) * (Y[p] - Y[a]) - (Y[b] - Y[a]) * (X[p] - X[a]);

        /// <summary>Paved yards round blocks of flats and offices. In the middle of town they grow together and leave no grass.</summary>
        public static MeshLists Yards(World w)
        {
            var m = new MeshLists(new Footing(w)); void Yard(double X, double Y, double ux, double uy, double w2, double d2)
            {   // in pieces, so that it follows the slope
                int o = m.Count, n = (int)Math.Ceiling(w2 / 7), e = (int)Math.Ceiling(d2 / 7); for (int j = 0; j <= e; j++) for (int i = 0; i <= n; i++) { double a = -w2 + 2 * w2 * i / n, c = -d2 + 2 * d2 * j / e, x = X + ux * a - uy * c, y = Y + uy * a + ux * c; m.Vert(x, y, 0, x / Tile, y / Tile, 0xDCC8A8FF); }
                for (int j = 0; j < e; j++) for (int i = 0; i < n; i++) { int q = o + j * (n + 1) + i; m.Quad(q, q + 1, q + n + 2, q + n + 1); }
            }
            foreach (var b in w.Buildings) if (b.Style <= 3) Yard(b.X, b.Y, b.Ux, b.Uy, b.W + 5, b.D + 5);
            foreach (var q in w.Data.landmarks) { double l = Math.Sqrt((double)q.tx * q.tx + (double)q.ty * q.ty), more = q.n == "landmark_stadium" ? 40 : q.n == "landmark_kariakoo" ? 12 : 0; if (more > 0) Yard(q.x / 10.0, q.y / 10.0, q.tx / l, q.ty / l, q.w / 10.0 + more, q.d / 10.0 + more); }
            return m;
        }
        /// <summary>Paving beside the road (tracks have none), and the grass between the kerb and the paving of big roads.</summary>
        public static uint Paving(Strip s) => s.Class == "service" ? 0u : 0xFFFFFFFFu;
        public static uint Grass(Strip s) => HasVerge(s) ? 0xFFFFFFFFu : 0u;
        /// <summary>How much further out the paving of a big road goes, because it begins behind the grass: so two metres of it are left to walk on, as on Ali Hassan Mwinyi and Sam Nujoma Road.</summary>
        public const double Behind = 0.95;
        public static bool HasVerge(Strip s) => s.Big;
        // colours shared by the game and the map picture
        /// <summary>The mwendokasi lanes are light grey concrete, not tarmac. The tint takes the sand colour out of the picture.</summary>
        public static uint Concrete(Strip s) => Slabs(s) ? 0xC0CCDEFFu : 0u;
        /// <summary>Roads of concrete: the bus lanes, also where the cars to town use one because their own lanes are dug up.</summary>
        static bool Slabs(Strip s) => s.Class == "busway" || s.Class == "trunk" && s.OneWay && s.Lanes == 1 && s.Name == "Morogoro Road";
        public static uint Kerb(Strip s) => s.Class == "busway" ? 0xB9B2A6FFu : s.Class == "service" ? 0xC9A878FFu : 0xCDBFA8FFu;
        public static uint Tarmac(Strip s) => Slabs(s) ? 0u : s.Class == "service" ? 0xFFE6C0FFu : s.Class == "residential" || s.Class == "unclassified" ? 0xFFF8F0FFu : 0xF6F0F4FFu;
    }
}
