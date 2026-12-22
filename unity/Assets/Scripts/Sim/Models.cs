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

        public int V(double x, double y, double z, uint col)
        {
            if (local) return Mesh.Vert(x, -y, z, 0.5, 0.5, col);
            return Mesh.Vert(ox + ux * y - uy * x, oy + uy * y + ux * x, oz + z, 0.5, 0.5, col);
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
                double light = side == 'T' ? 1.06 : side == 'B' ? 0.94 : side == 'F' ? 0.9 : side == 'L' ? 0.84 : 0.76; uint top = Shade(col, light), low = side == 'T' ? top : Shade(col, light * 0.86);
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
                double t = k * Math.PI * 2 / n, c = Math.Cos(t), s = Math.Sin(t), nx = ax * c + bx * s, ny = ay * c + by * s, nz = az * c + bz * s; uint q = Shade(col, 0.86 + 0.18 * nz - 0.08 * nx);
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
        public ModelMaker Wheel(double x, double y, double r, double w)
        {
            Rod(x - w, y, r, x + w, y, r, r, r, 0x24242CFF, 12, true, 0x1B1B22FF); foreach (int s in new[] { -1, 1 }) Rod(x + s * w, y, r, x + s * (w + 0.02), y, r, r * 0.55, r * 0.5, 0xB9C0C6FF, 10, true, 0xC9CFD4FF); return this;
        }
        /// <summary>A squashed ball; lit from above.</summary>
        public ModelMaker Ball(double x, double y, double z, double rx, double ry, double rz, uint col, int seg = 8, int rings = 5, double rough = 0, int seed = 0)
        {
            int o = Mesh.Count;
            for (int i = 0; i <= rings; i++) for (int k = 0; k <= seg; k++)
            {
                double p = Math.PI * i / rings, t = 2 * Math.PI * k / seg, nz = Math.Cos(p), s = Math.Sin(p), nx = Math.Cos(t) * s, ny = Math.Sin(t) * s, b = 1 + rough * Math.Sin((k % seg) * 2.3 + i * 1.9 + seed);
                V(x + nx * rx * b, y + ny * ry * b, z + nz * rz * b, Shade(col, 0.8 + 0.26 * nz - 0.07 * nx + rough * 0.5 * Math.Sin((k % seg) * 3.1 + i * 2.7 + seed)));
            }
            for (int i = 0; i < rings; i++) for (int k = 0; k < seg; k++) { int a = o + i * (seg + 1) + k; Mesh.Quad(a, a + 1, a + seg + 2, a + seg + 1); }
            return this;
        }
        public void Person(double x, double y, double z, uint shirt, uint legs, uint skin, bool sitting = false, uint? hat = null)
        {
            if (sitting) { foreach (int s in new[] { -1, 1 }) { Rod(x + s * 0.17, y, z + 0.08, x + s * 0.24, y + 0.42, z + 0.05, 0.1, 0.08, legs); Rod(x + s * 0.24, y + 0.42, z + 0.05, x + s * 0.24, y + 0.3, z - 0.4, 0.08, 0.06, legs); } }
            else { foreach (int s in new[] { -1, 1 }) Rod(x + s * 0.1, y + s * 0.06, z, x + s * 0.09, y, z + 0.82, 0.07, 0.1, legs); z += 0.78; }
            Rod(x, y, z, x, y + (sitting ? 0.08 : 0), z + 0.58, 0.2, 0.23, shirt, 8, true); Ball(x, y + (sitting ? 0.12 : 0), z + 0.78, 0.15, 0.16, 0.18, skin, 7, 5);
            if (hat.HasValue) Ball(x, y + (sitting ? 0.1 : -0.01), z + 0.84, 0.19, 0.2, 0.17, hat.Value, 7, 4);
        }
    }

    public static class Models
    {
        const uint Glass = 0x23384AFF, Red = 0xE8452CFF, Sun = 0xFFC52EFF, White = 0xF6F3EAFF, Dark = 0x23232BFF, Lamp = 0xFFF3C4FF, Tail = 0xD8261CFF, Steel = 0xA9B0B7FF, Skin = 0x6B4430FF;
        static readonly uint[] Shirts = { 0xE8452CFF, 0x2A8FD1FF, 0xFFC52EFF, 0xF6F3EAFF, 0x1F9D6BFF, 0x8E4BA8FF, 0xF08A3CFF };

        /// <summary>Builds a vehicle by its sprite name, e.g. "daladala" or "traffic_taxi".</summary>
        public static MeshLists Vehicle(string name)
        {
            var m = new ModelMaker().Local();
            switch (name)
            {
                case "daladala": Minibus(m, White, Red); break;
                case "traffic_daladala": Minibus(m, White, 0x1B86C9FF); break;
                case "boda": Boda(m, Red, Sun, 0xF08A3CFF, false); break;
                case "traffic_boda": Boda(m, 0x2A4C8FFF, White, 0x2A8FD1FF, true); break;
                case "bajaji": Bajaji(m, Sun, 0x1F8F5FFF); break;
                case "traffic_bajaji": Bajaji(m, 0x2467A8FF, 0x1C2F4AFF); break;
                case "traffic_truck": Truck(m); break;
                case "traffic_brt": Brt(m); break;
                case "traffic_taxi": Car(m, White, 0x1F9D6BFF, true, false); break;
                case "traffic_car_silver": Car(m, 0xBFC8CEFF, 0, false, false); break;
                case "traffic_car_red": Car(m, 0xC93A2EFF, 0, false, false); break;
                case "traffic_car_blue": Car(m, 0x2F62ADFF, 0, false, false); break;
                case "police_car": Car(m, White, 0x1C3F86FF, false, true); break;
                default: Car(m, 0xF2F0EAFF, 0, false, false); break;
            }
            return m.Mesh;
        }

        static void Car(ModelMaker m, uint col, uint stripe, bool taxi, bool police)
        {
            foreach (int s in new[] { -1, 1 }) { m.Wheel(s * 0.78, 1.3, 0.32, 0.11); m.Wheel(s * 0.78, -1.3, 0.32, 0.11); }
            var b = m.Box(-2.1, 2.1, 0.88, 0.24, 0.84, col, -2.02, 1.95, 0.82); b.Paint('B', 0, 1, 0, 0.3, Dark).Paint('F', 0, 1, 0, 0.32, Dark).Paint('B', 0.04, 0.24, 0.55, 0.9, Tail).Paint('B', 0.76, 0.96, 0.55, 0.9, Tail).Paint('B', 0.36, 0.64, 0.45, 0.72, 0xF2D45CFF).Paint('F', 0.05, 0.26, 0.5, 0.85, Lamp).Paint('F', 0.74, 0.95, 0.5, 0.85, Lamp).Paint('F', 0.32, 0.68, 0.4, 0.75, Dark).Both(0, 1, 0, 0.14, Dark);
            if (stripe != 0) b.Both(0.02, 0.98, 0.5, 0.78, stripe).Paint('B', 0.26, 0.74, 0.8, 0.95, stripe);
            var c = m.Box(-1.62, 0.98, 0.8, 0.84, 1.42, col, -1.12, 0.32, 0.64); c.Windows(2, 0.06, 0.94, 0.1, 0.86, Glass, 0.08).Paint('B', 0.08, 0.92, 0.12, 0.88, Glass).Paint('F', 0.06, 0.94, 0.08, 0.92, Glass);
            if (taxi) m.Box(-0.45, -0.15, 0.3, 1.42, 1.6, Sun); if (police) { m.Box(-0.5, -0.2, 0.3, 1.42, 1.58, 0x2A6FD1FF, x: -0.3); m.Box(-0.5, -0.2, 0.3, 1.42, 1.58, Red, x: 0.3); }
        }

        static void Minibus(ModelMaker m, uint col, uint band)
        {
            foreach (int s in new[] { -1, 1 }) { m.Wheel(s * 0.94, 2.0, 0.4, 0.13); m.Wheel(s * 0.94, -1.95, 0.4, 0.13); }
            var b = m.Box(-3.05, 3.05, 1.08, 0.34, 1.32, band, -3.05, 3.0, 1.08); b.Both(0, 1, 0.72, 0.86, Sun).Paint('B', 0, 1, 0.72, 0.86, Sun).Paint('B', 0, 1, 0, 0.17, Dark).Paint('F', 0, 1, 0, 0.2, Dark).Both(0, 1, 0, 0.1, Dark);
            b.Paint('B', 0.03, 0.13, 0.24, 0.66, Tail).Paint('B', 0.87, 0.97, 0.24, 0.66, Tail).Paint('B', 0.36, 0.64, 0.24, 0.46, 0xF2D45CFF).Paint('F', 0.06, 0.24, 0.35, 0.62, Lamp).Paint('F', 0.76, 0.94, 0.35, 0.62, Lamp).Paint('F', 0.32, 0.68, 0.3, 0.6, Dark);
            var t = m.Box(-3.05, 3.0, 1.08, 1.32, 2.32, col, -2.95, 2.3, 0.96); t.Windows(5, 0.03, 0.97, 0.1, 0.74, Glass).Paint('B', 0.09, 0.91, 0.12, 0.66, Glass).Paint('F', 0.06, 0.94, 0.06, 0.8, Glass).Paint('B', 0.09, 0.91, 0.72, 0.96, Dark).Paint('F', 0.14, 0.86, 0.84, 0.98, Dark);
            // the luggage every daladala seems to carry
            foreach (int s in new[] { -1, 1 }) { m.Rod(s * 0.84, -2.6, 2.52, s * 0.84, 1.5, 2.52, 0.03, 0.03, Steel, 4); for (int i = 0; i < 4; i++) m.Rod(s * 0.84, -2.6 + i * 1.36, 2.3, s * 0.84, -2.6 + i * 1.36, 2.52, 0.03, 0.03, Steel, 4); }
            m.Box(-2.4, -1.5, 0.36, 2.34, 2.76, 0x2A6FD1FF, x: -0.36); m.Box(-2.3, -1.6, 0.28, 2.34, 2.64, 0xD9A24EFF, x: 0.42); m.Ball(-0.3, -0.7, 2.56, 0.42, 0.5, 0.26, 0xE9DDC2FF, 8, 5); m.Box(-1.1, 0.1, 0.24, 2.34, 2.6, 0x8A4B2EFF, x: 0.4);
            foreach (int s in new[] { -1, 1 }) m.Box(2.55, 2.65, 0.1, 1.5, 1.8, Dark, x: s * 1.24);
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
            m.Wheel(0, 1.12, 0.27, 0.07); foreach (int s in new[] { -1, 1 }) m.Wheel(s * 0.58, -0.86, 0.27, 0.08);
            var b = m.Box(-1.42, 0.62, 0.7, 0.24, 0.84, col, -1.38, 0.56, 0.7); b.Both(0, 1, 0, 0.16, Dark).Paint('B', 0, 1, 0, 0.18, Dark).Paint('B', 0.05, 0.19, 0.42, 0.78, Tail).Paint('B', 0.81, 0.95, 0.42, 0.78, Tail).Paint('B', 0.36, 0.64, 0.3, 0.52, 0xF2D45CFF).Both(0.52, 0.9, 0.2, 1, 0x2B2B33FF);
            var n = m.Box(0.6, 1.42, 0.52, 0.34, 1.02, col, 0.6, 1.02, 0.5); n.Paint('F', 0.36, 0.64, 0.46, 0.78, Lamp);
            var g = m.Box(0.72, 1.0, 0.5, 1.02, 1.62, Glass, 0.5, 0.62, 0.52); foreach (int s in new[] { -1, 1 }) { m.Rod(s * 0.52, 0.98, 1.0, s * 0.54, 0.6, 1.64, 0.035, 0.035, Dark, 5); m.Rod(s * 0.66, -0.35, 0.84, s * 0.64, -0.35, 1.64, 0.03, 0.03, Dark, 5); }
            var c = m.Box(-1.36, -0.5, 0.7, 0.84, 1.62, roof, -1.22, -0.5, 0.64); c.Paint('B', 0.2, 0.8, 0.38, 0.82, Glass); m.Box(-1.24, 0.72, 0.68, 1.62, 1.76, roof, -1.1, 0.62, 0.56); m.Person(0, 0.12, 0.72, White, 0x3B3B46FF, Skin, true);
        }

        static void Truck(ModelMaker m)
        {
            foreach (int s in new[] { -1, 1 }) foreach (double y in new[] { 2.9, -1.7, -2.9 }) m.Wheel(s * 0.98, y, 0.48, 0.17);
            var cab = m.Box(2.35, 4.15, 1.12, 0.5, 2.5, 0xF08A2CFF, 2.35, 3.85, 1.06); cab.Paint('F', 0.08, 0.92, 0.5, 0.88, Glass).Both(0.25, 0.85, 0.52, 0.86, Glass).Paint('F', 0.06, 0.2, 0.12, 0.28, Lamp).Paint('F', 0.8, 0.94, 0.12, 0.28, Lamp).Paint('F', 0.24, 0.76, 0.1, 0.36, Dark);
            var bed = m.Box(-4.15, 2.2, 1.15, 0.8, 1.9, 0x3A6EA5FF); bed.Both(0, 1, 0.42, 0.54, White).Paint('B', 0, 1, 0.42, 0.54, White).Paint('B', 0.04, 0.16, 0.1, 0.32, Tail).Paint('B', 0.84, 0.96, 0.1, 0.32, Tail).Paint('B', 0.38, 0.62, 0.1, 0.3, 0xF2D45CFF);
            for (int i = 0; i < 4; i++) m.Ball(i % 2 * 0.3 - 0.15, -3.3 + i * 1.5, 1.95, 1.0, 0.95, 0.6, i % 2 == 0 ? 0xD8B878FFu : 0xC9A664FFu, 8, 5, 0.05, i);
        }

        static void Brt(ModelMaker m)
        {
            foreach (int s in new[] { -1, 1 }) foreach (double y in new[] { 4.0, -1.6, -4.2 }) m.Wheel(s * 1.0, y, 0.48, 0.16);
            var b = m.Box(-6, 6, 1.2, 0.36, 3.05, 0x1E7FC2FF, -5.95, 5.8, 1.16); b.Windows(8, 0.02, 0.98, 0.42, 0.82, Glass, 0.08).Both(0, 1, 0.24, 0.34, White).Paint('B', 0.1, 0.9, 0.5, 0.84, Glass).Paint('F', 0.05, 0.95, 0.3, 0.84, Glass).Paint('B', 0.04, 0.14, 0.12, 0.32, Tail).Paint('B', 0.86, 0.96, 0.12, 0.32, Tail).Paint('F', 0.06, 0.2, 0.1, 0.2, Lamp).Paint('F', 0.8, 0.94, 0.1, 0.2, Lamp); m.Box(-4, -1.5, 0.8, 3.05, 3.3, 0xD9DEE2FF); m.Box(1, 3.2, 0.8, 3.05, 3.3, 0xD9DEE2FF);
        }
        static void Paintless(this ModelMaker m, double y0, double y1, double w, double z0, double z1, uint c) => m.Box(y0, y1, w, z0, z1, c);

        // ---- things that stand still: a list of what to build for each block of town, so only the blocks near you are made ----
        public static Dictionary<long, List<Action<MeshLists>>> Street(World w)
        {
            var o = new Dictionary<long, List<Action<MeshLists>>>();
            void At(double x, double y, double hx, double hy, Action<ModelMaker> make) { long k = Block(x, y); if (!o.TryGetValue(k, out var l)) o[k] = l = new List<Action<MeshLists>>(); l.Add(m => make(new ModelMaker(m).Place(x, y, hx, hy))); }
            var t = w.Data.trees;
            for (int j = 0; j + 3 < t.Length; j += 4)
            {
                double r = t[j + 2] / 10.0, a = j * 37 % 628 / 100.0; int kind = t[j + 3], i = j / 4;
                At(t[j] / 10.0, t[j + 1] / 10.0, Math.Cos(a), Math.Sin(a), m => { if (kind == 0) Mango(m, r, i); else if (kind == 1) Palm(m, r, i); else if (kind == 4) Boat(m, r); else Stall(m, r, kind == 2 ? Red : 0x1B86C9FFu, i); });
            }
            foreach (var z in w.Police)
            {
                double nx = -z.Ty, ny = z.Tx; At(z.X - nx * 5.2, z.Y - ny * 5.2, -z.Tx, -z.Ty, Officer); At(z.X - nx * 5.6 - z.Tx * 3, z.Y - ny * 5.6 - z.Ty * 3, -z.Tx, -z.Ty, Officer);
                At(z.X - nx * 6.6 + z.Tx * 5, z.Y - ny * 6.6 + z.Ty * 5, z.Tx, z.Ty, m => Car(m, White, 0x1C3F86FF, false, true));
                for (int i = 0; i < 4; i++) At(z.X - nx * 4.4 + z.Tx * (i * 3 - 4), z.Y - ny * 4.4 + z.Ty * (i * 3 - 4), 0, 1, Cone); At(z.X - nx * 6.4 - z.Tx * 55, z.Y - ny * 6.4 - z.Ty * 55, z.Tx, z.Ty, m => m.Rod(0, 0.05, 0, 0, 0.05, 2.3, 0.05, 0.05, Steel));
            }
            foreach (var s in w.Data.signs) At(s.x / 10.0, s.y / 10.0, 0, 1, m => m.Rod(0, 0, 0, 0, 0, 3.2, 0.06, 0.05, Steel));
            foreach (var l in w.Data.landmarks) { if (l.n == "landmark_askari") At(l.x / 10.0, l.y / 10.0, 0, 1, Askari); else At(l.x / 10.0, l.y / 10.0, 0, 1, ClockTower); }
            return o;
        }
        /// <summary>The number of the block of town a point is in, and the middle of a block from its number.</summary>
        public static long Block(double x, double y) => ((long)Math.Floor(x / MapMesh.Chunk) + 1000) * 100000 + (long)Math.Floor(y / MapMesh.Chunk) + 1000;
        public static void Middle(long block, out double x, out double y) { x = (block / 100000 - 1000 + 0.5) * MapMesh.Chunk; y = (block % 100000 - 1000 + 0.5) * MapMesh.Chunk; }

        static void Mango(ModelMaker m, double r, int i)
        {
            double h = 2.2 + i % 5 * 0.25; uint g = i % 3 == 0 ? 0x3F8F3AFFu : i % 3 == 1 ? 0x4C9C3BFFu : 0x37803FFFu; m.Rod(0, 0, 0, 0, 0, h + 0.6, 0.28, 0.18, 0x6E4E36FF);
            m.Ball(0, 0, h + r * 0.55, r * 0.95, r * 0.95, r * 0.68, g, 8, 4, 0.07, i); m.Ball(r * 0.5, r * 0.25, h + r * 0.25, r * 0.6, r * 0.6, r * 0.44, ModelMaker.Shade(g, 0.92), 6, 3, 0.07, i + 1); m.Ball(-r * 0.45, -r * 0.35, h + r * 0.3, r * 0.6, r * 0.6, r * 0.46, ModelMaker.Shade(g, 1.08), 6, 3, 0.07, i + 2);
        }
        static void Palm(ModelMaker m, double r, int i)
        {
            double h = 5.5 + i % 7 * 0.5, bend = 0.5 + i % 3 * 0.3; m.Rod(0, 0, 0, 0, bend * 0.35, h * 0.55, 0.24, 0.17, 0x8A6B4AFF); m.Rod(0, bend * 0.35, h * 0.55, 0, bend, h, 0.17, 0.13, 0x94744FFF); double L = r * 1.05;
            for (int k = 0; k < 8; k++)
            {
                double a = k * 0.785 + i, c = Math.Cos(a), s = Math.Sin(a), w = 0.42; double[] d = { 0.05, L * 0.4, L * 0.75, L }, z = { h, h + 0.55, h + 0.15, h - 1.0 }; double[] hw = { 0.1, w, w * 0.8, 0.04 }; int o = m.Mesh.Count;
                for (int q = 0; q < 4; q++) for (int e = -1; e <= 1; e++) m.V(c * d[q] - s * hw[q] * e, bend + s * d[q] + c * hw[q] * e, z[q] - Math.Abs(e) * 0.16, ModelMaker.Shade(k % 2 == 0 ? 0x4FA045FFu : 0x3F8C40FFu, (e == 0 ? 1.12 : 0.86) - q * 0.04));
                for (int q = 0; q < 3; q++) { m.Mesh.Quad(o + q * 3, o + q * 3 + 3, o + q * 3 + 4, o + q * 3 + 1); m.Mesh.Quad(o + q * 3 + 1, o + q * 3 + 4, o + q * 3 + 5, o + q * 3 + 2); }
            }
            for (int k = 0; k < 3; k++) m.Ball(Math.Cos(k * 2.1) * 0.22, bend + Math.Sin(k * 2.1) * 0.22, h - 0.12, 0.16, 0.16, 0.18, 0x7F9A3CFF, 4, 3);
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
