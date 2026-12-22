using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>Plain vertex lists. x is east, y is NORTH here (flipped from game coordinates), z is up towards the camera as a negative number.</summary>
    public class MeshLists
    {
        public readonly List<float> Pos = new List<float>(), Uv = new List<float>(); public readonly List<byte> Col = new List<byte>(); public readonly List<int> Tri = new List<int>();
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

        public static MeshLists Roads(World w, double pad, Func<Strip, uint> colour)
        {
            var m = new MeshLists();
            foreach (var s in w.Strips)
            {
                uint c = colour(s); if (c == 0) continue; double h = s.Half + pad; var l = s.Line;
                for (int i = 0; i < l.X.Length; i++)
                {
                    int o = m.Vert(l.X[i], l.Y[i], 0, l.X[i] / Tile, l.Y[i] / Tile, c), n = 12;
                    for (int k = 0; k < n; k++) { double a = k * Math.PI * 2 / n, x = l.X[i] + Math.Cos(a) * h, y = l.Y[i] + Math.Sin(a) * h; m.Vert(x, y, 0, x / Tile, y / Tile, c); }
                    for (int k = 0; k < n; k++) { m.Tri.Add(o); m.Tri.Add(o + 1 + k); m.Tri.Add(o + 1 + (k + 1) % n); }
                    if (i == 0) continue; double tx = (l.X[i] - l.X[i - 1]) / (l.S[i] - l.S[i - 1]), ty = (l.Y[i] - l.Y[i - 1]) / (l.S[i] - l.S[i - 1]); var q = new int[4];
                    for (int k = 0; k < 4; k++) { int e = k == 0 || k == 3 ? i - 1 : i; double sd = k < 2 ? h : -h, x = l.X[e] - ty * sd, y = l.Y[e] + tx * sd; q[k] = m.Vert(x, y, 0, x / Tile, y / Tile, c); }
                    m.Quad(q[0], q[1], q[2], q[3]);
                }
            }
            return m;
        }

        public static MeshLists Markings(World w)
        {
            var m = new MeshLists(); double x, y, tx, ty;
            for (int i = 0; i < w.Strips.Length; i++)
            {
                var s = w.Strips[i]; if (s.Half < 4 || s.Class == "trunk_link" || s.Class == "primary_link") continue; bool big = s.OneWay;
                for (double d = 3; d < s.Line.Length - 3; d += 7) { s.Line.Sample(d, out x, out y, out tx, out ty); if (!Crossed(w, i, x, y)) m.Rect(x, y, tx, ty, 1.6, 0.11, 0, 0xF4F0E4E0); }
                if (big) for (int side = -1; side <= 1; side += 2) for (double d = 2; d < s.Line.Length - 2; d += 4)
                { s.Line.Sample(d, out x, out y, out tx, out ty); x -= ty * side * (s.Half - 0.45); y += tx * side * (s.Half - 0.45); if (!Crossed(w, i, x, y)) m.Rect(x, y, tx, ty, 2.02, 0.08, 0, 0xF4F0E4C0); }
            }
            return m;
        }
        static bool Crossed(World w, int self, double x, double y) => w.RoadGapExcept(x, y, self) < 0.6;

        public static Dictionary<long, MeshLists> Buildings(World w)
        {
            var o = new Dictionary<long, MeshLists>();
            foreach (var b in w.Buildings)
            {
                long key = (long)Math.Floor(b.X / Chunk) * 100000 + (long)Math.Floor(b.Y / Chunk); if (!o.TryGetValue(key, out var m)) o[key] = m = new MeshLists();
                double[] px = new double[4], py = new double[4]; for (int k = 0; k < 4; k++) { double a = k == 0 || k == 3 ? -b.W : b.W, c = k < 2 ? -b.D : b.D; px[k] = b.X + b.Ux * a - b.Uy * c; py[k] = b.Y + b.Uy * a + b.Ux * c; }
                double u0 = b.Style / 8.0 + 0.003, u1 = (b.Style + 1) / 8.0 - 0.003;
                for (int k = 0; k < 4; k++)
                {
                    int n = (k + 1) % 4; double ex = px[n] - px[k], ey = py[n] - py[k], l = Math.Sqrt(ex * ex + ey * ey), light = 0.80 + 0.20 * (ey * -0.6 + -ex * -0.8) / l; byte g = (byte)(255 * light), bl = (byte)Math.Min(255, 255 * light * 1.03); uint col = (uint)g << 24 | (uint)g << 16 | (uint)bl << 8 | 255, low = (uint)(g * 0.72) << 24 | (uint)(g * 0.7) << 16 | (uint)(bl * 0.74) << 8 | 255;
                    // tall or wide walls keep their window size by showing only part of the picture
                    double uw = u0 + (u1 - u0) * Math.Min(1, b.Style < 4 ? Math.Max(0.4, Math.Round(l / 3.2) / 5) : 1), vh = b.Style < 4 ? Math.Min(1, Math.Max(0.4, Math.Round(b.H / 3.2) / 5)) : b.Style == 6 ? b.H / 7.8 : 1;
                    int a = m.Vert(px[k], py[k], 0, u0, 0.504, low), c = m.Vert(px[k], py[k], b.H, u0, 0.504 + 0.492 * vh, col), d = m.Vert(px[n], py[n], b.H, uw, 0.504 + 0.492 * vh, col), e = m.Vert(px[n], py[n], 0, uw, 0.504, low); m.Quad(a, c, d, e);
                }
                int r = m.Count; for (int k = 0; k < 4; k++) m.Vert(px[k], py[k], b.H, k == 0 || k == 3 ? u0 : u1, k < 2 ? 0.496 : 0.006, 0xFFFFFFFF); m.Quad(r, r + 1, r + 2, r + 3);
            }
            return o;
        }

        public static MeshLists BuildingShadows(World w)
        {
            var m = new MeshLists();
            foreach (var b in w.Buildings) { double s = Math.Min(b.H, 12) * 0.42; m.Rect(b.X + s, b.Y + s * 0.8, b.Ux, b.Uy, b.W + 0.4, b.D + 0.4, 0, 0x2A1C3050); }
            return m;
        }

        /// <summary>kind: 0 mango, 1 palm, 2 and 3 umbrellas, 4 boat. Set shadow for the dark copy on the ground.</summary>
        public static MeshLists Plants(World w, int kind, bool shadow)
        {
            var m = new MeshLists(); var t = w.Data.trees;
            for (int i = 0; i + 3 < t.Length; i += 4)
            {
                if (t[i + 3] != kind) continue; double x = t[i] / 10.0, y = t[i + 1] / 10.0, r = t[i + 2] / 10.0 * (kind == 4 ? 1.2 : 1.25), a = (i * 37 % 628) / 100.0, h = kind == 4 ? 0 : kind < 2 ? 4.5 : 2;
                if (shadow) m.Rect(x + h * 0.42, y + h * 0.34, Math.Cos(a), Math.Sin(a), r, r, 0, 0x2A1C3060); else m.Rect(x, y, Math.Cos(a), Math.Sin(a), r, kind == 4 ? r * 0.375 : r, h, 0xFFFFFFFF);
            }
            return m;
        }

        public static MeshLists Holes(World w)
        {
            var m = new MeshLists(); int i = 0; foreach (var h in w.Holes) { double a = i++ * 2.4; m.Rect(h.X, h.Y, Math.Cos(a), Math.Sin(a), h.R * 1.1, h.R * 1.1, 0, 0xFFFFFFFF); }
            return m;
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

        // colours shared by the game and the map picture
        public static uint Kerb(Strip s) => s.Class == "busway" ? 0xB9B2A6FFu : s.Class == "service" ? 0xC9A878FFu : 0xCDBFA8FFu;
        public static uint Tarmac(Strip s) => s.Class == "busway" ? 0xFFF3E6FFu : s.Class == "service" ? 0xE8DCC8FFu : s.Class == "residential" || s.Class == "unclassified" ? 0xD8D2CCFFu : 0xB8B8C4FFu;
    }
}
