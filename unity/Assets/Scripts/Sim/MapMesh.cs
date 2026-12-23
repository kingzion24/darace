using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>Plain vertex lists. x is east, y is NORTH here (flipped from game coordinates), z is up towards the camera as a negative number.</summary>
    public class MeshLists
    {
        public readonly List<float> Pos = new List<float>(), Uv = new List<float>(); public readonly List<byte> Col = new List<byte>(); public readonly List<int> Tri = new List<int>();
        /// <summary>Which way the surface faces, x y z per point. Empty means: work it out from the shape.</summary>
        public readonly List<float> Nrm = new List<float>();
        public int Count => Pos.Count / 3;
        public int Vert(double x, double y, double z, double u, double v, uint rgba)
        {
            Pos.Add((float)x); Pos.Add((float)-y); Pos.Add((float)-z); Uv.Add((float)u); Uv.Add((float)v);
            Col.Add((byte)(rgba >> 24)); Col.Add((byte)(rgba >> 16)); Col.Add((byte)(rgba >> 8)); Col.Add((byte)rgba); return Count - 1;
        }
        public void Quad(int a, int b, int c, int d) { Tri.Add(a); Tri.Add(b); Tri.Add(c); Tri.Add(a); Tri.Add(c); Tri.Add(d); }
        /// <summary>A flat rectangle: centre, unit direction, half sizes along and across. The picture's top points along the direction.</summary>
        public void Rect(double x, double y, double ux, double uy, double hl, double hw, double z, uint col)
        {
            int a = Vert(x - ux * hl + uy * hw, y - uy * hl - ux * hw, z, 0, 0, col), b = Vert(x + ux * hl + uy * hw, y + uy * hl - ux * hw, z, 0, 1, col);
            int c = Vert(x + ux * hl - uy * hw, y + uy * hl + ux * hw, z, 1, 1, col), d = Vert(x - ux * hl - uy * hw, y - uy * hl + ux * hw, z, 1, 0, col); Quad(a, b, c, d);
        }
    }

    /// <summary>Builds the town's geometry from the map: road surfaces, markings, buildings, trees.</summary>
    public static class MapMesh
    {
        public const double Chunk = 256; const double Tile = 8;

        /// <summary>Every road, made wider by pad. With along, the picture follows the road instead of the compass, for paving.</summary>
        public static MeshLists Roads(World w, double pad, Func<Strip, uint> colour, double tile = Tile, bool along = false, bool ends = true)
        {
            var m = new MeshLists(); int self = -1;
            foreach (var s in w.Strips)
            {
                self++; uint c = colour(s); if (c == 0) continue; double h = s.Half + pad; var l = s.Line;
                for (int i = 0; i < l.X.Length; i++)
                {   // rounds off the bends and, if asked, the ends
                    bool end = i == 0 || i == l.X.Length - 1; if (end && !ends) continue;
                    if (!end) { double ax = l.X[i] - l.X[i - 1], ay = l.Y[i] - l.Y[i - 1], bx = l.X[i + 1] - l.X[i], by = l.Y[i + 1] - l.Y[i]; if (ax * bx + ay * by > 0 && Math.Abs(ax * by - ay * bx) < 0.02 * (l.S[i] - l.S[i - 1]) * (l.S[i + 1] - l.S[i])) continue; }
                    int o = m.Vert(l.X[i], l.Y[i], 0, l.X[i] / tile, l.Y[i] / tile, c), n = 12;
                    double wide = end && pad == 0 && w.RoadGapExcept(l.X[i], l.Y[i], self) < 1 ? h + 1.7 : h; // where streets meet the corners are cut, and no scrap of grass is left between the lanes
                    for (int k = 0; k < n; k++) { double a = k * Math.PI * 2 / n, x = l.X[i] + Math.Cos(a) * wide, y = l.Y[i] + Math.Sin(a) * wide; m.Vert(x, y, 0, x / tile, y / tile, c); }
                    for (int k = 0; k < n; k++) { m.Tri.Add(o); m.Tri.Add(o + 1 + k); m.Tri.Add(o + 1 + (k + 1) % n); }
                    }
                for (int i = 1; i < l.X.Length; i++)
                {
                    double tx = (l.X[i] - l.X[i - 1]) / (l.S[i] - l.S[i - 1]), ty = (l.Y[i] - l.Y[i - 1]) / (l.S[i] - l.S[i - 1]); var q = new int[4];
                    for (int k = 0; k < 4; k++) { int e = k == 0 || k == 3 ? i - 1 : i; double sd = k < 2 ? h : -h, x = l.X[e] - ty * sd, y = l.Y[e] + tx * sd; q[k] = along ? m.Vert(x, y, 0, l.S[e] / tile, sd / tile, c) : m.Vert(x, y, 0, x / tile, y / tile, c); }
                    m.Quad(q[0], q[1], q[2], q[3]);
                }
            }
            return m;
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
            const uint white = 0xF4F0E4E0, soft = 0xF4F0E4C0, yellow = 0xE8B83AE0; var m = new MeshLists();
            for (int i = 0; i < w.Strips.Length; i++)
            {
                var s = w.Strips[i]; if (s.Class == "residential" || s.Class == "unclassified" || s.Class.EndsWith("_link")) continue; int self = i;
                void Line(double across, double step, double half, double thick, uint col)
                { for (double d = step / 2; d < s.Line.Length - half; d += step) { s.Line.Sample(d, out var x, out var y, out var tx, out var ty); x -= ty * across; y += tx * across; if (!Crossed(w, self, x, y)) m.Rect(x, y, tx, ty, half, thick, 0, col); } }
                if (s.Class == "busway") { for (int e = -1; e <= 1; e += 2) Line(e * (s.Half - 0.15), 4, 2.02, 0.07, yellow); continue; }
                for (int k = 1; k < s.Each; k++) { double at = (s.LaneAt(k - 1) + s.LaneAt(k)) / 2; Line(at, 7, 1.6, 0.09, white); if (!s.OneWay) Line(-at, 7, 1.6, 0.09, white); }
                if (!s.OneWay) { if (s.Each > 1) { Line(-0.14, 4, 2.02, 0.07, white); Line(0.14, 4, 2.02, 0.07, white); } else Line(0, 6, 1.5, 0.09, white); }
                if (s.OneWay || s.Each > 1) for (int e = -1; e <= 1; e += 2) Line(e * (s.Half - 0.35), 4, 2.02, 0.07, soft);
            }
            return m;
        }
        static bool Crossed(World w, int self, double x, double y) => w.RoadGapExcept(x, y, self) < 0.6;

        public static MeshLists Holes(World w)
        {
            var m = new MeshLists(); int i = 0; foreach (var h in w.Holes) { double a = i++ * 2.4; m.Rect(h.X, h.Y, Math.Cos(a), Math.Sin(a), h.R * 1.1, h.R * 1.1, 0, 0xFFFFFFFF); }
            return m;
        }

        /// <summary>Speed humps: a low rounded ridge across the street, painted in stripes.</summary>
        public static MeshLists Humps(World w)
        {
            var m = new MeshLists(); foreach (var h in w.Humps)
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
        public static MeshLists Lights(double halfL, double halfW, bool single, bool brake)
        {
            var m = new MeshLists(); void Spot(double x, double y, double z, double r, uint col) { int a = m.Vert(x - r, -y, z - r, 0, 0, col); m.Vert(x + r, -y, z - r, 1, 0, col); m.Vert(x + r, -y, z + r, 1, 1, col); m.Vert(x - r, -y, z + r, 0, 1, col); m.Quad(a, a + 1, a + 2, a + 3); }
            double low = halfW > 1.1 ? 0.95 : 0.75; for (int e = single ? 0 : -1; e <= (single ? 0 : 1); e += 2)
            {
                double x = e * (halfW - 0.22); if (brake) { Spot(x, -halfL - 0.06, low, 0.42, 0xFF301800); Spot(x, -halfL - 0.07, low, 0.15, 0xFFB09000); continue; }
                Spot(x, -halfL - 0.05, low, 0.3, 0xC01208FF); Spot(x, -halfL - 0.06, low, 0.1, 0xFF6040FF); Spot(x, halfL + 0.05, low, 0.6, 0xB0A080FF); Spot(x, halfL + 0.06, low, 0.17, 0xFFFFF0FF);
            }
            return m;
        }
        public static MeshLists Beam(double halfL, double halfW) { var m = new MeshLists(); for (int k = 0; k < 2; k++) m.Rect(0, -halfL - 5.5 - k * 2, 0, -1, 6 + k * 3, halfW + 1 + k, 0.04, 0xA0907AFF); return m; }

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
            var m = new MeshLists(); void Yard(double X, double Y, double ux, double uy, double w2, double d2)
            { int o = m.Count; for (int k = 0; k < 4; k++) { double a = k == 0 || k == 3 ? -w2 : w2, c = k < 2 ? -d2 : d2, x = X + ux * a - uy * c, y = Y + uy * a + ux * c; m.Vert(x, y, 0, x / Tile, y / Tile, 0xDCC8A8FF); } m.Quad(o, o + 1, o + 2, o + 3); }
            foreach (var b in w.Buildings) if (b.Style <= 3) Yard(b.X, b.Y, b.Ux, b.Uy, b.W + 5, b.D + 5);
            foreach (var q in w.Data.landmarks) { double l = Math.Sqrt((double)q.tx * q.tx + (double)q.ty * q.ty), more = q.n == "landmark_stadium" ? 40 : q.n == "landmark_kariakoo" ? 12 : 0; if (more > 0) Yard(q.x / 10.0, q.y / 10.0, q.tx / l, q.ty / l, q.w / 10.0 + more, q.d / 10.0 + more); }
            return m;
        }
        /// <summary>Paving beside the road (tracks have none), and the grass between the kerb and the paving of big roads.</summary>
        public static uint Paving(Strip s) => s.Class == "service" ? 0u : 0xFFFFFFFFu;
        public static uint Grass(Strip s) => HasVerge(s) ? 0xFFFFFFFFu : 0u;
        public static bool HasVerge(Strip s) => s.Half > 4 && s.Class != "busway" && s.Class != "service";
        // colours shared by the game and the map picture
        public static uint Kerb(Strip s) => s.Class == "busway" ? 0xB9B2A6FFu : s.Class == "service" ? 0xC9A878FFu : 0xCDBFA8FFu;
        public static uint Tarmac(Strip s) => s.Class == "busway" ? 0xF0B8A0FFu : s.Class == "service" ? 0xFFE6C0FFu : s.Class == "residential" || s.Class == "unclassified" ? 0xFFF8F0FFu : 0xF6F0F4FFu;
    }
}
