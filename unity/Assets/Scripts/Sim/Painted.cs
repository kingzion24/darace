using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>
    /// The painted look, tried on one trip first: the streets round the start at Kariakoo. Seen from the raised camera, the town there is made of small houses, each with its own shape, roof and colour: shops with iron roofs, flats with a terrace, corner houses, Swahili houses with a hipped roof, walled yards with a tree.
    /// Picture only. Every house stands inside the plan of the building on the map, so the race and the score server never notice it; only the heights are ours, one to four floors. To try another street, change Trip and the circle; false in On brings back the old look, false in Kits the houses built here instead of the ones modelled in Blender.
    /// </summary>
    public static class Painted
    {
        public static bool On = true, Kits = true; const string Trip = "kariakoo-coco"; const double X = -190, Y = -2300, R = 330;
        /// <summary>Is this the town of the trial street? Its road, paving, leaves and light are painted too, all along the race, because a change halfway would show.</summary>
        public static bool Town(World w) => On && w.Routes[0].Id == Trip;
        public static bool Near(World w, double x, double y) => Town(w) && (x - X) * (x - X) + (y - Y) * (y - Y) < R * R;
        /// <summary>Is this one of the houses, flats, shops and offices of the trial street? Halls, containers, mosques and churches keep their look.</summary>
        public static bool Trial(World w, Building b) => (b.Style <= 4 || b.Style == 9) && Near(w, b.X, b.Y);
        /// <summary>The same, or a building at Posta or Kariakoo that a modelled house stands for, on every other trip.</summary>
        public static bool Has(World w, Building b) => Trial(w, b) || Modelled(w).ContainsKey(b);

        const double Ground = TownMesh.Ground, High = 3; const uint White = 0xFFFFFFFF, Trim = 0xF3E6CFFF, Maroon = 0x7A5254FF, Earth = 0xC98A5EFF;
        /// <summary>Paints of Dar's walls: mint, coral, ochre, cream, terracotta, sky, sand, rose, white, sea green.</summary>
        static readonly uint[] Paints = { 0x74BE8EFF, 0xE4625EFF, 0xE5A93FFF, 0xEBD09AFF, 0xD46F45FF, 0x8DB4C2FF, 0xD3AB74FF, 0xE88C7CFF, 0xE9DCC2FF, 0x58A297FF };
        /// <summary>Iron sheets: rust, dark rust, pale rust, blue, grey blue, grey. The first three lie on the rusty picture.</summary>
        static readonly uint[] Sheets = { 0xE08A68FF, 0xB8644CFF, 0xF0B08CFF, 0x7FA3BEFF, 0xA6BAC4FF, 0xC4C6C4FF };
        static double Rnd(int s) { unchecked { uint h = (uint)s * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16; return h / 4294967296.0; } } static int Pick(int s, int n) => (int)(Rnd(s) * n) % n;
        /// <summary>The same colour on "paint", where the last part says how rough it is.</summary>
        static uint Matt(uint c) => c & 0xFFFFFF00 | 0xD8;
        static uint Mix(uint a, uint b, double t) { uint P(int s) => (uint)((a >> s & 255) * (1 - t) + (b >> s & 255) * t); return P(24) << 24 | P(16) << 16 | P(8) << 8 | 255; }

        // ---- which houses stand on the plan of a building ----
        enum Kind { Shop, Flats, Corner, Terrace, Swahili, Yard }
        class House { public Building B; public int Seed, Floors; public Kind Kind; public uint Col; public HouseKit.Placed Kit; public double Top => B.H; } // Kit: a house modelled in Blender stands here instead (Houses.cs)
        static World town; static List<House>[] all;
        /// <summary>A long building becomes a row of houses, each with its own height and colour.</summary>
        static List<House> Houses(World w, Building b, int seed)
        {
            if (!Trial(w, b)) return Modelled(w)[b]; if (town != w) { all = new List<House>[w.Buildings.Length]; town = w; } if (all[seed - 1] != null) return all[seed - 1]; var o = new List<House>(); bool named = false; double sign = 0;
            if (!b.Behind) foreach (var n in w.Data.named) { double dx = n.x / 10.0 - b.X, dy = n.y / 10.0 - b.Y; if (Math.Abs(dx * b.Ux + dy * b.Uy) < b.W + 1.5 && Math.Abs(-dx * b.Uy + dy * b.Ux) < b.D + 1.5) { named = true; sign = Math.Max(sign, n.z / 10.0 + 0.7); } } // its name is written on the wall, some high up
            bool along = b.W >= b.D; double L = Math.Max(b.W, b.D), S = Math.Min(b.W, b.D); int need = sign < Ground ? 1 : 1 + (int)Math.Ceiling((sign - Ground) / High); bool tower = need > 2; int lots = tower ? 1 : Math.Max(1, Math.Min(b.Behind ? 3 : 5, (int)Math.Round(2 * L / (b.Behind ? 11 : 9)))); int real = b.H < 6.3 ? 1 : b.H < 8.5 ? 2 : b.H < 11.5 ? 3 : 4, last = -1;
            for (int k = 0; k < lots; k++)
            {
                int id = seed + k * 1777, floors = real == 1 ? 1 : (tower ? new[] { need } : real == 2 ? new[] { 1, 2, 2, 1, 2 } : real == 3 ? new[] { 3, 2, 1, 2, 2 } : new[] { 3, 2, 3, 1, 2, 3, 2 })[tower ? 0 : Pick(id + 13, real == 4 ? 7 : 5)]; floors = Math.Max(floors, need); double half = L / lots, at = -L + (2 * k + 1) * half, r = Rnd(id + 29), small = Math.Min(half, S);
                var kind = floors == 1 ? Kind.Shop : tower ? Kind.Flats : floors == 2 && small > 1.9 && r < 0.6 ? Kind.Swahili : r < 0.62 && small > 2.6 && floors > 2 ? Kind.Corner : r > 0.72 && small > 2.6 && floors > 2 ? Kind.Terrace : Kind.Flats; if (lots == 1 && !named && small > 2.3 && real < 3 && L < 9 && Rnd(id + 53) < (b.Behind ? 0.4 : 0.24)) kind = Kind.Yard;
                int c = Pick(id + 5000, Paints.Length); if (c == last) c = (c + 3) % Paints.Length; last = c; if (kind == Kind.Swahili && c != 5) c = new[] { 3, 8, 6, 3 }[c % 4];
                o.Add(new House { Seed = id, Floors = floors, Kind = kind, Col = Paints[c], B = new Building { X = b.X + (along ? b.Ux : -b.Uy) * at, Y = b.Y + (along ? b.Uy : b.Ux) * at, Ux = b.Ux, Uy = b.Uy, W = along ? half : S, D = along ? S : half, H = kind == Kind.Yard ? 1.9 : Ground + (floors - 1) * High, Style = b.Style, Behind = b.Behind } });
            }
            if (Kits && !named) foreach (var h in o)
            {   // a modelled house, where one fits: its front looks to the nearest road that no other house stands before
                var q = h.B; double best = 1e9, fx = 0, fy = 0; bool across = false; for (int k = 0; k < 4; k++) { bool side = k % 2 == 1; double e = k < 2 ? 1 : -1, nx = e * (side ? q.Ux : -q.Uy), ny = e * (side ? q.Uy : q.Ux), off = side ? q.W : q.D, gap = w.RoadGap(q.X + nx * (off + 1.2), q.Y + ny * (off + 1.2), out _) + (TownMesh.Built(w, q.X + nx * (off + 1.2), q.Y + ny * (off + 1.2)) ? 60 : 0); if (gap < best) { best = gap; fx = nx; fy = ny; across = side; } }
                double wide = across ? q.D : q.W, deep = across ? q.W : q.D; int kit = HouseKit.Pick(wide, deep, real, b.H > 30, Rnd(h.Seed + 71)); if (kit < 0) continue; var t = HouseKit.Kits[kit]; double sx = wide / t.W, sd = deep / t.D, sz = Math.Max(0.86, Math.Min(1.08, Math.Sqrt(sx * sd)));
                h.Kit = new HouseKit.Placed { Of = kit, X = q.X, Y = q.Y, Fx = fx, Fy = fy, Sx = sx, Sd = sd, Sz = sz, Wall = h.Col, Trim = t.Trim[Pick(h.Seed + 73, t.Trim.Length)], On = b }; q.H = t.Tops * sz;
            }
            return all[seed - 1] = o;
        }
        // ---- Posta and Kariakoo on every trip: the houses, flats and towers modelled in Blender stand on the plans of the map, as high as the real buildings. Road, leaves and light stay as they are ----
        /// <summary>The parts of town that have them: middle and how far they reach, in metres of the game. Kariakoo round the market, and Posta from the SGR station to the ferries and Askari.</summary>
        static readonly double[][] Parts = { new[] { -190.0, -2300, 330 }, new[] { 376.0, -2239, 360 } };
        class Part { public Dictionary<Building, List<House>> Of = new Dictionary<Building, List<House>>(); public Dictionary<SpotData, HouseKit.Placed> Names = new Dictionary<SpotData, HouseKit.Placed>(); }
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, Part> parts = new System.Runtime.CompilerServices.ConditionalWeakTable<World, Part>();
        static Dictionary<Building, List<House>> Modelled(World w) => On && Kits ? PartOf(w).Of : none; static readonly Dictionary<Building, List<House>> none = new Dictionary<Building, List<House>>();
        static Part PartOf(World w)
        {
            if (parts.TryGetValue(w, out var o)) return o; o = new Part(); if (Town(w)) return parts.GetValue(w, _ => o);
            for (int i = 0; i < w.Buildings.Length; i++)
            {
                var b = w.Buildings[i]; if (b.Style > 4 && b.Style != 9 || !Array.Exists(Parts, p => (b.X - p[0]) * (b.X - p[0]) + (b.Y - p[1]) * (b.Y - p[1]) < p[2] * p[2]) || Stations.Stands(w, b)) continue;
                var names = new List<SpotData>(); if (!b.Behind) foreach (var n in w.Data.named) { double dx = n.x / 10.0 - b.X, dy = n.y / 10.0 - b.Y; if (Math.Abs(dx * b.Ux + dy * b.Uy) < b.W + 0.9 && Math.Abs(-dx * b.Uy + dy * b.Ux) < b.D + 0.9) names.Add(n); }
                double L = Math.Max(b.W, b.D); int most = names.Count > 0 && L < 9 ? 1 : Math.Max(1, Math.Min(7, (int)Math.Round(2 * L / (b.H > 14 ? 12 : b.H < 4.5 ? 10 : 8.6)))), seed = i + 1; List<House> list = null;
                foreach (int lots in new[] { most, most + 1, most - 1, most + 2 }) if (list == null && lots > 0) list = Row(w, b, seed, lots, names);
                if (list == null) continue; o.Of[b] = list; foreach (var n in names) { HouseKit.Placed by = null; double near = 1e9; foreach (var h in list) { double dx = n.x / 10.0 - h.B.X, dy = n.y / 10.0 - h.B.Y, d = dx * dx + dy * dy; if (d < near) { near = d; by = h.Kit; } } o.Names[n] = by; }
            }
            return parts.GetValue(w, _ => o);
        }
        /// <summary>So many modelled houses side by side on the plan of a building; null when one of them would look stretched.</summary>
        static List<House> Row(World w, Building b, int seed, int lots, List<SpotData> names)
        {
            bool along = b.W >= b.D; double L = Math.Max(b.W, b.D), S = Math.Min(b.W, b.D); int last = -1; var list = new List<House>();
            for (int k = 0; k < lots; k++)
            {
                int id = seed + k * 1777; double half = L / lots, at = -L + (2 * k + 1) * half; int c = Pick(id + 5000, Paints.Length); if (c == last) c = (c + 3) % Paints.Length; last = c;
                var q = new Building { X = b.X + (along ? b.Ux : -b.Uy) * at, Y = b.Y + (along ? b.Uy : b.Ux) * at, Ux = b.Ux, Uy = b.Uy, W = along ? half : S, D = along ? S : half, H = b.H, Style = b.Style, Behind = b.Behind }; double best = 1e9, fx = 0, fy = 0; bool across = false;
                for (int j = 0; j < 4; j++)
                {   // the front looks at the side with the name, else at the nearest road that no other house stands before
                    bool side = j % 2 == 1; double e = j < 2 ? 1 : -1, nx = e * (side ? q.Ux : -q.Uy), ny = e * (side ? q.Uy : q.Ux), off = side ? q.W : q.D, gap = w.RoadGap(q.X + nx * (off + 1.2), q.Y + ny * (off + 1.2), out _) + (TownMesh.Built(w, q.X + nx * (off + 1.2), q.Y + ny * (off + 1.2)) ? 60 : 0);
                    foreach (var n in names) { double l = Math.Sqrt((double)n.tx * n.tx + (double)n.ty * n.ty); if (-(n.tx * nx + n.ty * ny) > 0.9 * l) gap -= 100; } if (gap < best) { best = gap; fx = nx; fy = ny; across = side; }
                }
                double wide = across ? q.D : q.W, deep = across ? q.W : q.D; int kit = HouseKit.PickHigh(wide, deep, b.H, Rnd(id + 71), out double sz); if (kit < 0) return null; var t = HouseKit.Kits[kit];
                q.H = t.Tops * sz; list.Add(new House { Seed = id, Floors = 1, Kind = Kind.Flats, Col = kit == HouseKit.Glass ? Mix(Paints[c], White, 0.75) : t.Body > 20 ? Mix(Paints[c], 0xFFF4E0FF, 0.45) : Mix(Paints[c], 0xFFF4E0FF, 0.22), B = q, Kit = new HouseKit.Placed { Of = kit, X = q.X, Y = q.Y, Fx = fx, Fy = fy, Sx = wide / t.W, Sd = deep / t.D, Sz = sz, Trim = t.Trim[Pick(id + 73, t.Trim.Length)], On = b } }); list[k].Kit.Wall = list[k].Col;
            }
            return list;
        }
        /// <summary>A name on a wall that a modelled house now stands for hangs before its balconies and over its awnings, as shops there do it.</summary>
        public static void Hang(World w, SpotData q, double high, ref double x, ref double y, ref double z)
        {
            if (!On || !Kits || !PartOf(w).Names.TryGetValue(q, out var h)) return; double l = Math.Sqrt((double)q.tx * q.tx + (double)q.ty * q.ty), nx = -q.tx / l, ny = -q.ty / l; var t = HouseKit.Kits[h.Of]; bool front = nx * h.Fx + ny * h.Fy > 0.9; double off = front ? t.D * h.Sd : Math.Abs(nx * h.Fx + ny * h.Fy) > 0.9 ? t.D * h.Sd : t.W * h.Sx, now = (x - h.X) * nx + (y - h.Y) * ny;
            double more = off + (front ? t.Out * h.Sd : 0.3) - now; x += nx * more; y += ny * more; if (z < 9 || z > t.Body * h.Sz) z = t.Sign * h.Sz + high;
        }
        /// <summary>Is the building drawn as a walled yard, or with a modelled house that has its own shop front? Then nothing more is put before it.</summary>
        public static bool Yard(World w, Building b, int seed) => Has(w, b) && Houses(w, b, seed).Exists(h => h.Kit != null || h.Kind == Kind.Yard);
        /// <summary>The modelled houses that stand on the plan of this building.</summary>
        public static IEnumerable<HouseKit.Placed> Modelled(World w, Building b, int seed) { foreach (var h in Houses(w, b, seed)) if (h.Kit != null) yield return h.Kit; }
        /// <summary>How high the highest house on this plan is drawn, for the camera. Any other building: its own height.</summary>
        public static double Height(World w, Building b, int seed) { if (!Has(w, b)) return b.H; double h = 0; foreach (var q in Houses(w, b, seed)) h = Math.Max(h, q.Top + 0.9); return h; }
        /// <summary>The largest plain box inside a building, for what hides behind it (Skyline.cs): half its length and width, and its height.</summary>
        public static void Solid(World w, Building b, int seed, out double hw, out double hd, out double high)
        {
            hw = b.W; hd = b.D; high = b.H; if (Stations.Stands(w, b)) { high = 0; return; } if (!Has(w, b)) return; high = 1e9; double less = 0.05; var all = Houses(w, b, seed); foreach (var q in all) if (q.Kit != null) { var t = HouseKit.Kits[q.Kit.Of]; high = Math.Min(high, (all.Count > 1 ? Math.Min(t.Solid, t.Beside) : t.Solid) * q.Kit.Sz); less = Math.Max(less, t.Inside * Math.Max(q.Kit.Sx, q.Kit.Sd)); } else { high = Math.Min(high, q.Top - (q.Kind == Kind.Terrace ? High : 0)); if (q.Kind == Kind.Corner) less = Math.Max(less, Cut(q.B) * 0.5); } hw = Math.Max(0.1, hw - less); hd = Math.Max(0.1, hd - less);
        }
        static double Cut(Building b) => Math.Min(2.2, Math.Min(b.W, b.D) * 0.55);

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
            public SurfaceSet S; public Building B; bool Plain => B.Behind || StreetKit.Light; // the back rows are only seen from above and from afar, and phones do with less: no brush lines, no undersides
            double Wx(double a, double c) => B.X + B.Ux * a - B.Uy * c; double Wy(double a, double c) => B.Y + B.Uy * a + B.Ux * c;
            int P(MeshLists m, double a, double c, double z, double u, double v, uint col) => m.Vert(Wx(a, c), Wy(a, c), z, u, v, col);
            /// <summary>Walls from z0 to z1. Edges are lighter, as a brush would do it. foot, head: how dark it is at the bottom and under the top, 0 to 1.</summary>
            public void Walls(Plan p, double z0, double z1, uint col, double foot = 0, double head = 0)
            {
                var m = S.On("wall2"); double run = 0; int before = -1; var rows = new List<(double Z, double Dark, double Lit)> { (z0, foot, 0.95) }; if (foot > 0 && !Plain && z1 - z0 > 3) rows.Add((z0 + 1.6, 0, 0.98)); if (head > 0 && !Plain && z1 - z0 > 2.5) rows.Add((z1 - 1.1, 0, 1)); rows.Add((z1, head, 1.03));
                for (int i = 0; i < p.N; i++)
                {
                    int n = (i + 1) % p.N; double l = Math.Sqrt((p.A[n] - p.A[i]) * (p.A[n] - p.A[i]) + (p.C[n] - p.C[i]) * (p.C[n] - p.C[i])), u0 = run / 8, u1 = (run + l) / 8; run += l; uint c = col; bool on = p.Part[i] == 1 && before >= 0; int o = on ? before : m.Count; // a round corner is one smooth piece
                    if (p.Part[i] == 0 && l > 1.5 && !Plain && z1 - z0 > 1)
                    {   // straight: a light line down both ends, then the wall between them
                        const double line = 0.09; for (int side = 0; side < 3; side++)
                        {
                            double t0 = side == 0 ? 0 : side == 1 ? line / l : 1 - line / l, t1 = side == 0 ? line / l : side == 1 ? 1 - line / l : 1; uint paint = side == 1 ? col : Mix(col, White, 0.45); int q = m.Count; foreach (double t in new[] { t0, t1 }) foreach (var r in rows) P(m, p.A[i] + (p.A[n] - p.A[i]) * t, p.C[i] + (p.C[n] - p.C[i]) * t, r.Z, u0 + (u1 - u0) * t, r.Z / 8, ModelMaker.Shade(paint, r.Lit) & 0xFFFFFF00 | (uint)(255 * (1 - r.Dark)));
                            for (int k = 0; k + 1 < rows.Count; k++) m.Quad(q + k, q + rows.Count + k, q + rows.Count + k + 1, q + k + 1);
                        }
                        before = -1; continue;
                    }
                    if (!on) foreach (var r in rows) P(m, p.A[i], p.C[i], r.Z, u0, r.Z / 8, ModelMaker.Shade(c, r.Lit) & 0xFFFFFF00 | (uint)(255 * (1 - r.Dark)));
                    int e = m.Count; foreach (var r in rows) P(m, p.A[n], p.C[n], r.Z, u1, r.Z / 8, ModelMaker.Shade(c, r.Lit) & 0xFFFFFF00 | (uint)(255 * (1 - r.Dark)));
                    for (int k = 0; k + 1 < rows.Count; k++) m.Quad(o + k, e + k, e + k + 1, o + k + 1); before = p.Part[i] == 1 ? e : -1;
                }
            }
            /// <summary>A ledge or slab round a plan, from the wall out to "by". Its lower side is only built where you can look up at it.</summary>
            public void Ledge(Plan p, double by, double z0, double z1, uint col, double inside = 0.05)
            {
                var m = S.On("wall2"); Plan o = p.Wider(by), i = inside > 0 ? p.Wider(-inside) : p; uint low = ModelMaker.Shade(col, 0.78) & 0xFFFFFF00 | 0xD0; bool up = z0 > 3 && z0 < 8 && by > 0.15 && !Plain, down = true;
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
                int P(double a, double o, double z, double s, double t) => m.Vert(X + Dx * a + Dy * o, Y + Dy * a - Dx * o, z, s, t, col); int q = P(at - half, off, z0, u1, v0); P(at - half, off + lean, z1, u1, v1); P(at + half, off + lean, z1, u0, v1); P(at + half, off, z0, u0, v0); m.Quad(q, q + 3, q + 2, q + 1); // the order of the corners says which side is outside; a wall the wrong way round shades itself
            }
        }
        static double[] Corners(double r) => new[] { r, r, r, r };
        /// <summary>The corner that stands nearest a road.</summary>
        static int Street(World w, Building b)
        { int best = 0; double near = 1e9; for (int k = 0; k < 4; k++) { double a = k == 0 || k == 3 ? -b.W : b.W, c = k < 2 ? -b.D : b.D, g = w.RoadGap(b.X + (b.Ux * a - b.Uy * c) * 1.15, b.Y + (b.Uy * a + b.Ux * c) * 1.15, out _); if (g < near) { near = g; best = k; } } return best; }
        static Plan Box(Building b, double less = 0) => Plan.Box(b.W - less, b.D - less, Corners(0));
        /// <summary>A rectangle with one corner cut off straight.</summary>
        static Plan Clipped(Building b, int corner, double cut)
        {
            var a = new List<double>(); var c = new List<double>(); int[] nx = { 0, 1, 0, -1 }, ny = { -1, 0, 1, 0 };
            for (int k = 0; k < 4; k++) { double x = k == 0 || k == 3 ? -b.W : b.W, y = k < 2 ? -b.D : b.D; int p = (k + 3) % 4; if (k != corner) { a.Add(x); c.Add(y); continue; } bool flat = k % 2 == 0; a.Add(flat ? x : x - Math.Sign(x) * cut); c.Add(flat ? y - Math.Sign(y) * cut : y); a.Add(flat ? x - Math.Sign(x) * cut : x); c.Add(flat ? y : y - Math.Sign(y) * cut); }
            return new Plan { A = a.ToArray(), C = c.ToArray(), Part = new int[a.Count] };
        }
        static uint Glint(int id) => ModelMaker.Shade(White, 0.86 + 0.14 * Rnd(id)); // every window a little different; the lamps at night follow it too
        static uint Cap(uint col) => Mix(col, 0xFFF4E0FF, 0.62);

        // ---- walls, floors, windows and roofs: always there ----
        /// <summary>Builds the walls and the roofs of a building of the trial streets.</summary>
        public static void Raise(World w, SurfaceSet set, Building b, int seed)
        {
            bool foot = !b.Behind || w.RoadGap(b.X, b.Y, out _) < Math.Max(b.W, b.D) + 9; foreach (var h in Houses(w, b, seed)) if (h.Kit == null) Raise(w, set, h, foot);
        }
        static void Raise(World w, SurfaceSet set, House h, bool foot)
        {
            var b = h.B; int id = h.Seed; var m = new Mason { S = set, B = b }; uint col = h.Col, cap = Cap(col), low = Mix(col, 0xCDBBA4FF, 0.3); var box = Box(b); bool back = b.Behind;
            if (h.Kind == Kind.Yard) { Walled(w, m, h, foot); return; }
            m.Walls(box, 0, Ground, low, foot ? 0.6 : 0, 0); if (foot && !back && !StreetKit.Light) m.Ledge(box, 0.05, 0, 0.4, Mix(col, Maroon, 0.6));
            for (int i = 0; i < box.N; i++) { var f = m.On(box, i); if (!back && f.Gap(w, 2) < 22) Shutters(f, b); else if (back && !Faced(f)) for (int j = 0; j < f.Bays; j++) f.Pane((j + id) % 3 == 0 ? 6 : Pick(id + j + i, 3), (j + 0.5) * f.L / f.Bays, 0.6, (j + id) % 3 == 0 ? 0.05 : 1, 2.3, Glint(id + j)); }
            if (h.Kind == Kind.Shop)
            {   // one floor: a low wall round an iron roof that lies behind it
                m.Walls(box, Ground, Ground + 0.75, col); m.Ledge(box, 0.1, Ground + 0.7, Ground + 0.88, cap, 0.16); Flat(set, b, Ground + 0.42, Ground + 0.12, id); return;
            }
            var up = h.Kind == Kind.Corner ? Clipped(b, Street(w, b), Cut(b)) : box; double top = h.Top; int floors = h.Floors - 1, full = h.Kind == Kind.Terrace ? floors - 1 : floors; double z1 = Ground + full * High;
            m.Walls(up, Ground, z1, col, 0, h.Kind == Kind.Swahili ? 0.5 : 0); if (!back || h.Kind == Kind.Corner) m.Ledge(box, back ? 0.12 : 0.3, Ground - 0.14, Ground + 0.1, cap, h.Kind == Kind.Corner ? Cut(b) : 0.05); Windows(m, up, 0, full, id, h.Kind);
            if (h.Kind == Kind.Swahili) { Sloped(set, b, top, id, 0.75); return; }
            if (!back) for (int g = 1; g < full; g++) if (h.Kind == Kind.Corner || id % 2 == 0 && !StreetKit.Light) m.Ledge(up, 0.08, Ground + g * High - 0.1, Ground + g * High + 0.12, cap);
            m.Lid(up, z1, White); m.Walls(up, z1, z1 + 0.7, col); m.Ledge(up, 0.12, z1 + 0.65, z1 + 0.84, cap, 0.18);
            if (h.Kind == Kind.Terrace)
            {   // the top floor covers only a part, the rest is a terrace
                bool wide = b.W > b.D; double cut = 0.42 * (Rnd(id + 7) < 0.5 ? 1 : -1); var part = Sub(b, wide ? cut * b.W : 0, wide ? 0 : cut * b.D, wide ? b.W * (1 - Math.Abs(cut)) : b.W, wide ? b.D : b.D * (1 - Math.Abs(cut))); var o = new Mason { S = set, B = part }; var small = Box(part, 0.12); uint other = Mix(col, 0xFFF0D8FF, 0.18); o.Walls(small, z1, top, other); Windows(o, small, full, full + 1, id + 5, Kind.Flats); o.Lid(small, top, White); o.Walls(small, top, top + 0.45, other); o.Ledge(small, 0.12, top + 0.4, top + 0.58, cap, 0.16); return;
            }
            if (Math.Min(b.W, b.D) > 2.2)
            {   // the little house on the roof where the stairs come up
                double hw = Math.Min(1.6, b.W * 0.42), hd = Math.Min(1.3, b.D * 0.42), a = (Rnd(id + 81) < 0.5 ? -1 : 1) * (b.W - hw - 0.35), c = (Rnd(id + 82) < 0.5 ? -1 : 1) * (b.D - hd - 0.35); if (h.Kind == Kind.Corner) { int k = Street(w, b); a = (k == 0 || k == 3 ? 1 : -1) * Math.Abs(a); c = (k < 2 ? 1 : -1) * Math.Abs(c); }
                var o = new Mason { S = set, B = Sub(b, a, c, hw, hd) }; var hut = Plan.Box(hw, hd, Corners(0)); o.Walls(hut, top, top + 2.3, Mix(col, 0xFFF0D8FF, 0.12), 0.4, 0); if (!StreetKit.Light) o.Ledge(hut, 0.2, top + 2.22, top + 2.42, cap); o.Lid(hut, top + 2.42, White); o.On(hut, c > 0 ? 0 : 2).Pane(6, hw, 0.45, top + 0.05, top + 1.9);
            }
        }
        static Building Sub(Building b, double a, double c, double hw, double hd) => new Building { X = b.X + b.Ux * a - b.Uy * c, Y = b.Y + b.Uy * a + b.Ux * c, Ux = b.Ux, Uy = b.Uy, W = hw, D = hd, H = b.H, Style = b.Style, Behind = b.Behind };
        /// <summary>A wall round bare earth, with a gate to the street and a small room in one corner. The tree is in Dress.</summary>
        static void Walled(World w, Mason m, House h, bool foot)
        {
            var b = h.B; var box = Box(b); uint col = Mix(h.Col, 0xD9C7ABFF, 0.55), cap = Cap(col); m.Walls(box, 0, b.H, col, foot ? 0.6 : 0, 0); m.Ledge(box, 0.09, b.H - 0.04, b.H + 0.12, cap, 0.16); m.Lid(box, 0.07, Earth, "wall2");
            int best = 0; double near = 1e9; for (int i = 0; i < 4; i++) { double g = m.On(box, i).Gap(w, 2); if (g < near) { near = g; best = i; } } var f = m.On(box, best); f.Pane(9, f.L * (0.3 + 0.4 * Rnd(h.Seed + 3)), Math.Min(1.2, f.L * 0.3), 0.05, b.H - 0.1, White, 0.04);
            if (Math.Min(b.W, b.D) < 3) return; double hw = b.W * 0.4, hd = b.D * 0.38, a = (Rnd(h.Seed + 5) < 0.5 ? -1 : 1) * (b.W - hw), c = (best == 0 ? 1 : best == 2 ? -1 : Rnd(h.Seed + 6) < 0.5 ? 1 : -1) * (b.D - hd); var part = Sub(b, a, c, hw, hd); part.H = 2.7; var o = new Mason { S = m.S, B = part }; var room = Box(part, 0.02); o.Walls(room, 0, 2.7, h.Col, 0.5, 0.3); for (int i = 0; i < 4; i++) { var q = o.On(room, i); q.Pane(i % 2 == 0 ? 6 : 1, q.L / 2, 0.45, i % 2 == 0 ? 0.08 : 1, 2.05, Glint(h.Seed + i)); } Sloped(m.S, part, 2.7, h.Seed + 9, 0.35);
        }
        /// <summary>One slope of iron sheets, laid in strips of different age. at(a, t): the place a metres along the edge and t of the way up; high(a): how far up the slope goes there.</summary>
        static void Slope(SurfaceSet set, Func<double, double, double[]> at, Func<double, double> high, double half, double length, int seed)
        {
            int n = Math.Max(2, (int)Math.Round(2 * half / 1.5)); int age = Pick(seed, 3); for (int j = 0; j < n; j++)
            {
                double a0 = -half + 2 * half * j / n, a1 = -half + 2 * half * (j + 1) / n, r = Rnd(seed + j * 7); int k = r < 0.6 ? (age == 2 ? 3 + Pick(seed + j, 3) : Pick(seed + j, 3)) : Pick(seed + j * 3 + 1, 6); var m = set.On(k < 3 ? "rust" : "iron"); uint col = ModelMaker.Shade(Sheets[k], 0.9 + 0.1 * Rnd(seed + j * 11));
                void Strip(double b0, double b1) { double h0 = high(b0), h1 = high(b1); int P(double a, double t) { var q = at(a, t); return m.Vert(q[0], q[1], q[2], a * 0.25, t * length * 0.25, col); } m.Quad(P(b0, 0), P(b1, 0), P(b1, h1), P(b0, h0)); }
                if (a0 < 0 && a1 > 0) { Strip(a0, 0); Strip(0, a1); } else Strip(a0, a1);
            }
        }
        /// <summary>A roof that slopes to all four sides and hangs over the walls.</summary>
        static void Sloped(SurfaceSet set, Building b, double z, int seed, double over)
        {
            bool turn = b.W < b.D; double L = (turn ? b.D : b.W) + over, S = (turn ? b.W : b.D) + over, ridge = Math.Max(0, L - S * 0.95), rise = 0.35 + S * 0.42, z0 = z - 0.12, ux = turn ? -b.Uy : b.Ux, uy = turn ? b.Ux : b.Uy, slope = Math.Sqrt(S * S + rise * rise);
            double[] W(double a, double c, double q) => new[] { b.X + ux * a - uy * c, b.Y + uy * a + ux * c, q };
            foreach (int e in new[] { -1, 1 })
            {
                Slope(set, (a, t) => W(a, e * S * (1 - t), z0 + rise * t), a => Math.Min(1, (L - Math.Abs(a)) / (L - ridge)), L, slope, seed + e + 2); Slope(set, (a, t) => W(e * (L - (L - ridge) * t), a, z0 + rise * t), a => 1 - Math.Abs(a) / S, S, slope, seed + e + 40);
                var p = new ModelMaker(set.On("paint")).Place(b.X, b.Y, ux, uy); uint cap = Matt(ModelMaker.Shade(Sheets[Pick(seed, 3)], 0.72)), board = Matt(0x6E4A38FF); if (b.Behind || StreetKit.Light) continue; foreach (int f in new[] { -1, 1 }) p.Bar(e * L, f * S, z0 + 0.05, e * ridge, 0, z0 + rise + 0.05, 0.1, cap); p.Box(-L, L, 0.04, z0 - 0.16, z0 + 0.03, board, x: e * S); p.Slab(e * L, 0, 0.04, S, z0 - 0.16, z0 + 0.03, board);
                if (e > 0 && ridge > 0) p.Bar(-ridge, 0, z0 + rise + 0.05, ridge, 0, z0 + rise + 0.05, 0.12, cap);
            }
        }
        /// <summary>A nearly flat iron roof, z0 at one side and z1 at the other.</summary>
        static void Flat(SurfaceSet set, Building b, double z0, double z1, int seed) => Slope(set, (a, t) => new[] { b.X + b.Ux * a - b.Uy * b.D * (2 * t - 1), b.Y + b.Uy * a + b.Ux * b.D * (2 * t - 1), z0 + (z1 - z0) * t }, a => 1, b.W, 2 * b.D, seed);

        /// <summary>A shutter in every shop bay. Open shops get their goods in front of it from StreetKit.</summary>
        static void Shutters(Face f, Building b) { double bay = f.L / f.Bays, k = bay / TownMesh.Floor; for (int j = 0; j < f.Bays; j++) f.Pane(15, (j + 0.5) * bay, 1.28 * k, 0.15, Math.Min(2.5, b.H - 0.3)); }
        /// <summary>Whether this window is a door to a balcony.</summary>
        static bool Door(Kind kind, int i, int bays, int seed) => kind != Kind.Swahili && bays > 1 && (i + seed) % 2 == 0;
        /// <summary>Does another house stand right before this wall? Then its windows are not worth drawing. That is also so between two houses of one row.</summary>
        static bool Faced(Face f) => TownMesh.Built(town, f.X + f.Dx * f.L / 2 + f.Dy * 1.2, f.Y + f.Dy * f.L / 2 - f.Dx * 1.2);
        static void Windows(Mason m, Plan p, int from, int to, int seed, Kind kind)
        {
            for (int i = 0; i < p.N; i++)
            {
                var f = m.On(p, i); int bays = f.Bays; double bay = f.L / bays; if (f.L < 1.3 || Faced(f)) continue; for (int g = from; g < to; g++) for (int j = 0; j < bays; j++)
                {
                    int id = seed * 7 + g * 31 + j * 5 + i * 3; double at = (j + 0.5) * bay, z = Ground + g * High, half = Math.Min(0.8, bay * 0.3); if (kind == Kind.Swahili) f.Pane(7, at, half * 0.85, z + 0.75, z + 2.25, Glint(id)); else if (Door(kind, j, bays, seed)) f.Pane(Rnd(id) < 0.6 ? 4 : 5, at, half, z + 0.12, z + 2.25, Glint(id)); else f.Pane(kind == Kind.Corner && f.L < 4 ? 3 : Pick(id + 1, 3), at, kind == Kind.Corner && f.L < 4 ? f.L * 0.34 : half, z + 0.9, z + 2.25, Glint(id));
                }
            }
        }

        // ---- what stands out from the walls and on the roofs: only near the camera ----
        /// <summary>Balconies, window sills, coolers, plants, awnings, tanks, dishes, and the tree in a yard.</summary>
        public static void Dress(World w, SurfaceSet s, Building b, int seed) { foreach (var h in Houses(w, b, seed)) if (h.Kit == null) Dress(w, s, h); }
        static void Dress(World w, SurfaceSet s, House h)
        {
            var b = h.B; int id0 = h.Seed; var m = new Mason { S = s, B = b }; var box = Box(b); uint cap = Matt(Cap(h.Col)), wall = Matt(h.Col), rail = id0 % 3 == 0 ? 0x4A3B3AD0u : 0x34403FD0u; bool swahili = h.Kind == Kind.Swahili;
            if (h.Kind == Kind.Yard)
            {
                double a = (Rnd(id0 + 5) < 0.5 ? 1 : -1) * b.W * 0.35, c = (Rnd(id0 + 8) - 0.5) * b.D * 0.4; Models.Leafy(s, b.X + b.Ux * a - b.Uy * c, b.Y + b.Uy * a + b.Ux * c, Math.Min(2.6, Math.Min(b.W, b.D) * 0.8), id0); if (b.W > 3) { var line = new ModelMaker(s.On("paint")).Place(b.X, b.Y, b.Ux, b.Uy); double y = b.D * 0.72; foreach (int e in new[] { -1, 1 }) line.Rod(-y, e * b.W * 0.7, 0, -y, e * b.W * 0.7, 1.9, 0.04, 0.04, 0x6B5A48D0, 5); line.Bar(-b.W * 0.7, -y, 1.8, b.W * 0.7, -y, 1.8, 0.012, 0xE8E4DCD0); StreetKit.Washing(s, b.X + b.Uy * y, b.Y - b.Ux * y, b.Ux, b.Uy, b.W * 0.6, 0, 1.8, id0); } return;
            }
            if (!b.Behind)
            {
                for (int i = 0; i < box.N; i++)
                {
                    var f = m.On(box, i); if (f.Gap(w, 2) > 11 || Faced(f)) continue; bool room = f.Gap(w, 0.9) > 0.4; double bay = f.L / f.Bays; if (Rnd(id0 * 11 + i) < 0.75) s.On("pool").Rect(f.X + f.Dx * f.L / 2 + f.Dy * 1.6, f.Y + f.Dy * f.L / 2 - f.Dx * 1.6, f.Dx, f.Dy, f.L * 0.55, 3.4, 0.05, 0xC08850FF);
                    if (room) f.On("wall2", f.L / 2, 0.12).Box(-f.L / 2 - 0.2, f.L / 2 + 0.2, 0.32, 0, 0.17, 0xD9CDBBFF, x: -0.32);
                    if (h.Kind == Kind.Shop || Rnd(id0 + i * 3) < 0.35) Tin(f, id0 + i); else for (int j = 0; j < f.Bays; j++) { double q = Rnd(id0 * 5 + i * 13 + j); if (q > 0.3) Awning(f, (j + 0.5) * bay, bay * 0.46, 1.1 + q * 0.5, (id0 + i) % 2 == 0 ? 14 : 13, false); }
                }
                var up = h.Kind == Kind.Corner ? Clipped(b, Street(w, b), Cut(b)) : box; int full = h.Kind == Kind.Terrace ? h.Floors - 2 : h.Floors - 1, most = StreetKit.Light ? 4 : 7; for (int i = 0; i < up.N; i++)
                {
                    var f = m.On(up, i); if (f.L < 1.3 || f.Gap(w, 2) > (StreetKit.Light ? 9 : 14) || Faced(f)) continue; int bays = f.Bays; double bay = f.L / bays; for (int g = 0; g < full && g < most; g++) for (int j = 0; j < bays; j++)
                    {
                        int id = id0 * 7 + g * 31 + j * 5 + i * 3; bool big = h.Kind == Kind.Corner && f.L < 4; double at = (j + 0.5) * bay, z = Ground + g * High, half = big ? f.L * 0.34 : Math.Min(0.8, bay * 0.3), r = Rnd(id + 9); var p = f.On("paint", at);
                        if (swahili) { p.Box(-half - 0.1, half + 0.1, 0.12, z + 0.62, z + 0.75, 0x6E4A38D8); continue; }
                        if (Door(h.Kind, j, bays, id0)) { Balcony(f, at, bay * 0.45, z, cap, wall, rail, id, id0 % 5 == 0); if (g == full - 1) p.Box(-bay * 0.47, bay * 0.47, 0.55, z + 2.5, z + 2.62, cap, x: -0.5); continue; }
                        Frame(p, half, z + 0.9, z + 2.25, cap, r < (StreetKit.Light ? 0.45 : 0.7)); if (r > (StreetKit.Light ? 0.94 : 0.86)) Pots(f, at, z + 0.93, id, 0.3); if (r > 0.25 && r < 0.55 && !big) Cooler(f, at + half + 0.55, z + 0.4);
                    }
                    if (swahili && f.L > 4 && f.Gap(w, 2) < 8) Veranda(f, id0 + i);
                }
            }
            if (h.Kind == Kind.Shop || swahili) return; Up(w, s, h);
        }
        /// <summary>A shade of iron sheets along the whole front of a shop, on thin posts.</summary>
        static void Tin(Face f, int id)
        {
            int n = Math.Max(1, (int)Math.Round(f.L / 1.7)); double e = f.L / n, deep = 1.35; int age = Pick(id, 2) * 3; for (int j = 0; j < n; j++) { int k = Rnd(id + j * 5) < 0.75 ? age + Pick(id + j, 3) : Pick(id + j * 3, 6); f.On(k < 3 ? "rust" : "iron", (j + 0.5) * e, 0.4).Sheet(-e / 2, e / 2, -0.05, 2.72, -deep, 2.3 + 0.03 * (j % 2), 0.05, ModelMaker.Shade(Sheets[k], 0.95)); }
            for (int j = 0; j <= n; j += 2) f.On("paint", Math.Max(0.1, Math.Min(f.L - 0.1, j * e))).Bar(0, -deep + 0.08, 0, 0, -deep + 0.08, 2.32, 0.045, 0x6B4A38D0);
        }
        /// <summary>A wooden balcony with posts and its own small roof, on the first floor of a Swahili house.</summary>
        static void Veranda(Face f, int id)
        {
            double half = Math.Min(f.L * 0.3, 2.2), at = f.L * (0.35 + 0.3 * Rnd(id)), z = Ground, deep = 1.05; const uint wood = 0x70462FD0; var p = f.On("paint", at); p.Box(-half, half, deep / 2, z - 0.06, z + 0.1, 0x5E3B29D0, x: -deep / 2); p.Box(-half, half, 0.05, z + 0.85, z + 0.94, wood, x: -deep + 0.05); int n = Math.Max(4, (int)(half * 2 / (StreetKit.Light ? 0.5 : 0.25)));
            for (int k = 0; k <= n; k++) p.Box(-half + 2 * half * k / n - 0.03, -half + 2 * half * k / n + 0.03, 0.03, z + 0.1, z + 0.86, wood, x: -deep + 0.05); foreach (int e in new[] { -1, 1 }) { p.Box(e * (half - 0.05) - 0.06, e * (half - 0.05) + 0.06, 0.06, z + 0.1, z + 2.3, wood, x: -deep + 0.07); p.Box(e * (half - 0.05) - 0.03, e * (half - 0.05) + 0.03, deep / 2, z + 0.85, z + 0.94, wood, x: -deep / 2); p.Bar(e * (half - 0.1), 0, z - 0.7, e * (half - 0.1), -deep + 0.1, z - 0.06, 0.05, wood); }
            int k2 = Pick(id, 3); f.On("rust", at, 0.4).Sheet(-half - 0.25, half + 0.25, -0.05, z + 2.75, -deep - 0.3, z + 2.28, 0.05, Sheets[k2]);
        }
        /// <summary>On a flat roof: a water tank on legs, dishes, a cooler, plants, washing on a line.</summary>
        static void Up(World w, SurfaceSet s, House h)
        {
            var b = h.B; int id = h.Seed; double z = h.Kind == Kind.Terrace ? h.Top - High : h.Top, W = b.W - 0.9, D = b.D - 0.9; if (W < 0.6 || D < 0.6) return; var p = new ModelMaker(s.On("paint")).Place(b.X, b.Y, b.Ux, b.Uy); const uint steel = 0x8A8684D0;
            if (h.Kind != Kind.Terrace && Rnd(id + 17) < 0.75)
            {
                double y = (Rnd(id + 83) - 0.5) * W, x = (Rnd(id + 84) - 0.5) * D; uint tank = Rnd(id + 85) < 0.3 ? 0x3F78A6D0u : 0x2E3036D0u; foreach (int e in new[] { -1, 1 }) p.Slab(y, x + e * 0.5, 0.65, 0.08, z, z + 0.5, 0xB8AE9ED8); p.Rod(x, y, z + 0.5, x, y, z + 1.85, 0.72, 0.72, tank, 12); p.Rod(x, y, z + 1.85, x, y, z + 2.1, 0.72, 0.25, tank, 12, true); for (int k = 0; k < 3 && !StreetKit.Light; k++) p.Rod(x, y, z + 0.7 + k * 0.4, x, y, z + 0.78 + k * 0.4, 0.76, 0.76, ModelMaker.Shade(tank, 1.3), 12);
            }
            for (int k = 0; k < 2; k++) if (Rnd(id + 90 + k) < 0.6)
            {   // a dish that looks up to the north
                double y = (Rnd(id + 91 + k * 5) - 0.5) * 2 * W, x = (Rnd(id + 92 + k * 5) - 0.5) * 2 * D; p.Bar(y, x, z, y, x, z + 0.8, 0.04, steel); p.Rod(x, y, z + 0.8, x + 0.12, y + 0.12, z + 0.95, 0.1, 0.55, 0xE9E6DFD0, 10); p.Bar(y, x, z + 0.85, y + 0.3, x + 0.3, z + 1.2, 0.02, steel);
            }
            var top = new Mason { S = s, B = b }; var box = Box(b, 0.5); for (int i = 0; i < 4; i++) { var f = top.On(box, i); if (Rnd(id + i * 9) > (StreetKit.Light ? 0.15 : 0.45)) continue; for (double at = 0.8; at < f.L - 0.8 && at < 5; at += 1.1) Pots(f, at, z + 0.05, id + (int)(at * 7), -0.1); }
            if (Rnd(id + 95) < 0.4 && W > 1.6) { double x = (Rnd(id + 96) - 0.5) * D; foreach (int e in new[] { -1, 1 }) p.Bar(e * W * 0.8, x, z, e * W * 0.8, x, z + 1.7, 0.03, steel); p.Bar(-W * 0.8, x, z + 1.65, W * 0.8, x, z + 1.65, 0.012, 0xE8E4DCD0); StreetKit.Washing(s, b.X - b.Uy * x, b.Y + b.Ux * x, b.Ux, b.Uy, W * 0.75, 0, z + 1.65, id); }
        }
        /// <summary>A light surround that stands out, so that the glass seems to lie behind it; a sill, and often a shelf above against the sun.</summary>
        static void Frame(ModelMaker p, double half, double z0, double z1, uint col, bool shelf)
        {
            if (!StreetKit.Light) p.Box(-half - 0.16, half + 0.16, 0.2, z0 - 0.13, z0, col); else
            {   // for phones the surround is flat
                double w = half + 0.11; void Strip(double y0, double y1, double a, double b) { int v = p.V(-0.035, y0, a, col); p.V(-0.035, y0, b, col); p.V(-0.035, y1, b, col); p.V(-0.035, y1, a, col); p.Mesh.Quad(v, v + 1, v + 2, v + 3); }
                Strip(-w, w, z0 - 0.13, z0); Strip(-w, -half, z0, z1 + 0.11); Strip(half, w, z0, z1 + 0.11); if (shelf) p.Box(-half - 0.25, half + 0.25, 0.48, z1 + 0.02, z1 + 0.13, col); else Strip(-half, half, z1, z1 + 0.11); return;
            }
            foreach (int e in new[] { -1, 1 }) p.Box(e * (half + 0.05) - 0.06, e * (half + 0.05) + 0.06, 0.1, z0, z1, col); p.Box(-half - 0.11, half + 0.11, 0.1, z1, z1 + 0.11, col); if (shelf) p.Box(-half - 0.25, half + 0.25, 0.48, z1 + 0.11, z1 + 0.21, col);
        }
        static void Bars(ModelMaker p, double y0, double y1, double x, double z, uint col, bool all)
        {   // thin upright bars and a hand rail
            p.Box(y0, y1, 0.035, z + 0.92, z + 0.99, col, x: x); p.Box(y0, y1, 0.02, z + 0.1, z + 0.14, col, x: x); int n = Math.Max(2, (int)((y1 - y0) / (all ? 0.17 : 0.45))); for (int k = 0; k <= n; k++) { double y = y0 + (y1 - y0) * k / n; int v = p.V(x, y - 0.018, z + 0.1, col); p.V(x, y - 0.018, z + 0.94, col); p.V(x, y + 0.018, z + 0.94, col); p.V(x, y + 0.018, z + 0.1, col); p.Mesh.Quad(v, v + 1, v + 2, v + 3); }
        }
        static void Balcony(Face f, double at, double half, double z, uint slab, uint wall, uint rail, int id, bool solid)
        {
            const double deep = 1.0; var p = f.On("paint", at); p.Box(-half, half, deep / 2, z - 0.04, z + 0.12, slab, x: -deep / 2); if (solid) { p.Box(-half, half, 0.05, z + 0.12, z + 0.95, wall, x: -deep + 0.05); foreach (int e in new[] { -1, 1 }) p.Box(e * half - 0.05, e * half + 0.05, deep / 2, z + 0.12, z + 0.95, wall, x: -deep / 2); p.Box(-half - 0.05, half + 0.05, 0.1, z + 0.95, z + 1.03, slab, x: -deep + 0.05); }
            else { Bars(p, -half, half, -deep + 0.05, z, rail, !StreetKit.Light); foreach (int e in new[] { -1, 1 }) { p.Bar(e * half, -deep + 0.05, z + 0.95, e * half, 0, z + 0.95, 0.03, rail); for (int k = 1; k < 4 && !StreetKit.Light; k++) p.Bar(e * half, -k * deep / 4, z + 0.1, e * half, -k * deep / 4, z + 0.95, 0.018, rail); } }
            double r = Rnd(id + 21); if (r < 0.4) { if (!solid) Pots(f, at - half * 0.4, z + 0.12, id, deep - 0.35); } else if (r < 0.62) StreetKit.Washing(f.S, f.X + f.Dx * at, f.Y + f.Dy * at, f.Dx, f.Dy, half * 0.8, deep + 0.02, z + 1, id); if (r > 0.55) Cooler(f, at + half * 0.62, z + 1.75);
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
            uint tone = i % 3 == 0 ? 0xFFF2C0FFu : i % 3 == 1 ? 0xFFEFCCFFu : 0xE8E8C8FFu; for (int k = 0; k < clouds; k++)
            {
                double a = k * 2.39996 + i, far = k == 0 ? 0 : 0.62 + 0.14 * Rnd(i * 7 + k), up = k == 0 ? 0.95 : 0.28 + 0.5 * Rnd(i * 11 + k * 3), q = size * (k == 0 ? 0.6 : 0.46 + 0.12 * Rnd(i + k * 5)), cx = x + Math.Cos(a) * size * far, cy = y + Math.Sin(a) * size * far, cz = h + size * up; m.Rod(bx, by, h * 0.72, (cy - y) * 0.75, (cx - x) * 0.75, cz - q * 0.3, 0.12, 0.05, White, 5); // branches: the maker counts x across and y along
                var mid = new[] { cx * 0.75 + x * 0.25, cy * 0.75 + y * 0.25, cz - q * 0.35 }; int n = k == 0 ? 12 : 9; for (int j = 0; j < n; j++)
                {
                    double t = (j + 0.5) / n, nz = 1 - 1.7 * t, side = Math.Sqrt(Math.Max(0, 1 - nz * nz)), b = j * 2.39996 + i + k, nx = Math.Cos(b) * side, ny = Math.Sin(b) * side, S = q * (0.62 + 0.14 * Rnd(j * 7 + i + k)), turn = Rnd(j * 3 + i + k) * 6.28, ct = Math.Cos(turn), st = Math.Sin(turn), ex = -Math.Sin(b), ey = Math.Cos(b), fx = -Math.Cos(b) * nz, fy = -Math.Sin(b) * nz, fz = side, tip = 0.5 * (Rnd(j + k * 5 + i) - 0.5);
                    var c = new[] { cx + nx * q * 0.62, cy + ny * q * 0.62, cz + nz * q * 0.5 }; double[] A = { (ex * ct + fx * st + nx * tip) * S, (ey * ct + fy * st + ny * tip) * S, (fz * st + nz * tip) * S }, B = { (fx * ct - ex * st - nx * tip) * S, (fy * ct - ey * st - ny * tip) * S, (fz * ct - nz * tip) * S };
                    double light = 0.6 + 0.4 * Math.Pow((nz + 0.7) / 1.7, 0.9) * (0.75 + 0.25 * up); card(leaf, c, mid, A, B, Mix(ModelMaker.Shade(0x9CBCA8FF, 0.8), tone, light));
                }
            }
        }
    }
}
