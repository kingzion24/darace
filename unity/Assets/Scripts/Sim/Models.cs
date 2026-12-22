using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>
    /// The 3D models, built from simple shapes in code. Sizes are metres.
    /// x is right, y is forward, z is up, and the model stands on z = 0.
    /// </summary>
    public class ModelMaker
    {
        public readonly MeshLists Mesh; double ox, oy, oz, ux, uy; // where the model stands and which way its front points
        public ModelMaker(MeshLists into = null) { Mesh = into ?? new MeshLists(); Place(0, 0, 0, 1); }
        /// <summary>Put what follows at a spot in the town (game coordinates, y south) facing (hx, hy).</summary>
        public ModelMaker Place(double x, double y, double hx, double hy, double z = 0) { ox = x; oy = y; oz = z; ux = hx; uy = hy; local = false; return this; }
        /// <summary>For a model that Unity moves about: front along +y.</summary>
        public ModelMaker Local() { local = true; return this; }
        bool local;
        /// <summary>Pictures per metre, for surfaces with a pattern.</summary>
        public double Uv = 0;

        public int V(double x, double y, double z, uint col)
        {
            double u = Uv > 0 ? (x + y) * Uv : 0.5, v = Uv > 0 ? z * Uv + (x - y) * Uv * 0.07 : 0.5; if (local) return Mesh.Vert(x, -y, z, u, v, col);
            return Mesh.Vert(ox + ux * y - uy * x, oy + uy * y + ux * x, oz + z, u, v, col);
        }
        public static uint Shade(uint c, double k)
        {
            uint P(int s) { double v = (c >> s & 255) * k; return (uint)(v > 255 ? 255 : v); }
            return P(24) << 24 | P(16) << 16 | P(8) << 8 | (c & 255);
        }

        /// <summary>A box whose top can be smaller or shifted: y0..y1 and half width w at the bottom, ty0..ty1 and tw at the top.</summary>
        public Block Box(double y0, double y1, double w, double z0, double z1, uint col, double? ty0 = null, double? ty1 = null, double? tw = null, double x = 0)
        {
            var b = new Block { M = this, X = x, Y0 = y0, Y1 = y1, W = w, Z0 = z0, Z1 = z1, T0 = ty0 ?? y0, T1 = ty1 ?? y1, TW = tw ?? w };
            foreach (var s in "FBLRT") b.Paint(s, 0, 1, 0, 1, col, 0); return b;
        }

        public class Block
        {
            public ModelMaker M; public double X, Y0, Y1, W, Z0, Z1, T0, T1, TW;
            /// <summary>Paints part of one side: F front, B back, L left, R right, T top. u runs along the side, v runs up (or forward on top), both 0..1.</summary>
            public Block Paint(char side, double u0, double u1, double v0, double v1, uint col, double lift = 0.015)
            {
                uint top = col, low = side == 'T' ? col : Shade(col, 0.9);
                int P(double u, double v, uint c)
                {
                    double w = W + (TW - W) * v, a = Y0 + (T0 - Y0) * v, b = Y1 + (T1 - Y1) * v, z = Z0 + (Z1 - Z0) * v;
                    switch (side)
                    {
                        case 'F': return M.V(X + w * (2 * u - 1), b + lift, z, c);
                        case 'B': return M.V(X + w * (2 * u - 1), a - lift, z, c);
                        case 'L': return M.V(X - w - lift, a + (b - a) * u, z, c);
                        case 'R': return M.V(X + w + lift, a + (b - a) * u, z, c);
                        default: return M.V(X + TW * (2 * u - 1), T0 + (T1 - T0) * v, Z1 + lift, c);
                    }
                }
                M.Mesh.Quad(P(u0, v0, low), P(u0, v1, top), P(u1, v1, top), P(u1, v0, low)); return this;
            }
            public Block Both(double u0, double u1, double v0, double v1, uint col) => Paint('L', u0, u1, v0, v1, col).Paint('R', u0, u1, v0, v1, col);
            /// <summary>A row of n windows on both sides.</summary>
            public Block Windows(int n, double u0, double u1, double v0, double v1, uint col, double gap = 0.12)
            { double s = (u1 - u0) / n; for (int i = 0; i < n; i++) Both(u0 + s * (i + gap / 2), u0 + s * (i + 1 - gap / 2), v0, v1, col); return this; }
        }

        /// <summary>A round bar between two points, r0 thick at the start and r1 at the end.</summary>
        public ModelMaker Rod(double x0, double y0, double z0, double x1, double y1, double z1, double r0, double r1, uint col, int n = 6, bool caps = false, uint? cap = null)
        {
            double dx = x1 - x0, dy = y1 - y0, dz = z1 - z0, l = Math.Sqrt(dx * dx + dy * dy + dz * dz); dx /= l; dy /= l; dz /= l;
            double ax, ay, az; if (Math.Abs(dz) < 0.9) { ax = -dy; ay = dx; az = 0; } else { ax = 0; ay = dz; az = -dy; } double al = Math.Sqrt(ax * ax + ay * ay + az * az); ax /= al; ay /= al; az /= al; double bx = dy * az - dz * ay, by = dz * ax - dx * az, bz = dx * ay - dy * ax;
            int o = Mesh.Count;
            for (int k = 0; k <= n; k++)
            {
                double t = k * Math.PI * 2 / n, c = Math.Cos(t), s = Math.Sin(t), nx = ax * c + bx * s, ny = ay * c + by * s, nz = az * c + bz * s; uint q = col;
                V(x0 + nx * r0, y0 + ny * r0, z0 + nz * r0, q); V(x1 + nx * r1, y1 + ny * r1, z1 + nz * r1, q);
            }
            for (int k = 0; k < n; k++) Mesh.Quad(o + 2 * k, o + 2 * k + 1, o + 2 * k + 3, o + 2 * k + 2);
            if (caps) for (int e = 0; e < 2; e++)
            {
                double px = e == 0 ? x0 : x1, py = e == 0 ? y0 : y1, pz = e == 0 ? z0 : z1, r = e == 0 ? r0 : r1; uint q = cap ?? Shade(col, 0.95); int m = V(px, py, pz, q);
                for (int k = 0; k <= n; k++) { double t = k * Math.PI * 2 / n, c = Math.Cos(t) * r, s = Math.Sin(t) * r; V(px + ax * c + bx * s, py + ay * c + by * s, pz + az * c + bz * s, q); } for (int k = 0; k < n; k++) { Mesh.Tri.Add(m); Mesh.Tri.Add(m + 1 + k); Mesh.Tri.Add(m + 2 + k); }
            }
            return this;
        }
        /// <summary>A thin square bar between two points given as (y, x, z), for rails and posts.</summary>
        public void Bar(double y0, double x0, double z0, double y1, double x1, double z1, double r, uint col) => Rod(x0, y0, z0, x1, y1, z1, r, r, col, 4);
        /// <summary>A block centred at (y along, x across) with half sizes.</summary>
        public void Slab(double y, double x, double hy, double hx, double z0, double z1, uint col) => Box(y - hy, y + hy, hx, z0, z1, col, x: x);
        /// <summary>A sloping sheet from (x0, z0) to (x1, z1), y0..y1 long.</summary>
        public void Sheet(double y0, double y1, double x0, double z0, double x1, double z1, double thick, uint col)
        {
            double w = Math.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0)); int P(double x, double y, double z, double v) { int i = V(x, y, z, col); Mesh.Uv[2 * i] = (float)(y * Uv); Mesh.Uv[2 * i + 1] = (float)(v * Uv); return i; }
            for (int k = 0; k < 2; k++) { double t = k * thick; Mesh.Quad(P(x0, y0, z0 - t, 0), P(x1, y0, z1 - t, w), P(x1, y1, z1 - t, w), P(x0, y1, z0 - t, 0)); } Mesh.Quad(P(x0, y0, z0, 0), P(x0, y0, z0 - thick, 0), P(x0, y1, z0 - thick, 0), P(x0, y1, z0, 0));
        }
        public void Gable(double y, double w, double z0, double z1, uint col) { int a = V(-w, y, z0, col); V(w, y, z0, col); V(0, y, z1, col); Mesh.Tri.Add(a); Mesh.Tri.Add(a + 1); Mesh.Tri.Add(a + 2); }
        public ModelMaker Wheel(double x, double y, double r, double w)
        {
            Rod(x - w, y, r, x + w, y, r, r, r, 0x18181AFF, 14, true, 0x141416FF); foreach (int s in new[] { -1, 1 })
            {
                Rod(x + s * w, y, r, x + s * (w + 0.012), y, r, r * 0.66, r * 0.62, 0x8E9498A0, 12, true, 0x2A2C2FC0); Rod(x + s * w, y, r, x + s * (w + 0.03), y, r, r * 0.2, r * 0.16, 0xA4AAAE70, 6, true); for (int k = 0; k < 5; k++) { double a = k * Math.PI * 0.4; Rod(x + s * (w + 0.014), y, r, x + s * (w + 0.014), y + Math.Cos(a) * r * 0.6, r + Math.Sin(a) * r * 0.6, r * 0.1, r * 0.08, 0xA4AAAE70, 3); }
            }
            return this;
        }
        /// <summary>A squashed ball; lit from above.</summary>
        public ModelMaker Ball(double x, double y, double z, double rx, double ry, double rz, uint col, int seg = 8, int rings = 5, double rough = 0, int seed = 0)
        {
            int o = Mesh.Count;
            for (int i = 0; i <= rings; i++) for (int k = 0; k <= seg; k++)
            {
                double p = Math.PI * i / rings, t = 2 * Math.PI * k / seg, nz = Math.Cos(p), s = Math.Sin(p), nx = Math.Cos(t) * s, ny = Math.Sin(t) * s, b = 1 + rough * Math.Sin((k % seg) * 2.3 + i * 1.9 + seed);
                V(x + nx * rx * b, y + ny * ry * b, z + nz * rz * b, Shade(col, 0.95 + 0.05 * nz + rough * 0.5 * Math.Sin((k % seg) * 3.1 + i * 2.7 + seed)));
            }
            for (int i = 0; i < rings; i++) for (int k = 0; k < seg; k++) { int a = o + i * (seg + 1) + k; Mesh.Quad(a, a + 1, a + seg + 2, a + seg + 1); }
            return this;
        }
        /// <summary>A stuffed bag: a box with every corner rounded off and a lumpy top.</summary>
        public void Sack(double x, double y, double z, double rx, double ry, double rz, uint col)
        {
            const int seg = 16, rings = 8; int o = Mesh.Count; double P(double v) => Math.Sign(v) * Math.Pow(Math.Abs(v), 0.45);
            for (int i = 0; i <= rings; i++) for (int k = 0; k <= seg; k++) { double p = Math.PI * i / rings, t = 2 * Math.PI * k / seg, s = P(Math.Sin(p)), b = 1 + 0.04 * Math.Sin((k % seg) * 2.1 + i + x * 9); V(x + P(Math.Cos(t)) * s * rx * b, y + P(Math.Sin(t)) * s * ry * b, z + P(Math.Cos(p)) * rz * (1 + 0.1 * Math.Sin((k % seg) * 1.3 + y * 5)), col); }
            for (int i = 0; i < rings; i++) for (int k = 0; k < seg; k++) { int a = o + i * (seg + 1) + k; Mesh.Quad(a, a + 1, a + seg + 2, a + seg + 1); }
        }
        public void Person(double x, double y, double z, uint shirt, uint legs, uint skin, bool sitting = false, uint? hat = null)
        {
            if (sitting) { foreach (int s in new[] { -1, 1 }) { Rod(x + s * 0.17, y, z + 0.08, x + s * 0.24, y + 0.42, z + 0.05, 0.1, 0.08, legs); Rod(x + s * 0.24, y + 0.42, z + 0.05, x + s * 0.24, y + 0.3, z - 0.4, 0.08, 0.06, legs); } }
            else { foreach (int s in new[] { -1, 1 }) Rod(x + s * 0.1, y + s * 0.06, z, x + s * 0.09, y, z + 0.82, 0.07, 0.1, legs); z += 0.78; }
            double lean = sitting ? 0.08 : 0; Ball(x, y + lean * 0.2, z + 0.1, 0.19, 0.16, 0.18, legs, 8, 4); Ball(x, y + lean * 0.6, z + 0.32, 0.2, 0.145, 0.33, shirt, 9, 6); Ball(x, y + lean, z + 0.5, 0.235, 0.12, 0.13, shirt, 9, 4); Rod(x, y + lean, z + 0.55, x, y + lean * 1.3, z + 0.7, 0.06, 0.055, skin, 8); Ball(x, y + lean * 1.4, z + 0.8, 0.1, 0.12, 0.14, skin, 8, 6);
            if (!sitting) foreach (int s in new[] { -1, 1 }) { Rod(x + s * 0.23, y, z + 0.52, x + s * 0.29, y + 0.02, z + 0.24, 0.055, 0.045, shirt, 8); Rod(x + s * 0.29, y + 0.02, z + 0.24, x + s * 0.28, y + 0.1, z - 0.02, 0.042, 0.035, skin, 8); }
            if (hat.HasValue) Ball(x, y + lean * 1.4 - 0.01, z + 0.85, 0.135, 0.15, 0.135, hat.Value, 10, 6);
        }
    }

    /// <summary>
    /// A smooth car body. Give the outline seen from the side, as y, z pairs from the back bumper up over the roof to the front bumper,
    /// and how wide the body is at each height. Windows, lamps and stripes are then laid on its surface.
    /// </summary>
    public class Shell
    {
        readonly ModelMaker m; readonly double[] py, pz, ny, nz, len; readonly int n; readonly Func<double, double> wide; readonly double round, belt;
        /// <summary>Makes the body narrower towards one end: 1 is full width.</summary>
        public Func<double, double> Pinch = y => 1;
        /// <summary>Where the side panel ends, for parts that are open below.</summary>
        public Func<double, double> Floor;
        public Shell(ModelMaker maker, double[] outline, Func<double, double> width, double rounding, double beltHeight)
        {
            m = maker; wide = width; round = rounding; belt = beltHeight; int c = outline.Length / 2; const int parts = 3; n = (c - 1) * parts + 1; py = new double[n]; pz = new double[n]; ny = new double[n]; nz = new double[n]; len = new double[n]; double Q(int i, int k) => outline[2 * Math.Max(0, Math.Min(c - 1, i)) + k];
            for (int i = 0; i < n; i++)
            {   // a soft curve through the points
                int a = Math.Min(i / parts, c - 2); double t = i / (double)parts - a; double Curve(int k) { double p0 = Q(a - 1, k), p1 = Q(a, k), p2 = Q(a + 1, k), p3 = Q(a + 2, k); return p1 + 0.5 * t * (p2 - p0 + t * (2 * p0 - 5 * p1 + 4 * p2 - p3 + t * (3 * (p1 - p2) + p3 - p0))); } py[i] = Curve(0); pz[i] = Curve(1); if (i > 0) len[i] = len[i - 1] + Math.Sqrt((py[i] - py[i - 1]) * (py[i] - py[i - 1]) + (pz[i] - pz[i - 1]) * (pz[i] - pz[i - 1]));
            }
            for (int i = 0; i < n; i++) { int a = Math.Max(0, i - 1), b = Math.Min(n - 1, i + 1); double dy = py[b] - py[a], dz = pz[b] - pz[a], l = Math.Sqrt(dy * dy + dz * dz); ny[i] = -dz / l; nz[i] = dy / l; }
        }
        /// <summary>A point on the body. Road dust gathers low down.</summary>
        int P(double x, double y, double z, uint col)
        {
            double t = Math.Max(0, Math.Min(1, (1.25 - z) / 0.95)), k = 0.42 * t * t; uint Mix(int at, double dust) => (uint)((col >> at & 255) * (1 - k) + dust * k); double rough = (col & 255) * (1 - k) + 230 * k; return m.V(x, y, z, Mix(24, 142) << 24 | Mix(16, 116) << 16 | Mix(8, 84) << 8 | (uint)rough);
        }
        double Half(double y, double z) => wide(z) * Pinch(y);
        public void Build(uint col)
        {
            int cols = 14, o = m.Mesh.Count; // across the back, roof and front, with the edges rolled over
            for (int i = 0; i < n; i++) for (int k = 0; k < cols; k++)
            {
                double x, inn = 0, w = Half(py[i], pz[i]); if (k < 5 || k > 8) { int e = k < 5 ? k : 13 - k; double a = Math.PI / 2 * (1 - e / 4.0); x = w - round * (1 - Math.Sin(a)); inn = round * (1 - Math.Cos(a)); if (k < 5) x = -x; } else x = (w - round) * (k - 6.5) / 2.5; if (k >= 5 && k <= 8) inn = -0.012 * (1 - Math.Abs(k - 6.5) / 2.5);
                P(x, py[i] - ny[i] * inn, pz[i] - nz[i] * inn, col);
            }
            for (int i = 0; i + 1 < n; i++) for (int k = 0; k + 1 < cols; k++) { int a = o + i * cols + k; m.Mesh.Quad(a, a + cols, a + cols + 1, a + 1); }
            for (int s = -1; s <= 1; s += 2)
            {   // side panels
                o = m.Mesh.Count; const int rows = 5; for (int i = 0; i < n; i++) for (int k = 0; k < rows; k++) { double y = py[i] - ny[i] * round, z = pz[i] - nz[i] * round, t = k / (rows - 1.0), to = Floor != null ? Floor(y) : belt, zz = z + (to - z) * t; P(s * Half(y, zz), y, zz, col); }
                for (int i = 0; i + 1 < n; i++) for (int k = 0; k + 1 < rows; k++) { int a = o + i * rows + k; if (s > 0) m.Mesh.Quad(a, a + rows, a + rows + 1, a + 1); else m.Mesh.Quad(a, a + 1, a + rows + 1, a + rows); }
            }
        }
        /// <summary>How far along the outline the point nearest to (y, z) is, on the front or the back half.</summary>
        public double At(double y, double z, bool front)
        { double best = 1e9, at = 0; for (int i = 0; i + 1 < n; i++) for (int k = 0; k < 4; k++) { double t = k / 4.0, a = py[i] + (py[i + 1] - py[i]) * t, b = pz[i] + (pz[i + 1] - pz[i]) * t, d = (a - y) * (a - y) + (b - z) * (b - z); if (a > (py[0] + py[n - 1]) / 2 != front) continue; if (d < best) { best = d; at = len[i] + (len[i + 1] - len[i]) * t; } } return at; }
        /// <summary>A patch on the back, roof or front: s0..s1 along the outline (see At), x0..x1 across (-1..1 is the full width).</summary>
        public void Skin(double s0, double s1, double x0, double x1, uint col, double lift = 0.014)
        {
            int o = m.Mesh.Count; const int a = 7, b = 5; for (int i = 0; i < a; i++)
            {
                double s = s0 + (s1 - s0) * i / (a - 1); int q = 0; while (q + 2 < n && len[q + 1] < s) q++; double t = Math.Max(0, Math.Min(1, (s - len[q]) / (len[q + 1] - len[q]))), y = py[q] + (py[q + 1] - py[q]) * t, z = pz[q] + (pz[q + 1] - pz[q]) * t, my = ny[q] + (ny[q + 1] - ny[q]) * t, mz = nz[q] + (nz[q + 1] - nz[q]) * t;
                for (int k = 0; k < b; k++) { double w = Half(y, z), x = w * (x0 + (x1 - x0) * k / (b - 1)), e = Math.Max(0, Math.Abs(x) - (w - round)), inn = round - Math.Sqrt(Math.Max(0, round * round - e * e)) - lift - 0.012 * Math.Max(0, 1 - Math.Abs(x) / (w - round)); P(x, y - my * inn, z - mz * inn, col); }
            }
            for (int i = 0; i + 1 < a; i++) for (int k = 0; k + 1 < b; k++) { int v = o + i * b + k; m.Mesh.Quad(v, v + b, v + b + 1, v + 1); }
        }
        /// <summary>A patch on both sides: a0..a1 along the bottom edge at height z0, b0..b1 along the top edge at z1.</summary>
        public void Side(double a0, double a1, double b0, double b1, double z0, double z1, uint col, double lift = 0.008)
        {
            for (int s = -1; s <= 1; s += 2) { int o = m.Mesh.Count, c = a1 - a0 > 0.5 ? 6 : 2; const int r = 3; for (int i = 0; i < c; i++) for (int k = 0; k < r; k++) { double t = k / (r - 1.0), u = i / (c - 1.0), y = (a0 + (b0 - a0) * t) * (1 - u) + (a1 + (b1 - a1) * t) * u, z = z0 + (z1 - z0) * t; P(s * (Half(y, z) + lift), y, z, col); } for (int i = 0; i + 1 < c; i++) for (int k = 0; k + 1 < r; k++) { int v = o + i * r + k; if (s > 0) m.Mesh.Quad(v, v + r, v + r + 1, v + 1); else m.Mesh.Quad(v, v + 1, v + r + 1, v + r); } }
        }
        /// <summary>The dark opening round a wheel, with a lip.</summary>
        public void Arch(double y, double z, double r)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                const int c = 14; int o = P(s * (Half(y, z) + 0.008), y, z, 0x0C0C0EFF); for (int k = 0; k <= c; k++) { double a = Math.PI * (-0.12 + 1.24 * k / c), q = y + Math.Cos(a) * r, h = Math.Max(0.2, z + Math.Sin(a) * r); P(s * (Half(q, h) + 0.008), q, h, 0x0C0C0EFF); } for (int k = 0; k < c; k++) { m.Mesh.Tri.Add(o); m.Mesh.Tri.Add(o + 1 + k); m.Mesh.Tri.Add(o + 2 + k); }
            }
        }
    }

    public static class Models
    {
        const uint Glass = 0x121A20FF & 0xFFFFFF14, Red = 0xA32A1CFF & 0xFFFFFF48, Sun = 0xD9981FFF & 0xFFFFFF50, White = 0xD2CFC5FF & 0xFFFFFF50, Dark = 0x1B1B1EFF & 0xFFFFFFB0, Lamp = 0xFFF3C4FF & 0xFFFFFF30, Tail = 0xB5170FFF & 0xFFFFFF38, Steel = 0x9EA4AAFF & 0xFFFFFF60, Skin = 0x5A3826FF;
        static readonly uint[] Shirts = { 0xE8452CFF, 0x2A8FD1FF, 0xFFC52EFF, 0xF6F3EAFF, 0x1F9D6BFF, 0x8E4BA8FF, 0xF08A3CFF };

        /// <summary>Builds a vehicle by its sprite name, e.g. "daladala" or "traffic_taxi".</summary>
        public static MeshLists Vehicle(string name)
        {
            var m = new ModelMaker().Local();
            switch (name)
            {
                case "daladala": Minibus(m, White, Red); break;
                case "traffic_daladala": Minibus(m, White, 0x1F689AFF & 0xFFFFFF50); break;
                case "boda": Boda(m, Red, Sun, 0xF08A3CFF, false); break;
                case "traffic_boda": Boda(m, 0x2A4C8FFF, White, 0x2A8FD1FF, true); break;
                case "bajaji": Bajaji(m, Sun, 0x1C5B40FF); break;
                case "traffic_bajaji": Bajaji(m, 0x22558AFF & 0xFFFFFF50, 0x1C2433FF); break;
                case "traffic_truck": Truck(m); break;
                case "traffic_brt": Brt(m); break;
                case "traffic_taxi": Car(m, White, 0x1F9D6BFF, true, false); break;
                case "traffic_car_silver": Car(m, 0x9CA3A8FF & 0xFFFFFF40, 0, false, false); break;
                case "traffic_car_red": Car(m, 0x8E2A20FF & 0xFFFFFF40, 0, false, false); break;
                case "traffic_car_blue": Car(m, 0x27497AFF & 0xFFFFFF40, 0, false, false); break;
                case "police_car": Car(m, White, 0x1C3F86FF, false, true); break;
                default: Car(m, 0xD6D4CCFF & 0xFFFFFF48, 0, false, false); break;
            }
            return m.Mesh;
        }

        const uint Rubber = 0x1A1A1CD8, Seam = 0x15161890, Plate = 0xF2C834A0, Chrome = 0xC4C8CC38;
        static double Lerp(double z, double z0, double a, double z1, double b) { double t = Math.Max(0, Math.Min(1, (z - z0) / (z1 - z0))); t = t * t * (3 - 2 * t); return a + (b - a) * t; }

        static void Car(ModelMaker m, uint col, uint stripe, bool taxi, bool police)
        {
            var b = new Shell(m, new[] { -2.02, .27, -2.12, .45, -2.12, .66, -2.06, .9, -1.9, 1.0, -1.55, 1.03, -1.2, 1.24, -.88, 1.4, -.45, 1.47, .05, 1.45, .42, 1.34, .75, 1.15, 1.02, 1.0, 1.4, .93, 1.8, .84, 2.05, .7, 2.13, .5, 2.05, .27 }, z => z < .62 ? Lerp(z, .25, .8, .62, .87) : z < .98 ? Lerp(z, .62, .87, .98, .83) : Lerp(z, .98, .82, 1.47, .6), .1, .58); b.Build(col);
            m.Box(-1.95, 1.95, .74, .19, .34, Rubber); foreach (double y in new[] { 1.3, -1.3 }) { b.Arch(y, .32, .4); foreach (int s in new[] { -1, 1 }) m.Wheel(s * .78, y, .32, .1); }
            if (stripe != 0) b.Side(-2.0, 1.98, -2.0, 1.95, .62, .75, stripe);
            // glass
            b.Side(-1.36, -.42, -.98, -.42, 1.02, 1.36, Glass); b.Side(-.34, .74, -.34, .3, 1.02, 1.36, Glass); b.Skin(b.At(.98, 1.03, true), b.At(.38, 1.36, true), -.86, .86, Glass); b.Skin(b.At(-1.52, 1.05, false), b.At(-.9, 1.39, false), -.84, .84, Glass);
            foreach (double y in new[] { -.38, .82, -1.1 }) b.Side(y, y + .012, y, y + .012, .36, y < -1 ? .9 : 1.0, Seam); b.Side(-.62, -.46, -.62, -.46, .84, .87, Chrome, .02); b.Side(.5, .66, .5, .66, .84, .87, Chrome, .02); b.Side(-.9, .9, -.9, .9, .26, .36, Rubber);
            // lights, plates, grille
            double k0 = b.At(-2.12, .66, false), k1 = b.At(-2.06, .87, false), f0 = b.At(2.12, .56, true), f1 = b.At(1.98, .75, true);
            foreach (int s in new[] { -1, 1 }) { b.Skin(k0, k1, s * .58, s * .97, Tail); b.Skin(f0, f1, s * .6, s * .96, Lamp); m.Box(.62, .74, .09, .98, 1.1, col, x: s * .94); m.Rod(s * .8, .68, 1.0, s * .9, .68, 1.03, .02, .02, Rubber, 4); m.Rod(s * .5, -2.0, .27, s * .5, -2.14, .27, .03, .03, Steel, 8, true); }
            b.Skin(b.At(-2.12, .5, false), b.At(-2.11, .62, false), -.3, .3, Plate, .012); b.Skin(f0, b.At(2.05, .7, true), -.5, .5, 0x101214A0); b.Skin(b.At(2.12, .4, true), b.At(2.12, .5, true), -.28, .28, 0xF4F2EAA0, .012); b.Skin(b.At(-2.03, .28, false), b.At(-2.1, .42, false), -.96, .96, Rubber); b.Skin(b.At(2.06, .28, true), b.At(2.11, .38, true), -.96, .96, Rubber);
            if (taxi) { m.Box(-.4, -.18, .32, 1.47, 1.62, Sun, -.36, -.22, .28); } if (police) { m.Box(-.42, -.2, .3, 1.47, 1.6, 0x1E50C830, x: -.3); m.Box(-.42, -.2, .3, 1.47, 1.6, 0xC8201830, x: .3); }
        }

        static void Minibus(ModelMaker m, uint col, uint band)
        {
            var b = new Shell(m, new[] { -2.98, .36, -3.06, .55, -3.07, 1.1, -3.04, 1.6, -2.98, 2.05, -2.86, 2.3, -2.6, 2.42, -1.4, 2.47, .4, 2.47, 1.7, 2.43, 2.08, 2.32, 2.38, 2.0, 2.66, 1.62, 2.86, 1.34, 3.0, 1.14, 3.08, .85, 3.08, .55, 2.99, .36 }, z => z < 1.1 ? Lerp(z, .35, 1.02, .8, 1.08) : Lerp(z, 1.1, 1.08, 2.45, .93), .13, .9); b.Build(col);
            m.Box(-2.9, 2.9, .95, .26, .45, Rubber); foreach (double y in new[] { 2.05, -1.95 }) { b.Arch(y, .39, .48); foreach (int s in new[] { -1, 1 }) m.Wheel(s * .95, y, .39, .13); }
            // painted band, all the way round
            b.Side(-2.98, 2.95, -2.98, 2.9, .72, 1.1, band); b.Side(-2.98, 2.88, -2.98, 2.86, 1.1, 1.16, Sun); b.Skin(b.At(-3.07, .72, false), b.At(-3.07, 1.1, false), -1, 1, band); b.Skin(b.At(-3.07, 1.1, false), b.At(-3.06, 1.16, false), -1, 1, Sun); b.Side(-2.95, 2.95, -2.95, 2.95, .36, .46, Rubber);
            // sliding windows down both sides, a few of them open
            double[] at = { -2.86, -1.92, -.98, -.04, .9 }; for (int i = 0; i < 5; i++) { b.Side(at[i] - .02, at[i] + .88, at[i] - .02, at[i] + .88, 1.29, 2.09, Rubber); b.Side(at[i] + .02, at[i] + .84, at[i] + .02, at[i] + .84, 1.33, 2.05, Glass, .009); b.Side(at[i] + .42, at[i] + .45, at[i] + .42, at[i] + .45, 1.33, 2.05, Steel, .013); }
            b.Side(1.86, 2.6, 1.86, 2.18, 1.3, 2.05, Glass); b.Skin(b.At(2.84, 1.38, true), b.At(2.16, 2.26, true), -.93, .93, Glass); b.Skin(b.At(-3.055, 1.36, false), b.At(-2.97, 2.08, false), -.85, .85, Rubber); b.Skin(b.At(-3.05, 1.4, false), b.At(-2.98, 2.04, false), -.81, .81, Glass, .01);
            foreach (double y in new[] { 1.82, 2.62, -.02, .92 }) b.Side(y, y + .014, y, y + .014, .5, y > 2.5 ? 1.28 : 2.12, Seam); b.Side(-1.9, 1, -1.9, 1, 1.21, 1.225, Seam); b.Side(1.95, 2.1, 1.95, 2.1, 1.19, 1.23, Chrome, .025); b.Side(.72, .87, .72, .87, 1.19, 1.23, Chrome, .025);
            b.Skin(b.At(-3.07, .7, false), b.At(-3.02, 2.2, false), -.008, .008, Seam, .012);
            double t0 = b.At(-3.07, .74, false), t1 = b.At(-3.07, 1.06, false), f0 = b.At(3.08, .74, true), f1 = b.At(3.03, 1.02, true);
            foreach (int s in new[] { -1, 1 })
            {
                b.Skin(t0, t1, s * .84, s * .97, Tail, .02); b.Skin(b.At(-3.07, .84, false), b.At(-3.07, .92, false), s * .84, s * .97, 0xE8923038, .026); b.Skin(f0, f1, s * .58, s * .95, Rubber); b.Skin(f0 + .03, f1 - .03, s * .61, s * .93, Lamp, .022);
                m.Rod(s * 1.0, 2.5, 1.6, s * 1.24, 2.62, 1.66, .02, .02, Rubber, 5); m.Box(2.58, 2.66, .1, 1.45, 1.84, Rubber, x: s * 1.27); m.Rod(s * .62, -2.95, .34, s * .62, -3.12, .34, .035, .035, Steel, 8, true);
            }
            b.Skin(f0, f1, -.54, .54, 0x16181AA0); for (int i = 0; i < 3; i++) b.Skin(f0 + .05 + i * .08, f0 + .075 + i * .08, -.52, .52, Chrome, .022); b.Skin(b.At(-3.06, .5, false), b.At(-3.07, .63, false), -.26, .26, Plate, .06); b.Skin(b.At(3.08, .52, true), b.At(3.08, .64, true), -.26, .26, 0xF4F2EAA0, .06);
            m.Box(-3.16, -2.98, 1.04, .4, .56, 0x2A2B2EC0, -3.16, -2.98, 1.02); m.Box(3.0, 3.16, 1.04, .4, .58, 0x2A2B2EC0, 3.0, 3.13, 1.0);
            // roof rack and the luggage every daladala seems to carry
            foreach (int s in new[] { -1, 1 }) { m.Rod(s * .78, -2.5, 2.62, s * .78, 1.4, 2.62, .022, .022, Steel, 6); for (int i = 0; i < 4; i++) m.Rod(s * .78, -2.5 + i * 1.3, 2.4, s * .78, -2.5 + i * 1.3, 2.62, .02, .02, Steel, 6); }
            for (int i = 0; i < 4; i++) m.Rod(-.78, -2.5 + i * 1.3, 2.56, .78, -2.5 + i * 1.3, 2.56, .018, .018, Steel, 6);
            m.Sack(-.36, -1.95, 2.72, .36, .5, .18, 0x2C5580E8); m.Sack(.4, -2.0, 2.71, .3, .42, .15, 0x9C7646F0); m.Sack(-.3, -.75, 2.73, .4, .5, .18, 0xB9AE94F0); m.Sack(-.24, -.8, 2.98, .34, .44, .13, 0x8D3B32F0); m.Box(-1.1, -.2, .26, 2.58, 2.86, 0x7A4630C8, x: .38); m.Rod(.12, -.65, 2.875, .64, -.65, 2.875, .012, .012, 0xC9B27AFF, 4);
        }

        static void Boda(ModelMaker m, uint col, uint helmet, uint vest, bool passenger)
        {
            m.Wheel(0, 0.86, 0.34, 0.06); m.Wheel(0, -0.72, 0.34, 0.08);
            m.Rod(0, 0.86, 0.34, 0, 0.5, 1.02, 0.05, 0.05, Steel); m.Rod(-0.38, 0.42, 1.1, 0.38, 0.42, 1.1, 0.03, 0.03, Dark); m.Box(0.5, 0.72, 0.12, 0.78, 1.0, White); m.Paintless(0.6, 1.12, 0.1, 0.7, 0.74, col);
            m.Box(-0.42, 0.42, 0.13, 0.34, 0.66, Dark); m.Box(-0.02, 0.46, 0.17, 0.66, 0.96, col, 0.02, 0.4, 0.12); m.Box(-0.98, 0.02, 0.16, 0.7, 0.84, 0x2B2B33FF); m.Paintless(-1.12, -0.5, 0.1, 0.62, 0.68, col);
            var r = m.Box(-1.1, -0.96, 0.13, 0.62, 0.78, Dark); r.Paint('B', 0.1, 0.9, 0.3, 0.95, Tail); m.Box(-1.08, -1.05, 0.12, 0.4, 0.56, 0xF2D45CFF); m.Rod(0.2, 0.1, 0.36, 0.22, -1.0, 0.46, 0.05, 0.07, Steel, 6, true);
            foreach (int s in new[] { -1, 1 }) { m.Rod(s * 0.26, 0.42, 1.1, s * 0.34, 0.42, 1.34, 0.015, 0.015, Dark, 4); m.Ball(s * 0.36, 0.42, 1.38, 0.09, 0.03, 0.06, 0x9FB4C0FF, 6, 4); }
            m.Person(0, -0.12, 0.84, vest, 0x2E3A55FF, Skin, true, helmet); foreach (int s in new[] { -1, 1 }) m.Rod(s * 0.24, -0.06, 1.34, s * 0.32, 0.4, 1.12, 0.07, 0.05, vest);
            if (passenger) m.Person(0, -0.62, 0.86, 0xE27A9AFF, 0x5A3B7AFF, Skin, true, 0xD8D8DCFF); else { m.Rod(-0.17, -0.345, 1.18, 0.17, -0.345, 1.18, 0.035, 0.035, 0xFFF7B0FF, 5); }
        }

        static void Bajaji(ModelMaker m, uint col, uint roof)
        {
            foreach (int s in new[] { -1, 1 }) m.Wheel(s * .58, -.86, .26, .07);
            // tub, open at the sides where people climb in
            var b = new Shell(m, new[] { -1.34, .26, -1.42, .42, -1.43, .7, -1.38, .92, -1.2, .98, -.6, .97, -.42, .6, -.3, .46, .4, .46, .52, .6, .62, .9, .8, 1.02, 1.05, .98, 1.26, .82, 1.4, .58, 1.36, .4, 1.2, .3 }, z => .69, .09, .42) { Pinch = y => y > .3 ? Lerp(y, .3, 1, 1.4, .5) : 1 }; b.Build(col);
            m.Box(-1.3, .9, .6, .22, .4, Rubber, -1.3, .8, .6); b.Arch(-.86, .26, .33); b.Side(-1.36, -.45, -1.36, -.5, .62, .68, roof); b.Skin(b.At(-1.42, .6, false), b.At(-1.42, .67, false), -.97, .97, roof);
            m.Ball(0, 1.18, .36, .13, .34, .2, col, 10, 6); m.Wheel(0, 1.2, .26, .055); m.Rod(0, 1.2, .26, 0, .82, 1.0, .035, .035, Steel, 8); m.Ball(0, 1.32, .84, .13, .08, .12, Rubber, 12, 8); m.Ball(0, 1.37, .84, .11, .06, .1, Lamp, 12, 8);
            // windscreen and canvas hood
            foreach (int s in new[] { -1, 1 }) { m.Rod(s * .56, .9, .98, s * .57, .56, 1.66, .025, .025, Rubber, 6); m.Rod(s * .66, -.42, .9, s * .64, -.42, 1.68, .022, .022, Rubber, 6); m.Rod(s * .66, .3, .5, s * .62, .5, 1.66, .02, .02, Rubber, 6); m.Rod(s * .58, .86, 1.12, s * .82, .92, 1.2, .012, .012, Rubber, 4); m.Ball(s * .84, .92, 1.24, .06, .02, .09, Rubber, 8, 6); }
            m.Box(.54, .9, .55, .99, 1.65, Glass, .54, .57, .55); m.Box(.86, .92, .57, .96, 1.0, Rubber);
            var h = new Shell(m, new[] { -1.36, .9, -1.36, 1.2, -1.3, 1.5, -1.16, 1.7, -.8, 1.77, 0, 1.79, .45, 1.76, .68, 1.68, .7, 1.62 }, z => Lerp(z, 1.4, .69, 1.8, .62), .1, 1.64) { Floor = y => y < -.5 ? .93 : 1.62 }; h.Build(roof | 0xE0); h.Skin(h.At(-1.36, 1.14, false), h.At(-1.27, 1.52, false), -.6, .6, Glass);
            foreach (int s in new[] { -1, 1 }) { b.Skin(b.At(-1.43, .72, false), b.At(-1.4, .88, false), s * .74, s * .95, Tail, .02); m.Rod(s * .3, .72, 1.08, s * .1, .8, 1.02, .02, .02, Rubber, 5); } b.Skin(b.At(-1.42, .44, false), b.At(-1.43, .57, false), -.3, .3, Plate, .015); m.Box(-1.5, -1.4, .66, .28, .38, 0x2A2B2EC0);
            // seats, driver, someone in the back
            m.Box(-1.2, -.7, .56, .46, .68, 0x3A2A22C0); m.Box(-1.22, -1.08, .56, .68, 1.12, 0x3A2A22C0); m.Box(-.2, .1, .3, .46, .66, 0x3A2A22C0); m.Person(0, .0, .72, White | 0xFF, 0x3B3B46FF, Skin, true); foreach (int s in new[] { -1, 1 }) m.Rod(s * .22, .04, 1.2, s * .28, .66, 1.08, .055, .04, White | 0xFF, 8); m.Person(-.25, -.92, .7, 0xB8543AFF, 0x2D3B57FF, Skin, true);
        }

        static void Truck(ModelMaker m)
        {
            foreach (int s in new[] { -1, 1 }) foreach (double y in new[] { 2.9, -1.7, -2.9 }) m.Wheel(s * .96, y, .48, .17); m.Box(-4.1, 3.4, .42, .55, .85, Rubber);
            var c = new Shell(m, new[] { 2.3, .6, 2.27, 1.2, 2.28, 2.2, 2.36, 2.52, 2.6, 2.64, 3.3, 2.64, 3.62, 2.54, 3.78, 2.3, 3.98, 1.7, 4.1, 1.45, 4.14, 1.0, 4.12, .62, 4.02, .48 }, z => Lerp(z, 1.5, 1.13, 2.65, 1.02), .12, 1.3); c.Build(0xD9772AFF & 0xFFFFFF50); c.Arch(2.9, .5, .6);
            c.Skin(c.At(3.98, 1.62, true), c.At(3.74, 2.38, true), -.92, .92, Glass); c.Side(2.75, 3.85, 2.75, 3.68, 1.6, 2.3, Glass); c.Side(2.62, 2.635, 2.62, 2.635, .8, 2.4, Seam); c.Skin(c.At(4.12, .95, true), c.At(4.1, 1.38, true), -.6, .6, 0x16181AA0); foreach (int s in new[] { -1, 1 }) { c.Skin(c.At(4.13, .8, true), c.At(4.13, 1.02, true), s * .68, s * .92, Lamp, .015); m.Box(3.7, 3.8, .1, 1.6, 2.2, Rubber, x: s * 1.34); m.Rod(s * 1.05, 3.7, 2.1, s * 1.34, 3.75, 2.15, .02, .02, Rubber, 5); } m.Box(4.05, 4.22, 1.12, .45, .72, 0x2A2B2EC0);
            // wooden and steel tipper body with ribs
            var bed = m.Box(-4.15, 2.15, 1.15, .86, 1.95, 0x35608CB0); for (int i = 0; i < 9; i++) foreach (int s in new[] { -1, 1 }) m.Box(-4.05 + i * .76, -3.95 + i * .76, .05, .86, 1.98, 0x2E547AB0, x: s * 1.19); m.Box(-4.2, 2.2, 1.21, 1.95, 2.05, 0x2E547AB0); m.Box(-4.22, -4.12, 1.15, .74, .88, 0xE8E2D2A0);
            foreach (int s in new[] { -1, 1 }) { m.Box(-4.26, -4.16, .14, .62, .8, Tail, x: s * .92); m.Box(-3.5, -3.44, .22, .2, .8, Rubber, x: s * .96); } m.Box(-4.25, -4.2, .28, .6, .74, Plate); bed.Both(0, 1, .44, .52, 0xE8E2D2B0);
            for (int i = 0; i < 6; i++) m.Sack(i % 2 * .3 - .15, -3.5 + i * 1.0, 2.05, .85, .56, .26, i % 2 == 0 ? 0xB9A070FFu : 0xA88C5CFFu);
        }

        static void Brt(ModelMaker m)
        {
            const uint blue = 0x1F6FAF48; var b = new Shell(m, new[] { -5.9, .38, -5.99, .7, -6.0, 1.6, -5.97, 2.6, -5.86, 3.0, -5.6, 3.12, -3, 3.15, 3, 3.15, 5.3, 3.12, 5.62, 3.0, 5.78, 2.6, 5.9, 1.7, 5.98, 1.1, 6.0, .7, 5.9, .38 }, z => Lerp(z, 1.2, 1.24, 3.15, 1.16), .12, 1.2); b.Build(blue); m.Box(-5.8, 5.8, 1.1, .28, .5, Rubber);
            foreach (double y in new[] { 4.0, -1.6, -4.2 }) { b.Arch(y, .48, .58); foreach (int s in new[] { -1, 1 }) m.Wheel(s * 1.06, y, .48, .16); } b.Side(-5.85, 5.75, -5.8, 5.5, 1.35, 2.62, Rubber); for (int i = 0; i < 9; i++) b.Side(-5.75 + i * 1.23, -4.6 + i * 1.23, -5.75 + i * 1.23, -4.6 + i * 1.23, 1.42, 2.55, Glass, .01); b.Side(-5.9, 5.85, -5.9, 5.85, 1.02, 1.2, 0xEDEDE850);
            foreach (double y in new[] { 1.9, -2.7 }) { b.Side(y, y + 1.2, y, y + 1.2, .5, 2.6, 0x23262A80, .014); b.Side(y + .06, y + .57, y + .06, y + .57, .62, 2.5, Glass, .02); b.Side(y + .63, y + 1.14, y + .63, y + 1.14, .62, 2.5, Glass, .02); }
            b.Skin(b.At(5.93, 1.35, true), b.At(5.76, 2.62, true), -.94, .94, Glass); b.Skin(b.At(5.74, 2.68, true), b.At(5.63, 2.96, true), -.7, .7, 0x101010A0); b.Skin(b.At(-6, 1.7, false), b.At(-5.97, 2.55, false), -.8, .8, Glass); b.Skin(b.At(-6, .8, false), b.At(-6, 1.5, false), -.6, .6, 0x1A2026B0);
            foreach (int s in new[] { -1, 1 }) { b.Skin(b.At(-6, .75, false), b.At(-6, 1.35, false), s * .8, s * .93, Tail, .015); b.Skin(b.At(6, .75, true), b.At(5.98, 1.0, true), s * .66, s * .93, Lamp, .015); m.Box(5.75, 5.85, .12, 1.9, 2.5, Rubber, x: s * 1.42); } m.Box(-4.2, -1.6, .8, 3.12, 3.36, 0xC9CED270, -4.1, -1.7, .7); m.Box(1, 3.2, .8, 3.12, 3.36, 0xC9CED270, 1.1, 3.1, .7);
        }
        static void Paintless(this ModelMaker m, double y0, double y1, double w, double z0, double z1, uint c) => m.Box(y0, y1, w, z0, z1, c);

        // ---- things that stand still: a list of what to build for each block of town, so only the blocks near you are made ----
        public static void Street(World w, Action<double, double, Action<SurfaceSet>> put)
        {
            void At(double x, double y, double hx, double hy, Action<ModelMaker> make) => put(x, y, s => make(new ModelMaker(s.On("paint")).Place(x, y, hx, hy)));
            var t = w.Data.trees;
            for (int j = 0; j + 3 < t.Length; j += 4)
            {
                double r = t[j + 2] / 10.0, a = j * 37 % 628 / 100.0; int kind = t[j + 3], i = j / 4;
                double px = t[j] / 10.0, py = t[j + 1] / 10.0; if (kind < 2) { put(px, py, s => { if (kind == 0) Mango(s, px, py, r, i); else Palm(s, px, py, r, i); }); continue; }
                At(px, py, Math.Cos(a), Math.Sin(a), m => { if (kind == 4) Boat(m, r); else Stall(m, r, kind == 2 ? Red : 0x1B86C9FFu, i); });
            }
            foreach (var z in w.Police)
            {
                double nx = -z.Ty, ny = z.Tx; At(z.X - nx * 5.2, z.Y - ny * 5.2, -z.Tx, -z.Ty, Officer); At(z.X - nx * 5.6 - z.Tx * 3, z.Y - ny * 5.6 - z.Ty * 3, -z.Tx, -z.Ty, Officer);
                At(z.X - nx * 6.6 + z.Tx * 5, z.Y - ny * 6.6 + z.Ty * 5, z.Tx, z.Ty, m => Car(m, White, 0x1C3F86FF, false, true));
                for (int i = 0; i < 4; i++) At(z.X - nx * 4.4 + z.Tx * (i * 3 - 4), z.Y - ny * 4.4 + z.Ty * (i * 3 - 4), 0, 1, Cone); At(z.X - nx * 6.4 - z.Tx * 55, z.Y - ny * 6.4 - z.Ty * 55, z.Tx, z.Ty, m => m.Rod(0, 0.05, 0, 0, 0.05, 2.3, 0.05, 0.05, Steel));
            }
            foreach (var s in w.Data.signs) At(s.x / 10.0, s.y / 10.0, 0, 1, m => m.Rod(0, 0, 0, 0, 0, 3.2, 0.06, 0.05, Steel));
            foreach (var l in w.Data.landmarks) { if (l.n == "landmark_askari") Stone(Askari); else Stone(ClockTower); void Stone(Action<ModelMaker> make) { double x = l.x / 10.0, y = l.y / 10.0; put(x, y, s => make(new ModelMaker(s.On("concrete")) { Uv = 0.35 }.Place(x, y, 0, 1))); } }
        }
        /// <summary>The number of the block of town a point is in, and the middle of a block from its number.</summary>
        public static long Block(double x, double y, double size = MapMesh.Chunk) => ((long)Math.Floor(x / size) + 1000) * 100000 + (long)Math.Floor(y / size) + 1000;
        public static void Middle(long block, out double x, out double y, double size = MapMesh.Chunk) { x = (block / 100000 - 1000 + 0.5) * size; y = (block % 100000 - 1000 + 0.5) * size; }

        /// <summary>One flat card with a picture of leaves. The light treats it as part of a round crown.</summary>
        static void Card(MeshLists m, double[] c, double[] mid, double[] a, double[] b, double u0, double u1, double v0, double v1, uint col, double droop = 0)
        {
            int o = m.Count; for (int i = 0; i < 4; i++)
            {
                double s = i == 0 || i == 3 ? -1 : 1, t = i < 2 ? -1 : 1, x = c[0] + a[0] * s + b[0] * t, y = c[1] + a[1] * s + b[1] * t, z = c[2] + a[2] * s + b[2] * t; m.Vert(x, y, z, s < 0 ? u0 : u1, t < 0 ? v0 : v1, col);
                double nx = x - mid[0], ny = y - mid[1], nz = (z - mid[2]) * 1.3 + 0.8, l = Math.Sqrt(nx * nx + ny * ny + nz * nz); m.Nrm.Add((float)(nx / l)); m.Nrm.Add((float)(-ny / l)); m.Nrm.Add((float)(-nz / l));
            }
            m.Quad(o, o + 1, o + 2, o + 3);
        }
        static double Rnd(int s) { double v = Math.Abs((s * 7919L % 10007) * 0.009993); return v - Math.Floor(v); }
        static void Mango(SurfaceSet set, double x, double y, double r, int i)
        {
            double h = 2.4 + i % 5 * 0.25, R = r * 1.25; var m = new ModelMaker(set.On("bark")) { Uv = 0.7 }.Place(x, y, 1, 0); m.Rod(0, 0, 0, 0.1, 0, h, 0.3, 0.2, 0xFFFFFFFF, 8); var leaf = set.On("leaves"); var mid = new[] { x, y, h + R * 0.35 }; uint g = i % 3 == 0 ? 0xD8E8C8FFu : i % 3 == 1 ? 0xF4F8DCFFu : 0xC4DAB8FFu;
            for (int k = 0; k < 4; k++) { double a = k * 1.57 + i; m.Rod(0.1, 0, h - 0.3, Math.Cos(a) * R * 0.55, Math.Sin(a) * R * 0.55, h + R * 0.45, 0.13, 0.05, 0xFFFFFFFF, 5); }
            int n = 44; for (int k = 0; k < n; k++)
            {   // spread evenly over a squashed ball, a little inside its surface
                double t = (k + 0.5) / n, cz = 1 - 1.72 * t, sz = Math.Sqrt(Math.Max(0, 1 - cz * cz)), a = k * 2.39996 + i, q = 0.62 + 0.3 * Rnd(i * 53 + k), dx = Math.Cos(a) * sz, dy = Math.Sin(a) * sz; var c = new[] { x + dx * R * q, y + dy * R * q, h + R * 0.42 + cz * R * 0.62 * q };
                double sp = a + Rnd(k + i) * 3, S = R * (0.4 + 0.14 * Rnd(k * 7 + i)), tilt = Rnd(k * 3 + i) - 0.5; double[] A = { Math.Cos(sp) * S, Math.Sin(sp) * S, tilt * S * 0.8 }, B = { -Math.Sin(sp) * S * tilt, Math.Cos(sp) * S * tilt, S * 1.05 };
                if (k % 3 == 0) { B[0] = -Math.Sin(sp) * S; B[1] = Math.Cos(sp) * S; B[2] = S * 0.3; } Card(leaf, c, mid, A, B, 0.02, 0.48, 0.15, 0.85, ModelMaker.Shade(g, 0.72 + 0.28 * (cz + 1) / 2));
            }
        }
        static void Palm(SurfaceSet set, double x, double y, double r, int i)
        {
            double h = 6 + i % 7 * 0.6, bend = 0.6 + i % 3 * 0.35, L = Math.Max(2.6, r * 1.25), a0 = i * 1.7, bx = Math.Cos(a0) * bend, by = Math.Sin(a0) * bend; var m = new ModelMaker(set.On("bark")) { Uv = 0.8 }.Place(x, y, 1, 0); double[] pz = { 0, h * 0.35, h * 0.7, h }, pb = { 0, 0.18, 0.55, 1 }, pr = { 0.27, 0.19, 0.16, 0.14 };
            for (int k = 0; k < 3; k++) m.Rod(by * pb[k], bx * pb[k], pz[k], by * pb[k + 1], bx * pb[k + 1], pz[k + 1], pr[k], pr[k + 1], 0xE9E2D6FF, 8); double cx = x + bx, cy = y + by; var leaf = set.On("leaves");
            for (int k = 0; k < 13; k++)
            {
                double a = k * 2.39996 + i, up = 0.75 - 1.25 * k / 13, c = Math.Cos(a), s = Math.Sin(a), wide = L * 0.2; double[] d = new double[5], z = new double[5]; double slope = up; for (int q = 1; q < 5; q++) { double l = L / 4; d[q] = d[q - 1] + l * Math.Cos(slope); z[q] = z[q - 1] + l * Math.Sin(slope); slope -= 0.42; }
                for (int side = -1; side <= 1; side += 2)
                {   // each half of the leaf hangs down a little from its spine
                    int o = leaf.Count; for (int q = 0; q < 5; q++) for (int e = 0; e < 2; e++) { double w = e * wide * side; leaf.Vert(cx + c * d[q] - s * w, cy + s * d[q] + c * w, h + z[q] - e * wide * 0.45, 0.75 + e * side * 0.225, 0.02 + q * 0.225, 0xECF2D8FF); double nx = c * 0.35 - s * side * 0.3, ny = s * 0.35 + c * side * 0.3; leaf.Nrm.Add((float)nx); leaf.Nrm.Add((float)-ny); leaf.Nrm.Add(-0.88f); }
                    for (int q = 0; q < 4; q++) leaf.Quad(o + 2 * q, o + 2 * q + 2, o + 2 * q + 3, o + 2 * q + 1);
                }
            }
            var nut = new ModelMaker(set.On("paint")).Place(cx, cy, 1, 0); for (int k = 0; k < 5; k++) nut.Ball(Math.Cos(k * 1.26) * 0.24, Math.Sin(k * 1.26) * 0.24, h - 0.2, 0.15, 0.15, 0.18, 0x5F6B2AA0, 7, 5);
        }
        static void Stall(ModelMaker m, double r, uint col, int i)
        {
            m.Rod(0, 0, 0, 0, 0, 2.5, 0.04, 0.04, Steel, 5); int n = 8, o = m.Mesh.Count;
            for (int k = 0; k < n; k++) { double a = k * Math.PI * 2 / n, b = (k + 1) * Math.PI * 2 / n; uint c = ModelMaker.Shade(k % 2 == 0 ? col : White, 1 - 0.14 * (Math.Cos(a) + 1) / 2); int t = m.V(0, 0, 2.75, c), p = m.V(Math.Cos(a) * r, Math.Sin(a) * r, 2.15, c), q = m.V(Math.Cos(b) * r, Math.Sin(b) * r, 2.15, c); m.Mesh.Tri.Add(t); m.Mesh.Tri.Add(p); m.Mesh.Tri.Add(q); }
            m.Box(0.15, 0.75, 0.6, 0, 0.75, 0x9A6B3FFF); for (int k = 0; k < 5; k++) m.Ball(-0.42 + k * 0.21, 0.45, 0.84, 0.11, 0.13, 0.11, k % 2 == 0 ? 0xF39A2BFFu : i % 2 == 0 ? 0x5DAF3EFFu : 0xD9382CFFu, 5, 4);
            m.Person(-0.1, -0.35, 0, Shirts[i % 7], 0x3A3F5CFF, Skin); m.Person(0.6, 1.3, 0, Shirts[(i + 3) % 7], Shirts[(i * 5 + 1) % 7], Skin, false, i % 3 == 0 ? White : (uint?)null);
        }
        static void Boat(ModelMaker m, double r)
        {
            double l = r * 1.2; var b = m.Box(-l * 0.8, l * 0.75, l * 0.22, 0, 0.75, White, -l * 0.9, l, l * 0.3); b.Both(0, 1, 0.6, 0.85, 0x1B86C9FF).Paint('T', 0.12, 0.88, 0.06, 0.9, 0x9A6B3FFF); m.Rod(0, l * 0.15, 0.7, 0, l * 0.15, l * 1.1 + 1, 0.07, 0.05, 0x6E4E36FF);
            int o = m.V(0, l * 0.75, 0.9, 0xF3E7CBFF); m.V(0.05, -l * 0.6, l * 1.15 + 1, 0xFFF8E6FF); m.V(l * 0.12, -l * 0.75, 1.1, 0xE7D9B8FF); m.Mesh.Tri.Add(o); m.Mesh.Tri.Add(o + 1); m.Mesh.Tri.Add(o + 2);
        }
        static void Officer(ModelMaker m) { m.Person(0, 0, 0, White, White, Skin, false, White); m.Rod(0.22, 0, 1.3, 0.62, 0.3, 1.62, 0.07, 0.05, White); m.Ball(0.64, 0.32, 1.68, 0.08, 0.08, 0.09, Skin, 6, 4); m.Rod(-0.22, 0, 1.3, -0.3, 0.05, 0.85, 0.07, 0.05, White); m.Rod(0, 0, 0.8, 0, 0, 0.88, 0.215, 0.215, Dark, 8); }
        static void Cone(ModelMaker m) { m.Box(-0.22, 0.22, 0.22, 0, 0.05, Dark); m.Rod(0, 0, 0.05, 0, 0, 0.32, 0.17, 0.115, 0xF0641EFF, 8); m.Rod(0, 0, 0.32, 0, 0, 0.5, 0.115, 0.075, White, 8); m.Rod(0, 0, 0.5, 0, 0, 0.72, 0.075, 0.03, 0xF0641EFF, 8, true); }
        static void ClockTower(ModelMaker m)
        {
            m.Rod(0, 0, 0, 0, 0, 0.5, 3.4, 3.2, 0xCFC4B0FF, 16, true); m.Box(-1.5, 1.5, 1.5, 0.5, 2, 0xE9E2D2FF); var t = m.Box(-1.05, 1.05, 1.05, 2, 9, White, -0.9, 0.9, 0.9); foreach (char s in "FBLR") t.Paint(s, 0.3, 0.7, 0.05, 0.62, 0xC9BFAAFF);
            var c = m.Box(-1.3, 1.3, 1.3, 9, 11.4, White); foreach (char s in "FBLR") c.Paint(s, 0.12, 0.88, 0.1, 0.9, Dark).Paint(s, 0.17, 0.83, 0.15, 0.85, 0xFFFBEFFF, 0.03).Paint(s, 0.48, 0.52, 0.48, 0.78, Dark, 0.045).Paint(s, 0.48, 0.7, 0.47, 0.52, Dark, 0.045); m.Box(-1.5, 1.5, 1.5, 11.4, 11.7, 0xC9BFAAFF); m.Box(-1.3, 1.3, 1.3, 11.7, 13, 0xB5482FFF, -0.1, 0.1, 0.1);
        }
        static void Askari(ModelMaker m)
        {
            const uint bronze = 0x4F5B49FF; m.Rod(0, 0, 0, 0, 0, 0.4, 3.2, 3.0, 0xCFC4B0FF, 16, true); m.Box(-1.2, 1.2, 1.2, 0.4, 1, 0xDAD0BCFF); var p = m.Box(-0.85, 0.85, 0.85, 1, 3.4, 0xE9E2D2FF); foreach (char s in "FBLR") p.Paint(s, 0.15, 0.85, 0.2, 0.75, 0x6B6A55FF); m.Box(-1, 1, 1, 3.4, 3.65, 0xDAD0BCFF);
            foreach (int s in new[] { -1, 1 }) m.Rod(s * 0.24, s * 0.35, 3.65, s * 0.18, 0, 5, 0.17, 0.2, bronze); m.Rod(0, 0, 4.9, 0, 0.22, 6.1, 0.36, 0.42, bronze, 8, true); m.Ball(0, 0.38, 6.5, 0.27, 0.3, 0.33, bronze); m.Rod(0, 0.38, 6.66, 0, 0.38, 6.74, 0.48, 0.42, bronze, 10, true);
            m.Rod(0.3, -0.7, 5.0, 0.12, 1.9, 5.9, 0.07, 0.04, bronze); m.Rod(0.4, 0.2, 5.95, 0.24, 0.1, 5.3, 0.13, 0.1, bronze); m.Rod(-0.4, 0.2, 5.95, 0.12, 1.0, 5.6, 0.13, 0.09, bronze);
        }
        /// <summary>The arch you drive under at the end.</summary>
        public static MeshLists Finish(double half)
        {
            var m = new ModelMaker().Local(); foreach (int s in new[] { -1, 1 }) { m.Box(-0.3, 0.3, 0.3, 0, 6.6, Red, x: s * (half + 0.6)); m.Box(-0.5, 0.5, 0.5, 0, 0.6, Dark, x: s * (half + 0.6)); }
            var b = m.Box(-0.25, 0.25, half + 0.9, 5, 7.2, 0x14182BFF); int n = 18; for (int i = 0; i < n; i++) for (int j = 0; j < 2; j++) { uint c = (i + j) % 2 == 0 ? White : Dark; b.Paint('B', i / (double)n, (i + 1) / (double)n, j * 0.09, j * 0.09 + 0.09, c); }
            return m.Mesh;
        }
    }
}
