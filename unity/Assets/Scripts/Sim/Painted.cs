using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>
    /// The painted look, tried on one street first: the first 250 metres of the race that starts at Kariakoo. Buildings there have shapes of their own (rounded corners, galleries, floors that step back, towers on a base) and calm hand-painted surfaces.
    /// Picture only. Every wall stays inside the plan of its building and nothing below 3 m stands out more than before, so the race and the score server never notice it. To try another street, change Trip and the circle; false in On brings back the old look.
    /// </summary>
    public static class Painted
    {
        public static bool On = true; const string Trip = "kariakoo-coco"; const double X = -190, Y = -2300, R = 150;
        /// <summary>Is this the town of the trial street? Its road, paving, leaves and light are painted too, all along the race, because a change halfway would show.</summary>
        public static bool Town(World w) => On && w.Routes[0].Id == Trip;
        public static bool Near(World w, double x, double y) => Town(w) && (x - X) * (x - X) + (y - Y) * (y - Y) < R * R;
        /// <summary>Is this one of the houses, flats, shops and offices of the trial street? Halls, containers, mosques and churches keep their look.</summary>
        public static bool Has(World w, Building b) => (b.Style <= 4 || b.Style == 9) && Near(w, b.X, b.Y);
        /// <summary>High enough for upper floors. The low ones keep their sloping roofs and porches.</summary>
        public static bool Tall(Building b) => b.Style < 4 && b.H >= 6.3;

        const double Ground = TownMesh.Ground; const uint White = 0xFFFFFFFF, Trim = 0xF3EADCFF, Maroon = 0x7A5254FF, Pale = 0xDCE3DEFF;
        /// <summary>Paints of Dar's walls: salmon, peach, cream, coral, off-white, mint, powder blue, sand, rose.</summary>
        static readonly uint[] Walls = { 0xEFA68EFF, 0xF4C79EFF, 0xF6DDA2FF, 0xE08F78FF, 0xF1E5D0FF, 0xBAD8C8FF, 0xB0CCDEFF, 0xDDB38AFF, 0xEBBDB2FF };
        static double Rnd(int s) => TownMesh.Rnd(s); static int Pick(int s, int n) => (int)(Rnd(s) * n) % n;
        /// <summary>The same colour on "paint", where the last part says how rough it is.</summary>
        static uint Matt(uint c) => c & 0xFFFFFF00 | 0xD8;
        static uint Mix(uint a, uint b, double t) { uint P(int s) => (uint)((a >> s & 255) * (1 - t) + (b >> s & 255) * t); return P(24) << 24 | P(16) << 16 | P(8) << 8 | 255; }
        static uint Wall(int seed) => Walls[Pick(seed + 5000, Walls.Length)];

        // ---- the plan of a building ----
        enum Kind { Plain, Curved, Gallery, Stepped, Tower }
        /// <summary>What shape a building gets, from its size and its number.</summary>
        static Kind Of(World w, Building b, int seed)
        {
            double small = Math.Min(b.W, b.D); if (b.Behind) return Kind.Plain; if (b.Style == 3 && b.H > 17) return small > 2.4 ? Kind.Tower : Kind.Curved;
            foreach (var n in w.Data.named) { double dx = n.x / 10.0 - b.X, dy = n.y / 10.0 - b.Y; if (Math.Abs(dx * b.Ux + dy * b.Uy) < b.W + 1.5 && Math.Abs(-dx * b.Uy + dy * b.Ux) < b.D + 1.5) return Kind.Plain; } // its name is written on the flat wall
            int k = Pick(seed * 3 + 11, 4); if (k == 1 && small > 2.6) return Kind.Gallery; if (k == 2 && small > 2.6 && b.H > 9) return Kind.Stepped; return k == 3 ? Kind.Plain : Kind.Curved;
        }
        const double Deep = 1.15; // how far the wall behind a gallery stands back
        static double Bend(Building b) => Math.Min(2.6, Math.Min(b.W, b.D) * 0.62);
        static double Top(Building b) => (b.H - Ground) / Floors(b); static int Floors(Building b) => Math.Max(1, (int)Math.Round((b.H - Ground) / TownMesh.Floor));
        /// <summary>The largest plain box inside a building, for what hides behind it (Skyline.cs): half its length and width, and its height.</summary>
        public static void Solid(World w, Building b, int seed, out double hw, out double hd, out double high)
        {
            hw = b.W; hd = b.D; high = b.H; if (!Has(w, b) || !Tall(b)) return; double less = 0.1;
            switch (Of(w, b, seed)) { case Kind.Curved: less = Bend(b) * 0.3; break; case Kind.Gallery: less = Deep; break; case Kind.Stepped: high -= Top(b); break; case Kind.Tower: less = 0.6 + Math.Min(b.W, b.D) * 0.12; high -= Top(b); break; } hw = Math.Max(0.1, hw - less); hd = Math.Max(0.1, hd - less);
        }

        /// <summary>A plan drawn round the middle of a building, as points a (along it) and c (across it), and what is built on it.</summary>
        class Plan
        {
            public double[] A, C; /// <summary>For each stretch from one point to the next: 0 straight, 1 part of a round corner.</summary>
            public int[] Part; public int N => A.Length;
            /// <summary>A rectangle with its corners rounded by r, one number each. 0 is a sharp corner.</summary>
            public static Plan Box(double w, double d, double[] r)
            {
                var a = new List<double>(); var c = new List<double>(); var part = new List<int>(); double[] nx = { 0, 1, 0, -1 }, ny = { -1, 0, 1, 0 };
                for (int k = 0; k < 4; k++)
                {
                    double x = k == 0 || k == 3 ? -1 : 1, y = k < 2 ? -1 : 1, q = r[k]; int p = (k + 3) % 4; if (q <= 0) { a.Add(x * w); c.Add(y * d); part.Add(0); continue; } const int n = 6;
                    for (int j = 0; j <= n; j++) { double t = j * Math.PI / 2 / n, s = Math.Sin(t), e = Math.Cos(t); a.Add(x * (w - q) + q * (nx[p] * e + nx[k] * s)); c.Add(y * (d - q) + q * (ny[p] * e + ny[k] * s)); part.Add(j == n ? 0 : 1); }
                }
                return new Plan { A = a.ToArray(), C = c.ToArray(), Part = part.ToArray() };
            }
            /// <summary>The same plan, wider all round.</summary>
            public Plan Wider(double by)
            {
                var o = new Plan { A = new double[N], C = new double[N], Part = Part }; for (int i = 0; i < N; i++)
                {
                    int p = (i + N - 1) % N, n = (i + 1) % N; double ax = A[i] - A[p], ay = C[i] - C[p], bx = A[n] - A[i], by_ = C[n] - C[i], la = Math.Sqrt(ax * ax + ay * ay), lb = Math.Sqrt(bx * bx + by_ * by_); ax /= la; ay /= la; bx /= lb; by_ /= lb;
                    double k = by / (1 + ax * bx + ay * by_); o.A[i] = A[i] + (ay + by_) * k; o.C[i] = C[i] - (ax + bx) * k;
                }
                return o;
            }
        }
        /// <summary>Builds walls, ledges and windows on a plan.</summary>
        class Mason
        {
            public SurfaceSet S; public Building B;
            double Wx(double a, double c) => B.X + B.Ux * a - B.Uy * c; double Wy(double a, double c) => B.Y + B.Uy * a + B.Ux * c;
            int P(MeshLists m, double a, double c, double z, double u, double v, uint col) => m.Vert(Wx(a, c), Wy(a, c), z, u, v, col);
            /// <summary>Walls from z0 to z1. Edges are lighter, as a brush would do it. foot, head: how dark it is at the bottom and under the top, 0 to 1.</summary>
            public void Walls(Plan p, double z0, double z1, uint col, double foot = 0, double head = 0)
            {
                var m = S.On("wall2"); double run = 0; int before = -1; var rows = new List<(double Z, double Dark, double Lit)> { (z0, foot, 0.95) }; if (foot > 0 && z1 - z0 > 3) rows.Add((z0 + 1.6, 0, 0.98)); if (head > 0 && z1 - z0 > 2.5) rows.Add((z1 - 1.1, 0, 1)); rows.Add((z1, head, 1.03));
                for (int i = 0; i < p.N; i++)
                {
                    int n = (i + 1) % p.N; double l = Math.Sqrt((p.A[n] - p.A[i]) * (p.A[n] - p.A[i]) + (p.C[n] - p.C[i]) * (p.C[n] - p.C[i])), u0 = run / 8, u1 = (run + l) / 8; run += l; uint c = col; bool on = p.Part[i] == 1 && before >= 0; int o = on ? before : m.Count; // a round corner is one smooth piece
                    if (p.Part[i] == 0 && l > 1.5)
                    {   // straight: a light line down both ends, then the wall between them
                        const double line = 0.09; for (int side = 0; side < 3; side++)
                        {
                            double t0 = side == 0 ? 0 : side == 1 ? line / l : 1 - line / l, t1 = side == 0 ? line / l : side == 1 ? 1 - line / l : 1; uint paint = side == 1 ? col : Mix(col, White, 0.45); int q = m.Count; foreach (double t in new[] { t0, t1 }) foreach (var r in rows) P(m, p.A[i] + (p.A[n] - p.A[i]) * t, p.C[i] + (p.C[n] - p.C[i]) * t, r.Z, u0 + (u1 - u0) * t, r.Z / 8, ModelMaker.Shade(paint, r.Lit) & 0xFFFFFF00 | (uint)(255 * (1 - r.Dark)));
                            for (int k = 0; k + 1 < rows.Count; k++) m.Quad(q + rows.Count + k, q + k, q + k + 1, q + rows.Count + k + 1);
                        }
                        before = -1; continue;
                    }
                    if (!on) foreach (var r in rows) P(m, p.A[i], p.C[i], r.Z, u0, r.Z / 8, ModelMaker.Shade(c, r.Lit) & 0xFFFFFF00 | (uint)(255 * (1 - r.Dark)));
                    int e = m.Count; foreach (var r in rows) P(m, p.A[n], p.C[n], r.Z, u1, r.Z / 8, ModelMaker.Shade(c, r.Lit) & 0xFFFFFF00 | (uint)(255 * (1 - r.Dark)));
                    for (int k = 0; k + 1 < rows.Count; k++) m.Quad(e + k, o + k, o + k + 1, e + k + 1); before = p.Part[i] == 1 ? e : -1;
                }
            }
            /// <summary>A ledge or slab round a plan, from the wall out to "by". Its upper side is only built where you can look down on it, its lower side where you can look up.</summary>
            public void Ledge(Plan p, double by, double z0, double z1, uint col, double inside = 0.05)
            {
                var m = S.On("wall2"); Plan o = p.Wider(by), i = inside > 0 ? p.Wider(-inside) : p; uint low = ModelMaker.Shade(col, 0.78) & 0xFFFFFF00 | 0xD0; bool up = z0 > 3, down = z1 < 8;
                for (int k = 0; k < p.N; k++)
                {
                    int n = (k + 1) % p.N; double u = 0.1 * k; int a = P(m, o.A[k], o.C[k], z0, u, 0, col); P(m, o.A[n], o.C[n], z0, u + 0.1, 0, col); P(m, o.A[n], o.C[n], z1, u + 0.1, 0.04, col); P(m, o.A[k], o.C[k], z1, u, 0.04, col); m.Quad(a, a + 1, a + 2, a + 3);
                    if (up) { a = P(m, o.A[k], o.C[k], z0, u, 0, low); P(m, o.A[n], o.C[n], z0, u + 0.1, 0, low); P(m, i.A[n], i.C[n], z0, u + 0.1, 0.1, low); P(m, i.A[k], i.C[k], z0, u, 0.1, low); m.Quad(a, a + 1, a + 2, a + 3); }
                    if (down) { a = P(m, o.A[k], o.C[k], z1, u, 0, col); P(m, o.A[n], o.C[n], z1, u + 0.1, 0, col); P(m, i.A[n], i.C[n], z1, u + 0.1, 0.1, col); P(m, i.A[k], i.C[k], z1, u, 0.1, col); m.Quad(a, a + 1, a + 2, a + 3); }
                }
            }
            public void Lid(Plan p, double z, uint col, string surface = "roof2")
            { var m = S.On(surface); int o = P(m, 0, 0, z, 0, 0, col); for (int i = 0; i < p.N; i++) P(m, p.A[i], p.C[i], z, p.A[i] / 4, p.C[i] / 4, col); for (int i = 0; i < p.N; i++) { m.Tri.Add(o); m.Tri.Add(o + 1 + i); m.Tri.Add(o + 1 + (i + 1) % p.N); } }
            /// <summary>One stretch of a plan as seen from the street. "at" runs along it, "off" out of it.</summary>
            public Face On(Plan p, int i)
            { int n = (i + 1) % p.N; double x = Wx(p.A[i], p.C[i]), y = Wy(p.A[i], p.C[i]), dx = Wx(p.A[n], p.C[n]) - x, dy = Wy(p.A[n], p.C[n]) - y, l = Math.Sqrt(dx * dx + dy * dy); return new Face { S = S, X = x, Y = y, Dx = dx / l, Dy = dy / l, L = l }; }
        }
        class Face
        {
            public SurfaceSet S; public double X, Y, Dx, Dy, L; public int Bays => Math.Max(1, (int)Math.Round(L / TownMesh.Floor));
            /// <summary>y runs along the wall, -x out of it, as in StreetKit.</summary>
            public ModelMaker On(string surface, double at, double uv = 0) => new ModelMaker(S.On(surface)) { Uv = uv }.Place(X + Dx * at, Y + Dy * at, Dx, Dy);
            public double Gap(World w, double off) => w.RoadGap(X + Dx * L / 2 + Dy * off, Y + Dy * L / 2 - Dx * off, out _);
            /// <summary>One square of panes2.jpg on the wall, u0 to u1 of it. top: how much further its upper edge stands out.</summary>
            public void Pane(int cell, double at, double half, double z0, double z1, uint col = White, double off = 0.025, double u0 = 0, double u1 = 1, double lean = 0)
            {
                var m = S.On("panes2"); const double e = 0.004; double u = cell % 4 / 4.0, v = cell / 4 / 4.0; u0 = u + e + u0 * (0.25 - 2 * e); u1 = u + e + u1 * (0.25 - 2 * e); double v0 = v + e, v1 = v + 0.25 - e;
                int P(double a, double o, double z, double s, double t) => m.Vert(X + Dx * a + Dy * o, Y + Dy * a - Dx * o, z, s, t, col); int q = P(at - half, off, z0, u1, v0); P(at - half, off + lean, z1, u1, v1); P(at + half, off + lean, z1, u0, v1); P(at + half, off, z0, u0, v0); m.Quad(q, q + 1, q + 2, q + 3);
            }
        }
        static double[] Corners(double r) => new[] { r, r, r, r };
        /// <summary>The corner that stands nearest a road: there people see a rounded front best.</summary>
        static int Street(World w, Building b)
        { int best = 0; double near = 1e9; for (int k = 0; k < 4; k++) { double a = k == 0 || k == 3 ? -b.W : b.W, c = k < 2 ? -b.D : b.D, g = w.RoadGap(b.X + (b.Ux * a - b.Uy * c) * 1.15, b.Y + (b.Uy * a + b.Ux * c) * 1.15, out _); if (g < near) { near = g; best = k; } } return best; }

        /// <summary>The plan of the upper floors.</summary>
        static Plan Upper(World w, Building b, int seed, Kind kind)
        {
            if (kind == Kind.Curved) { var r = Corners(0); int k = Street(w, b); r[k] = Bend(b); if (Rnd(seed + 41) < 0.35) r[(k + 1) % 4] = r[k]; return Plan.Box(b.W, b.D, r); }
            if (kind == Kind.Gallery) return Plan.Box(b.W - Deep, b.D - Deep, Corners(0)); if (kind == Kind.Tower) return Plan.Box(b.W - 0.6, b.D - 0.6, Corners(Math.Min(b.W, b.D) * 0.38)); return Plan.Box(b.W, b.D, Corners(0));
        }
        /// <summary>How the windows of a building are laid out: 0 long rows, 1 one by one, 2 with balconies between them.</summary>
        static int Rows(Building b, int seed, Kind kind) => kind == Kind.Curved ? 0 : kind == Kind.Gallery ? 2 : b.Style == 0 || b.Style == 2 ? 2 : Pick(seed + 61, 2);
        static bool Balcony(int rows, Kind kind, int i, int bays, int seed) => rows == 2 && kind != Kind.Gallery && (i + seed) % 2 == 0 && bays > 1;
        static uint Glint(int id) => ModelMaker.Shade(White, 0.86 + 0.14 * Rnd(id)); // every window a little different; the lamps at night follow it too

        // ---- walls, floors, windows and roofs: always there ----
        /// <summary>Builds the walls and the roof of a building of the trial street. False: it is not one, or its roof is still to come.</summary>
        public static bool Raise(World w, SurfaceSet set, Building b, int seed)
        {
            var m = new Mason { S = set, B = b }; uint col = Wall(seed), slab = ModelMaker.Shade(Trim, 0.94 + 0.06 * Rnd(seed + 9)); double near = b.Behind ? w.RoadGap(b.X, b.Y, out _) : 0; bool foot = !b.Behind || near < Math.Max(b.W, b.D) + 9; var box = Plan.Box(b.W, b.D, Corners(0));
            if (!Tall(b))
            {   // one floor: a wall with a dark foot; its sloping roof and porch are the old ones
                m.Walls(box, 0, b.H, col, foot ? 0.55 : 0, 0.5); if (foot) m.Ledge(box, 0.05, 0, 0.45, Mix(col, Maroon, 0.6)); if (!b.Behind) for (int i = 0; i < box.N; i++) if (box.Part[i] == 0) { var f = m.On(box, i); if (b.Style == 4) Shutters(f, b); else for (int j = 0; j < f.Bays; j++) { double at = (j + 0.5) * f.L / f.Bays; if ((j + seed) % 3 == 1) f.Pane(6, at, 0.55, 0.05, Math.Min(2.2, b.H - 0.3), Glint(seed + j)); else f.Pane(Pick(seed + i * 7 + j, 3), at, 0.62, 0.95, Math.Min(2.2, b.H - 0.35), Glint(seed + j)); } }
                if (TownMesh.Pitched(b, seed)) { TownMesh.Hip(set, b, seed, col, true); return true; }
                m.Walls(box, b.H, b.H + 0.55, col); m.Ledge(box, 0.12, b.H + 0.5, b.H + 0.66, slab); m.Lid(box, b.H, White); return true;
            }
            var kind = Of(w, b, seed); int floors = Floors(b); double high = Top(b); var up = Upper(w, b, seed, kind); int rows = Rows(b, seed, kind); uint band = Pick(seed + 71, 3) == 0 ? Maroon : slab, lower = kind == Kind.Tower ? 0xE7E1D6FFu : col;
            m.Walls(box, 0, Ground, Mix(lower, 0xD8C8B4FF, 0.35), foot ? 0.6 : 0, 0.5); if (foot) m.Ledge(box, 0.05, 0, 0.4, Mix(col, Maroon, 0.7));
            if (b.Behind)
            {   // looked at from afar: windows, a ledge at the top, nothing more
                m.Walls(up, Ground, b.H + 0.6, col); m.Ledge(up, 0.18, b.H + 0.35, b.H + 0.62, slab); for (int i = 0; i < up.N; i++) if (up.Part[i] == 0) { var f = m.On(up, i); for (int g = 0; g < floors; g++) for (int j = 0; j < f.Bays; j++) f.Pane(Pick(seed * 7 + g * 31 + j * 3 + i, 4), (j + 0.5) * f.L / f.Bays, f.L / f.Bays * 0.3, Ground + g * high + 1, Ground + g * high + 2.4, Glint(seed + g * 5 + j)); }
                m.Lid(up, b.H, White); return true;
            }
            for (int i = 0; i < box.N; i++) if (box.Part[i] == 0) { var f = m.On(box, i); if (f.Gap(w, 2) < 22) Shutters(f, b); }
            m.Ledge(box, 0.6, Ground - 0.14, Ground + 0.12, slab, 0.8); // the shelter over the pavement
            int from = 0, to = floors; if (kind == Kind.Tower) { from = Math.Min(2, floors - 2); m.Walls(box, Ground, Ground + from * high, lower); Windows(m, box, 0, from, high, seed, 0, kind); m.Ledge(box, 0.25, Ground + from * high - 0.1, Ground + from * high + 0.5, slab); m.Lid(box, Ground + from * high, White); }
            if (kind == Kind.Tower || kind == Kind.Stepped) to--; double z0 = Ground + from * high, z1 = Ground + to * high;
            if (kind == Kind.Tower)
            {   // glass all round, with a pale ledge at every floor
                Shell(m, up, from, to, high, seed); for (int g = from + 1; g <= to; g++) m.Ledge(up, 0.22, Ground + g * high - 0.34, Ground + g * high, Pale, 0.1);
                double inner = Math.Min(1.1, Math.Min(b.W, b.D) * 0.22); var crown = Plan.Box(b.W - 0.6 - inner, b.D - 0.6 - inner, Corners((Math.Min(b.W, b.D) - inner) * 0.36)); m.Lid(up, z1, White); m.Walls(up, z1, z1 + 0.7, Pale); Shell(m, crown, to, to + 1, high, seed + 3); m.Ledge(crown, 0.75, b.H - 0.1, b.H + 0.22, Pale, 0.2); m.Lid(crown.Wider(0.7), b.H + 0.22, White); return true;
            }
            bool stripes = kind == Kind.Curved; m.Walls(up, z0, z1 + (kind == Kind.Gallery ? 0 : 0.8), col); Windows(m, up, from, to, high, seed, rows, kind);
            for (int g = from + 1; g <= to; g++)
            {
                double z = Ground + g * high; if (kind == Kind.Gallery) { m.Ledge(box, 0.05, z - 0.18, z + 0.06, g == to ? slab : band, Deep + 0.1); continue; }
                if (stripes) { double y = z - high; m.Ledge(up, 0.16, y + 0.72, y + 0.88, slab); m.Ledge(up, 0.3, y + 2.42, y + 2.56, slab); } // rows of windows between two long ledges
                else if (g < to) m.Ledge(up, 0.07, z - 0.1, z + 0.14, band);
            }
            if (kind == Kind.Gallery) { m.Walls(box, z1 + 0.06, z1 + 0.85, col); m.Lid(box, z1 + 0.06, White); m.Ledge(box, 0.14, z1 + 0.8, z1 + 0.98, slab); }
            else { m.Lid(up, z1, White); m.Ledge(up, 0.2, z1 - 0.12, z1 + 0.14, band); m.Ledge(up, 0.12, z1 + 0.76, z1 + 0.94, slab); }
            if (kind == Kind.Stepped) { var small = Plan.Box(b.W - 1.3, b.D - 1.3, Corners(0)); uint other = Mix(col, Trim, 0.55); m.Walls(small, z1, b.H, other, 0, 0.5); Windows(m, small, to, to + 1, high, seed + 5, 1, kind); m.Ledge(small, 0.5, b.H - 0.06, b.H + 0.16, slab, 0.2); m.Lid(small.Wider(0.5), b.H + 0.16, White); }
            else if (Math.Min(b.W, b.D) > 2.3)
            {   // the little house on the roof where the stairs come up
                double hw = Math.Min(1.7, b.W * 0.45), hd = Math.Min(1.4, b.D * 0.45), a = (Rnd(seed + 81) - 0.5) * (b.W - hw) , c = (Rnd(seed + 82) - 0.5) * (b.D - hd); var o = new Mason { S = set, B = new Building { X = b.X + b.Ux * a - b.Uy * c, Y = b.Y + b.Uy * a + b.Ux * c, Ux = b.Ux, Uy = b.Uy } }; var hut = Plan.Box(hw, hd, Corners(0)); o.Walls(hut, b.H, b.H + 2.4, Mix(col, Maroon, 0.15), 0.4, 0.4); o.Ledge(hut, 0.28, b.H + 2.35, b.H + 2.56, slab); o.Lid(hut.Wider(0.28), b.H + 2.56, White); o.On(hut, 1).Pane(6, hd, 0.45, b.H + 0.05, b.H + 1.95);
            }
            return true;
        }
        /// <summary>A shutter in every shop bay. Open shops get their goods in front of it from StreetKit.</summary>
        static void Shutters(Face f, Building b) { double bay = f.L / f.Bays, k = bay / TownMesh.Floor; for (int j = 0; j < f.Bays; j++) f.Pane(15, (j + 0.5) * bay, 1.28 * k, 0.15, Math.Min(2.5, b.H - 0.3)); }
        static void Windows(Mason m, Plan p, int from, int to, double high, int seed, int rows, Kind kind)
        {
            for (int i = 0; i < p.N; i++)
            {
                var f = m.On(p, i); int bays = f.Bays; double bay = f.L / bays; for (int g = from; g < to; g++)
                {
                    double z = Ground + g * high; if (p.Part[i] == 1) { int part = 0; for (int k = i; p.Part[(k + p.N - 1) % p.N] == 1; k = (k + p.N - 1) % p.N) part++; f.Pane(3, f.L / 2, f.L / 2, z + 0.88, z + 2.42, Glint(seed + g), 0.03, 1 - (part % 3 + 1) / 3.0, 1 - part % 3 / 3.0); continue; }
                    for (int j = 0; j < bays; j++)
                    {
                        int id = seed * 7 + g * 31 + j * 5 + i * 3; double at = (j + 0.5) * bay; if (f.L < 1.3) continue; if (rows == 0) { f.Pane(Rnd(id) < 0.7 ? 3 : Pick(id + 1, 3), at, bay * 0.47, z + 0.88, z + 2.42, Glint(id), 0.03); continue; }
                        if (Balcony(rows, kind, j, bays, seed) || kind == Kind.Gallery && (j + seed) % 2 == 0) f.Pane(Rnd(id) < 0.6 ? 4 : 5, at, Math.Min(0.85, bay * 0.34), z + 0.12, z + 2.4, Glint(id)); else f.Pane(Rnd(id) < 0.12 ? 7 : Pick(id + 1, 3), at, Math.Min(0.88, bay * 0.34), z + 0.95, z + 2.4, Glint(id));
                    }
                }
            }
        }
        static void Shell(Mason m, Plan p, int from, int to, double high, int seed)
        {
            for (int i = 0; i < p.N; i++) { var f = m.On(p, i); int bays = p.Part[i] == 0 ? Math.Max(1, (int)Math.Round(f.L / 2.4)) : 1; for (int g = from; g < to; g++) for (int j = 0; j < bays; j++) { int id = seed * 3 + g * 17 + j * 5 + i * 2; double r = Rnd(id); f.Pane(r < 0.5 ? 8 : r < 0.62 ? 9 : r < 0.82 ? 10 : 11, (j + 0.5) * f.L / bays, f.L / bays / 2, Ground + g * high, Ground + (g + 1) * high, Glint(id), 0, 0, p.Part[i] == 0 ? 1 : 0.49); } }
        }

        // ---- what stands out from the walls: only near the camera ----
        /// <summary>Balconies, rails, window sills, coolers, plants, awnings, posts and pipes.</summary>
        public static void Dress(World w, SurfaceSet s, Building b, int seed)
        {
            if (b.Behind) return; var m = new Mason { S = s, B = b }; var kind = Of(w, b, seed); int floors = Floors(b); double high = Top(b); var box = Plan.Box(b.W, b.D, Corners(0)); var up = Upper(w, b, seed, kind); int rows = Rows(b, seed, kind); uint col = Wall(seed), slab = Matt(ModelMaker.Shade(Trim, 0.94 + 0.06 * Rnd(seed + 9))), wall = Matt(col), rail = seed % 3 == 0 ? 0x5B4A48D0u : seed % 3 == 1 ? 0x3F4A50D0u : 0x4F6B66D0u; int most = StreetKit.Light ? 4 : 7;
            for (int i = 0; i < box.N; i++) if (box.Part[i] == 0)
            {
                var f = m.On(box, i); if (f.Gap(w, 2) > 11) continue; bool room = f.Gap(w, 0.9) > 0.4; double bay = f.L / f.Bays; if (Rnd(seed * 11 + i) < 0.75) s.On("pool").Rect(f.X + f.Dx * f.L / 2 + f.Dy * 1.6, f.Y + f.Dy * f.L / 2 - f.Dx * 1.6, f.Dx, f.Dy, f.L * 0.55, 3.4, 0.05, 0xC08850FF);
                if (room) { f.On("wall2", f.L / 2, 0.12).Box(-f.L / 2 - 0.3, f.L / 2 + 0.3, 0.32, 0, 0.17, 0xD9CDBBFF, x: -0.32); for (int j = 0; j <= f.Bays; j++) { var q = f.On("paint", Math.Max(0.15, Math.Min(f.L - 0.15, j * bay))); q.Box(-0.15, 0.15, 0.15, 0.1, Ground - 0.14, slab); q.Box(-0.18, 0.18, 0.19, 0.1, 0.55, Matt(Maroon)); } }
                for (int j = 0; j < f.Bays; j++) { double q = Rnd(seed * 5 + i * 13 + j); if (q > 0.5) Awning(f, (j + 0.5) * bay, bay * 0.46, 1.1 + q * 0.6, q > 0.86 ? 14 : 13, q < 0.62); }
                if (kind == Kind.Gallery) Gallery(f, seed + i, floors, high, slab, wall, rail, most);
            }
            double body = kind == Kind.Tower ? Math.Min(2, floors - 2) : kind == Kind.Stepped ? floors - 1 : floors; var on = kind == Kind.Tower ? box : up;
            for (int i = 0; i < on.N; i++) if (on.Part[i] == 0)
            {
                var f = m.On(on, i); if (f.L < 1.3 || f.Gap(w, 2) > 14) continue; int bays = f.Bays; double bay = f.L / bays; for (int g = 0; g < body && g < most; g++) for (int j = 0; j < bays; j++)
                {
                    int id = seed * 7 + g * 31 + j * 5 + i * 3; double at = (j + 0.5) * bay, z = Ground + g * high, half = Math.Min(0.88, bay * 0.34), r = Rnd(id + 9); var p = f.On("paint", at); if (kind == Kind.Gallery) { if (r < 0.3) Cooler(f, at + half + 0.5, z + 1.7); continue; }
                    if (Balcony(rows, kind, j, bays, seed)) { Balcony(f, at, bay * 0.45, z, slab, wall, rail, id, (seed + j) % 4 == 0); continue; }
                    if (rows > 0) { Frame(p, half, z + 0.95, z + 2.4, slab, r < 0.55); if (r > 0.86) Pots(f, at, z + 0.98, id, 0.3); } if (r > 0.3 && r < (rows == 0 ? 0.52 : 0.62)) Cooler(f, at + (rows == 0 ? 0 : half + 0.5), rows == 0 ? z + 0.2 : z + 0.45);
                }
                double pipe = Rnd(seed + i * 5) < 0.5 ? 0.35 : f.L - 0.35; if (kind != Kind.Gallery && kind != Kind.Curved && !StreetKit.Light) f.On("paint", pipe).Rod(-0.12, 0, Ground + 0.1, -0.12, 0, Ground + body * high + 0.4, 0.055, 0.055, Matt(ModelMaker.Shade(col, 0.8)), 6);
                if (kind == Kind.Stepped) for (double at = 0.8; at < f.L - 0.5; at += 1.3) if (Rnd(seed + (int)(at * 9)) < 0.7) Pots(f, at, Ground + body * high + 0.9, seed + (int)(at * 7), -0.1);
            }
            if (kind == Kind.Tower) return; var top = new ModelMaker(s.On("paint")).Place(b.X, b.Y, b.Ux, b.Uy); if (b.H < 30 && kind != Kind.Stepped) for (int t = 0; t < 1 + seed % 2; t++)
            {   // water tanks
                double a = (Rnd(seed + t * 17) - 0.5) * b.W, c = (Rnd(seed + t * 29) - 0.5) * b.D; uint tank = seed % 3 == 0 ? 0x3F7FA8D0u : 0x35363CD0u; foreach (int e in new[] { -1, 1 }) top.Slab(a, c + e * 0.55, 0.7, 0.08, b.H, b.H + 1, slab); top.Rod(c, a, b.H + 1, c, a, b.H + 2.3, 0.72, 0.72, tank, 12); top.Rod(c, a, b.H + 2.3, c, a, b.H + 2.6, 0.72, 0.28, tank, 12, true); for (int k = 0; k < 3 && !StreetKit.Light; k++) top.Rod(c, a, b.H + 1.25 + k * 0.38, c, a, b.H + 1.32 + k * 0.38, 0.76, 0.76, ModelMaker.Shade(tank, 1.25), 12);
            }
        }
        /// <summary>A light surround that stands out, so that the glass seems to lie behind it; a sill, and often a shelf above against the sun.</summary>
        static void Frame(ModelMaker p, double half, double z0, double z1, uint col, bool shelf)
        {
            p.Box(-half - 0.16, half + 0.16, 0.2, z0 - 0.13, z0, col); if (StreetKit.Light)
            {   // for phones the surround is flat
                double w = half + 0.11; void Strip(double y0, double y1, double a, double b) { int v = p.V(-0.035, y0, a, col); p.V(-0.035, y0, b, col); p.V(-0.035, y1, b, col); p.V(-0.035, y1, a, col); p.Mesh.Quad(v, v + 1, v + 2, v + 3); }
                Strip(-w, -half, z0, z1 + 0.11); Strip(half, w, z0, z1 + 0.11); if (shelf) p.Box(-half - 0.25, half + 0.25, 0.48, z1 + 0.02, z1 + 0.13, col); else Strip(-half, half, z1, z1 + 0.11); return;
            }
            foreach (int e in new[] { -1, 1 }) p.Box(e * (half + 0.05) - 0.06, e * (half + 0.05) + 0.06, 0.1, z0, z1, col); p.Box(-half - 0.11, half + 0.11, 0.1, z1, z1 + 0.11, col); if (shelf) p.Box(-half - 0.25, half + 0.25, 0.48, z1 + 0.11, z1 + 0.21, col);
        }
        static void Bars(ModelMaker p, double y0, double y1, double x, double z, uint col, bool all)
        {   // thin upright bars and a hand rail
            p.Box(y0, y1, 0.035, z + 0.92, z + 0.99, col, x: x); p.Box(y0, y1, 0.02, z + 0.1, z + 0.14, col, x: x); int n = Math.Max(2, (int)((y1 - y0) / (all ? 0.17 : 0.34))); for (int k = 0; k <= n; k++) { double y = y0 + (y1 - y0) * k / n; int v = p.V(x, y - 0.018, z + 0.1, col); p.V(x, y - 0.018, z + 0.94, col); p.V(x, y + 0.018, z + 0.94, col); p.V(x, y + 0.018, z + 0.1, col); p.Mesh.Quad(v, v + 1, v + 2, v + 3); }
        }
        static void Balcony(Face f, double at, double half, double z, uint slab, uint wall, uint rail, int id, bool solid)
        {
            const double deep = 1.0; var p = f.On("paint", at); p.Box(-half, half, deep / 2, z - 0.04, z + 0.12, slab, x: -deep / 2); if (solid) { p.Box(-half, half, 0.05, z + 0.12, z + 0.95, wall, x: -deep + 0.05); foreach (int e in new[] { -1, 1 }) p.Box(e * half - 0.05, e * half + 0.05, deep / 2, z + 0.12, z + 0.95, wall, x: -deep / 2); p.Box(-half - 0.05, half + 0.05, 0.1, z + 0.95, z + 1.03, slab, x: -deep + 0.05); }
            else { Bars(p, -half, half, -deep + 0.05, z, rail, !StreetKit.Light); foreach (int e in new[] { -1, 1 }) { p.Bar(e * half, -deep + 0.05, z + 0.95, e * half, 0, z + 0.95, 0.03, rail); for (int k = 1; k < 4 && !StreetKit.Light; k++) p.Bar(e * half, -k * deep / 4, z + 0.1, e * half, -k * deep / 4, z + 0.95, 0.018, rail); } }
            double r = Rnd(id + 21); if (r < 0.4) { if (!solid) Pots(f, at - half * 0.4, z + 0.12, id, deep - 0.35); } else if (r < 0.62) StreetKit.Washing(f.S, f.X + f.Dx * at, f.Y + f.Dy * at, f.Dx, f.Dy, half * 0.8, deep + 0.02, z + 1, id); if (r > 0.55) Cooler(f, at + half * 0.62, z + 1.75);
        }
        /// <summary>An open gallery along a whole front, floor above floor, with posts and a rail or a low wall.</summary>
        static void Gallery(Face f, int seed, int floors, double high, uint slab, uint wall, uint rail, int most)
        {
            int bays = f.Bays; double bay = f.L / bays; for (int j = 0; j <= bays; j++) f.On("paint", Math.Max(0.12, Math.Min(f.L - 0.12, j * bay))).Box(-0.12, 0.12, 0.12, Ground + 0.1, Ground + floors * high, slab, x: 0.14);
            for (int g = 0; g < floors && g < most + 2; g++) for (int j = 0; j < bays; j++)
            {
                double z = Ground + g * high + 0.06, at = (j + 0.5) * bay; var p = f.On("paint", at); int id = seed * 13 + g * 7 + j; if (seed % 2 == 0) { p.Box(-bay / 2, bay / 2, 0.05, z, z + 0.85, wall, x: 0.14); p.Box(-bay / 2, bay / 2, 0.1, z + 0.85, z + 0.94, slab, x: 0.14); } else Bars(p, -bay / 2 + 0.1, bay / 2 - 0.1, 0.12, z, rail, !StreetKit.Light);
                double r = Rnd(id); if (r < 0.25) StreetKit.Washing(f.S, f.X + f.Dx * at, f.Y + f.Dy * at, f.Dx, f.Dy, bay * 0.38, 0.03, z + 1, id); else if (r < 0.5 && g < most) Pots(f, at, z + 0.55, id, -0.3);
            }
        }
        static void Cooler(Face f, double at, double z)
        {
            var p = f.On("paint", at); p.Box(-0.4, 0.4, 0.17, z, z + 0.56, 0xE9E6E0D0, x: -0.22); f.Pane(12, at, 0.39, z + 0.01, z + 0.55, White, 0.4); if (!StreetKit.Light) foreach (int e in new[] { -1, 1 }) p.Bar(e * 0.28, -0.36, z - 0.03, e * 0.28, 0, z - 0.03, 0.025, 0x6E6A70D0);
        }
        /// <summary>Three pots with plants.</summary>
        static void Pots(Face f, double at, double z, int id, double off)
        {
            for (int k = 0; k < (StreetKit.Light ? 1 : 2) + id % 2; k++) { double a = at + (k - 0.8) * 0.5; if (a < 0.3 || a > f.L - 0.3) continue; f.On("paint", a).Rod(-off, 0, z, -off, 0, z + 0.24, 0.12, 0.17, 0xC07050D8, 7); Models.Bush(f.S, f.X + f.Dx * a + f.Dy * off, f.Y + f.Dy * a - f.Dx * off, 0.34, 0.6, (id + k) % 7 == 0 ? 1 : 0, id + k, z + 0.2); }
        }
        /// <summary>A striped shade over a shop door, bent like cloth, with a hanging edge; or a plain tin one.</summary>
        static void Awning(Face f, double at, double half, double deep, int cell, bool tin)
        {
            const double z = 2.68; if (tin) f.On("iron", at, 0.5).Sheet(-half, half, -0.05, z + 0.12, -deep, z - 0.4, 0.04, 0xE4DDD0FF);
            else { f.Pane(cell, at, half, z - 0.12, z + 0.16, White, deep * 0.62, 0, 1, -deep * 0.6); f.Pane(cell, at, half, z - 0.42, z - 0.12, White, deep, 0, 1, -deep * 0.38); f.Pane(cell, at, half, z - 0.64, z - 0.42, 0xE6E0DCFF, deep); }
            var p = f.On("paint", at); foreach (int e in new[] { -1, 1 }) p.Bar(e * half * 0.95, -deep + 0.06, 0, e * half * 0.95, -deep + 0.06, z - 0.42, 0.03, 0x7A7478D0);
        }

        // ---- trees ----
        /// <summary>A tree of the trial town: a bent trunk that parts, and several round clouds of leaves with air between them, light above and blue-green below.</summary>
        public static void Tree(SurfaceSet set, double x, double y, double r, int i, Action<MeshLists, double[], double[], double[], double[], uint> card)
        {
            double h = 2.5 + i % 5 * 0.25, size = r * 1.3; var m = new ModelMaker(set.On("bark")) { Uv = 0.7 }.Place(x, y, 1, 0); double bx = 0.35 * Math.Cos(i), by = 0.35 * Math.Sin(i); m.Rod(0, 0, 0, bx * 0.3, by * 0.3, 0.45, 0.4, 0.25, White, 8); m.Rod(bx * 0.3, by * 0.3, 0.45, bx, by, h * 0.75, 0.25, 0.18, White, 8); var leaf = set.On("leaves"); int clouds = StreetKit.Light ? 5 : 7;
            uint tone = i % 3 == 0 ? 0xF4FFE4FFu : i % 3 == 1 ? 0xFFFFFFFFu : 0xE4F4EAFFu; for (int k = 0; k < clouds; k++)
            {
                double a = k * 2.39996 + i, far = k == 0 ? 0 : 0.62 + 0.14 * Rnd(i * 7 + k), up = k == 0 ? 0.95 : 0.28 + 0.5 * Rnd(i * 11 + k * 3), q = size * (k == 0 ? 0.6 : 0.46 + 0.12 * Rnd(i + k * 5)), cx = x + Math.Cos(a) * size * far, cy = y + Math.Sin(a) * size * far, cz = h + size * up; m.Rod(bx, by, h * 0.72, (cy - y) * 0.75, (cx - x) * 0.75, cz - q * 0.3, 0.12, 0.05, White, 5); // branches: the maker counts x across and y along
                var mid = new[] { cx * 0.75 + x * 0.25, cy * 0.75 + y * 0.25, cz - q * 0.35 }; int n = k == 0 ? 12 : 9; for (int j = 0; j < n; j++)
                {
                    double t = (j + 0.5) / n, nz = 1 - 1.7 * t, side = Math.Sqrt(Math.Max(0, 1 - nz * nz)), b = j * 2.39996 + i + k, nx = Math.Cos(b) * side, ny = Math.Sin(b) * side, S = q * (0.62 + 0.14 * Rnd(j * 7 + i + k)), turn = Rnd(j * 3 + i + k) * 6.28, ct = Math.Cos(turn), st = Math.Sin(turn), ex = -Math.Sin(b), ey = Math.Cos(b), fx = -Math.Cos(b) * nz, fy = -Math.Sin(b) * nz, fz = side, tip = 0.5 * (Rnd(j + k * 5 + i) - 0.5);
                    var c = new[] { cx + nx * q * 0.62, cy + ny * q * 0.62, cz + nz * q * 0.5 }; double[] A = { (ex * ct + fx * st + nx * tip) * S, (ey * ct + fy * st + ny * tip) * S, (fz * st + nz * tip) * S }, B = { (fx * ct - ex * st - nx * tip) * S, (fy * ct - ey * st - ny * tip) * S, (fz * ct - nz * tip) * S };
                    double light = 0.5 + 0.5 * Math.Pow((nz + 0.7) / 1.7, 0.9) * (0.75 + 0.25 * up); card(leaf, c, mid, A, B, Mix(ModelMaker.Shade(0x9CC4BCFF, 0.86), tone, light));
                }
            }
        }
    }
}
