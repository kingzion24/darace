using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>Meshes sorted by the surface they are made of (a picture in Resources/Surfaces).</summary>
    public class SurfaceSet : Dictionary<string, MeshLists> { /// <summary>What the next thing stands on: a slope, or its own level floor. Light on the ground always follows the ground.</summary>
        public readonly Footing Foot; readonly Footing ground; public SurfaceSet(World w = null) { if (w != null) { Foot = new Footing(w); ground = new Footing(w); } }
        public MeshLists On(string surface) { if (!TryGetValue(surface, out var m)) { this[surface] = m = new MeshLists(surface == "pool" || surface == "contact" ? ground : Foot); if (surface != "contact" && ground != null) m.Edges = () => On("contact"); } return m; } }

    /// <summary>The soft dark edges where things stand on the ground, so that they look planted and not laid on top. Flat shapes just over the ground, drawn by Contact.shader. Only for the picture.</summary>
    public static class Contact
    {
        const double Up = 0.02; static uint Dark(double k) => 0xFFFFFF00u | (uint)(255 * Math.Min(1, k));
        /// <summary>Round something with a rectangular foot: its middle, which way it looks, half its length and width, how far the edge reaches, and how dark it is (0 to 1).</summary>
        public static void Box(MeshLists m, double x, double y, double ux, double uy, double hl, double hw, double reach, double dark, bool filled = false)
        {
            uint c = Dark(dark); int P(double a, double b, double k) => m.Vert(x + ux * a - uy * b, y + uy * a + ux * b, Up, k, 0, c); int o = m.Count; const double cut = 0.7071;
            for (int k = 0; k < 4; k++) { double a = k == 0 || k == 3 ? 1 : -1, b = k < 2 ? 1 : -1; P(a * hl, b * hw, 1); bool turn = a * b > 0; P(a * (hl + (turn ? reach : 0)), b * (hw + (turn ? 0 : reach)), 0); P(a * (hl + reach * cut), b * (hw + reach * cut), 0); P(a * (hl + (turn ? 0 : reach)), b * (hw + (turn ? reach : 0)), 0); }
            for (int k = 0; k < 4; k++) { int a = o + 4 * k, b = o + 4 * ((k + 1) % 4); m.Tri.Add(a); m.Tri.Add(a + 1); m.Tri.Add(a + 2); m.Tri.Add(a); m.Tri.Add(a + 2); m.Tri.Add(a + 3); m.Quad(a, a + 3, b + 1, b); }
            if (filled) m.Quad(o, o + 4, o + 8, o + 12);
        }
        /// <summary>Round a pole or a trunk, or under a parasol or a pair of feet: dark up to "from" metres from the middle, clear at "to".</summary>
        public static void Round(MeshLists m, double x, double y, double from, double to, double dark, bool filled = false)
        {
            const int n = 8; uint c = Dark(dark); int o = m.Count; for (int k = 0; k < n; k++) { double a = k * Math.PI * 2 / n, ca = Math.Cos(a), sa = Math.Sin(a); m.Vert(x + ca * from, y + sa * from, Up, 1, 0, c); m.Vert(x + ca * to, y + sa * to, Up, 0, 0, c); }
            for (int k = 0; k < n; k++) { int a = o + 2 * k, b = o + 2 * ((k + 1) % n); m.Quad(a, a + 1, b + 1, b); if (filled && k > 1) { m.Tri.Add(o); m.Tri.Add(a - 2); m.Tri.Add(a); } }
        }
        /// <summary>The gloom under a piece of a flyover, between two lines across it, each given as x, y of both edges.</summary>
        public static void Under(MeshLists m, double[] a, double[] b, double dark)
        {
            uint c = Dark(dark); int Row(double[] q)
            {
                double dx = q[2] - q[0], dy = q[3] - q[1], l = Math.Max(0.01, Math.Sqrt(dx * dx + dy * dy)); int o = m.Count; dx /= l; dy /= l;
                foreach (double at in new[] { -2.5, Math.Min(1.5, l * 0.4), Math.Max(l - 1.5, l * 0.6), l + 2.5 }) m.Vert(q[0] + dx * at, q[1] + dy * at, Up, at > 0 && at < l ? 1 : 0, 0, c); return o;
            }
            int i = Row(a), j = Row(b); for (int k = 0; k < 3; k++) m.Quad(i + k, j + k, j + k + 1, i + k + 1);
        }
    }

    /// <summary>The solid town: walls and roofs everywhere, and near you the balconies, awnings, tanks, poles, wires, trees and people.</summary>
    public static class TownMesh
    {
        /// <summary>How wide the squares are in which the town is built and shown, in metres: details, and walls with roofs. Small, so that what stands behind a building can be left out (see Skyline.cs), but every square costs draws of its own.</summary>
        public const double Near = 64, Block = 256; public const double Ground = 3.6, Floor = 3.2; const double Tile = 12.8;
        static readonly string[] Upper = { "flats_cream", "flats_teal", "flats_clay", "flats_white" };
        /// <summary>Painted iron roofs: plain, red, green, blue, brown. And clay or cement tiles.</summary>
        static readonly uint[] Iron = { 0xF4F0E8FF, 0xDADCE0FF, 0xD4624AFF, 0x5FA083FF, 0x5C93C4FF, 0xB07A58FF }, Tiled = { 0xE0764AFF, 0xC85C3CFF, 0xB4694CFF, 0xEA9460FF, 0x8E6A5CFF, 0x7C93A8FF }, Rusty = { 0xE0B4A4FF, 0xC48C7CFF, 0xAC7468FF, 0xF0C4A8FF, 0x946458FF };
        /// <summary>Wall paints over the plain surfaces: cream, sea green, ochre, rose, sky, white.</summary>
        static readonly uint[] Paints = { 0xFFF6E4FF, 0xDDF6ECFF, 0xFFE2A8FF, 0xFFD2C4FF, 0xD2E8FAFF, 0xFFFFFFFF };
        static uint Paint(int seed, double t) => ModelMaker.Shade(Paints[(int)(Rnd(seed + 5000) * Paints.Length) % Paints.Length], t);
        /// <summary>Which buildings have a pitched roof, and how high it rises. Flat concrete roofs are the rule in the middle of Dar, so few flats have one.</summary>
        public static bool Pitched(Building b, int seed) => b.Style == 4 || b.Style == 5 || b.Style == 7 || b.Style == 9 || b.Style == 13 || b.Style < 4 && b.H < 14 && seed % 7 == 0;
        static double Rise(Building b) => b.Style == 5 ? 1.8 : b.Style == 4 ? 0.5 + Math.Min(b.W, b.D) * 0.24 : 0.5 + Math.Min(b.W, b.D) * 0.32;
        /// <summary>What a pitched roof is made of. Most homes in Dar have iron sheets: many gone rusty red, some blue or grey, few with tiles.</summary>
        static string RoofOf(Building b, int seed, out uint col, out bool gable)
        {
            double r = Rnd(seed + 77); gable = b.Style == 5 || b.Style == 13 || b.Style != 4 && Rnd(seed + 311) < 0.55; if (b.Style < 4 || b.Style == 7) { gable = false; col = Tiled[seed / 7 % Tiled.Length]; return "tiles"; }
            if (b.Style == 5) { col = Iron[seed / 4 % 2 + (r < 0.3 ? 4 : 0) - (r < 0.3 ? seed / 4 % 2 : 0)]; return "iron"; }
            if (b.Style == 13) { col = seed % 2 == 0 ? 0xC4623CFFu : 0xA8483CFFu; return "tiles"; }
            if (r < 0.44) { col = Rusty[seed / 3 % Rusty.Length]; return "rust"; } if (r < 0.60) { col = 0x5C93C4FF; return "iron"; } if (r < 0.78) { col = Iron[seed / 4 % 2]; return "iron"; } if (r < 0.90) { col = Iron[2 + seed / 4 % 4]; return "iron"; }
            col = Tiled[seed / 5 % Tiled.Length]; return "tiles";
        }
        /// <summary>A roof that slopes to two or four sides, hanging over the walls. Six triangles, seen from any distance.</summary>
        public static void Hip(SurfaceSet set, Building b, int seed, uint paint)
        {
            string roof = RoofOf(b, seed, out uint col, out bool gable); var m = set.On(roof);
            double over = b.Behind ? 0.35 : 0.6, W = b.W + over, D = b.D + over, z0 = b.H - 0.1, z1 = b.H + Rise(b); bool turn = W < D; double L = turn ? D : W, S = turn ? W : D, ridge = gable ? L : Math.Max(0, L - S * 0.9), ux = turn ? -b.Uy : b.Ux, uy = turn ? b.Ux : b.Uy; const double k = 0.25; double slope = Math.Sqrt(S * S + (z1 - z0) * (z1 - z0));
            int P(double a, double c, double z, double u, double v) => m.Vert(b.X + ux * a - uy * c, b.Y + uy * a + ux * c, z, u * k, v * k, col);
            foreach (int e in new[] { -1, 1 })
            {
                m.Quad(P(-L, e * S, z0, -L, 0), P(L, e * S, z0, L, 0), P(ridge, 0, z1, ridge, slope), P(-ridge, 0, z1, -ridge, slope));
                if (gable) { var g = set.On(b.Style == 5 ? "warehouse" : b.Style == 13 ? "paint" : "concrete"); double at = e * (L - over), half = S - over, top = b.H + Rise(b) * half / S; int Q(double c, double z) => g.Vert(b.X + ux * at - uy * c, b.Y + uy * at + ux * c, z, c * 0.2, z * 0.2, paint); int t = Q(-half, b.H); Q(half, b.H); Q(0, top); g.Tri.Add(t); g.Tri.Add(t + 1); g.Tri.Add(t + 2); }
                else { int t = P(e * L, -S, z0, -S, 0); P(e * L, S, z0, S, 0); P(e * ridge, 0, z1, 0, slope); m.Tri.Add(t); m.Tri.Add(t + 1); m.Tri.Add(t + 2); }
            }
        }
        public static double Rnd(int seed) { double v = Math.Abs(Math.Floor(seed * 7919.0 % 10007) * 0.0099930); return v - Math.Floor(v); }
        static uint Grey(double k, double warm = 0) { uint P(double v) => (uint)Math.Max(0, Math.Min(255, v * 255)); return P(k + warm) << 24 | P(k) << 16 | P(k - warm) << 8 | 255; }
        static double[] Corners(Building b, double grow = 0)
        { var o = new double[8]; for (int k = 0; k < 4; k++) { double a = k == 0 || k == 3 ? -b.W - grow : b.W + grow, c = k < 2 ? -b.D - grow : b.D + grow; o[2 * k] = b.X + b.Ux * a - b.Uy * c; o[2 * k + 1] = b.Y + b.Uy * a + b.Ux * c; } return o; }
        static string Main(Building b) => b.Style == 3 && b.H > 17 ? "glass" : Upper[b.Style & 3];
        static int Floors(Building b) => Math.Max(1, (int)Math.Round((b.H - Ground) / Floor));
        static int Bays(double length) => Math.Max(1, (int)Math.Round(length / Floor));

        /// <summary>Which buildings and landmarks stand in each block of town. Landmarks count down from -1.</summary>
        public static Dictionary<long, List<int>> Plan(World w)
        {
            var o = new Dictionary<long, List<int>>(); void Put(double x, double y, int i) { long k = Models.Block(x, y, Block); if (!o.TryGetValue(k, out var l)) o[k] = l = new List<int>(); l.Add(i); }
            for (int i = 0; i < w.Buildings.Length; i++) { var b = w.Buildings[i]; if (b.Style != 8 && b.Style != 10) Put(b.X, b.Y, i); }
            for (int i = 0; i < w.Data.landmarks.Length; i++) { var q = w.Data.landmarks[i]; Put(q.x / 10.0, q.y / 10.0, -1 - i); }
            return o;
        }
        /// <summary>Walls, roofs and landmarks of one block.</summary>
        public static SurfaceSet Raise(World w, List<int> block, SurfaceSet into = null)
        {
            var set = into ?? new SurfaceSet(w);
            foreach (int at in block)
            {
                if (at < 0) { var known = w.Data.landmarks[-1 - at]; set.Foot.Hold(w.FloorOf(known)); Landmarks.Build(set, known, w); set.Foot.Follow(); continue; }
                var b = w.Buildings[at]; if (Stations.Stands(w, b)) continue; set.Foot.Hold(w.FloorOf(b)); int seed = at + 1; if (Painted.Has(w, b)) { Painted.Raise(w, set, b, seed); continue; } var c = Corners(b); double t = 0.88 + 0.12 * Rnd(seed); uint col = b.Style == 12 || b.Style == 13 ? Grey(0.9 + 0.1 * Rnd(seed), 0.02) : b.Style == 4 || b.Style == 5 || b.Style == 6 ? Grey(t, (Rnd(seed + 5000) - 0.5) * 0.07) : Paint(seed, t);
                bool close = !b.Behind || w.RoadGap(b.X, b.Y, out _) < Math.Max(b.W, b.D) + 9; // near enough to a road to see the foot of its walls
                for (int k = 0; k < 4; k++)
                {
                    int n = (k + 1) % 4; double x0 = c[2 * k], y0 = c[2 * k + 1], x1 = c[2 * n], y1 = c[2 * n + 1], l = Math.Sqrt((x1 - x0) * (x1 - x0) + (y1 - y0) * (y1 - y0)); int bays = Bays(l), from = (int)(Rnd(seed + k * 31) * 4), row = seed + k & 1;
                    void Wall(string s, double z0, double z1, double u0, double u1, double v0, double v1)
                    {   // u runs backwards so that signs read the right way round
                        var m = set.On(s); int last = -1; void Row(double z, uint a) { double v = v0 + (v1 - v0) * (z - z0) / (z1 - z0); uint q = s == "paint" ? col : col & 0xFFFFFF00 | a; int o = m.Vert(x0, y0, z, u1, v, q); m.Vert(x1, y1, z, u0, v, q); if (last >= 0) m.Quad(last, o, o + 1, last + 1); last = o; }
                        bool low = close && s != "paint" && z0 == 0, high = !b.Behind && s != "paint" && z1 == b.H && Pitched(b, seed); // darker at the foot, and under a roof that hangs over; see Town.shader
                        Row(z0, low ? 50u : 255); if (low && z1 > 2.6) Row(1.5, 255); if (high && z1 - z0 > 2.4) Row(z1 - 0.9, 255); Row(z1, high ? 90u : 255);
                    }
                    double u = from / 4.0, ue = (from + bays) / 4.0;
                    if (b.Behind) { int f = seed % 4; Wall(b.Style == 9 ? Upper[f] : Main(b), 0, b.H, from / 4.0, (from + bays) / 4.0, f / 4.0, (f + Math.Round(b.H / Floor)) / 4.0); } // no shops: they face another street
                    else if (b.Style < 4) { Wall("shops", 0, Ground, u, ue, row * 0.5, row * 0.5 + Ground / Tile); int f = seed % 4; Wall(Main(b), Ground, b.H, 0, bays / 4.0, f / 4.0, (f + Floors(b)) / 4.0); }
                    else if (b.Style == 4) Wall("shops", 0, b.H, u, ue, row * 0.5, row * 0.5 + Math.Min(6.35, b.H) / Tile);
                    else if (b.Style == 9) { int f = seed / 3 % 4; Wall(Upper[seed % 4], 0, b.H, from / 4.0, (from + bays) / 4.0, f / 4.0, (f + 1) / 4.0); }
                    else if (b.Style == 5) Wall("warehouse", 0, b.H, 0, l / 5, 0, b.H / 5);
                    else if (b.Style == 6) Wall("container", 0, b.H, 0, l / 6, from / 4.0, from / 4.0 + Math.Round(b.H / 2.6) / 4);
                    else if (b.Style == 13) Wall("paint", 0, b.H, 0, 1, 0, 1);
                    else Wall("arches", 0, b.H, 0, bays / 4.0, 0, Math.Max(1, Math.Round(b.H / 6.4)) / 2);
                }
                if (Pitched(b, seed)) Hip(set, b, seed, col);
                if (!b.Behind && b.Style == 12)
                {   // the tower stands on the corner nearest a road
                    int cx = 1, cy = 1; double near = 1e9; for (int i = -1; i < 2; i += 2) for (int j = -1; j < 2; j += 2) { double a = b.W * j, e = b.D * i, g = w.RoadGap(b.X + b.Ux * a - b.Uy * e, b.Y + b.Uy * a + b.Ux * e, out _); if (g < near) { near = g; cx = i; cy = j; } }
                    Landmarks.Mosque(On(set, "paint", b.X, b.Y, b.Ux, b.Uy, 0), On(set, "paint", b.X, b.Y, b.Ux, b.Uy, 0), b, cx, cy, seed);
                }
                if (!b.Behind && b.Style == 13)
                {
                    bool turn = b.W < b.D; double ux = turn ? -b.Uy : b.Ux, uy = turn ? b.Ux : b.Uy, half = Math.Max(b.W, b.D) + 2; int end = w.RoadGap(b.X + ux * half, b.Y + uy * half, out _) < w.RoadGap(b.X - ux * half, b.Y - uy * half, out _) ? 1 : -1;
                    Landmarks.Church(On(set, "paint", b.X, b.Y, ux, uy, 0), On(set, "paint", b.X, b.Y, ux, uy, 0), On(set, "tiles", b.X, b.Y, ux, uy, 0.25), b, end, Rise(b), seed);
                }
                if (Pitched(b, seed)) continue;
                string roof = b.Style == 6 ? "container" : "concrete"; var r = set.On(roof); int q = r.Count; double s4 = b.Style == 6 ? 0.02 : 0.25;
                for (int k = 0; k < 4; k++) r.Vert(c[2 * k], c[2 * k + 1], b.H, (k == 0 || k == 3 ? 0 : 2 * b.W) * s4, (k < 2 ? 0 : 2 * b.D) * s4 + (b.Style == 6 ? 0.05 : 0), col); r.Quad(q, q + 1, q + 2, q + 3);
            }
            set.Foot.Follow(); return set;
        }

        /// <summary>What to build close to the player, by small block of town.</summary>
        public static Dictionary<long, List<Action<SurfaceSet>>> Details(World w)
        {
            var o = new Dictionary<long, List<Action<SurfaceSet>>>(); void At(double x, double y, Action<SurfaceSet> make) { long k = Models.Block(x, y, Near); if (!o.TryGetValue(k, out var l)) o[k] = l = new List<Action<SurfaceSet>>(); l.Add(make); }
            for (int i = 0; i < w.Buildings.Length; i++) { var b = w.Buildings[i]; int seed = i + 1; At(b.X, b.Y, s => { Planted(s, b); if (Painted.Has(w, b) && b.Behind) { s.Foot.Hold(w.FloorOf(b)); Painted.Dress(w, s, b, seed); s.Foot.Follow(); } if (b.Behind || Stations.Stands(w, b)) return; Dress(w, s, b, seed); StreetKit.Fronts(w, s, b, seed); }); }
            for (int i = 0; i < w.Strips.Length; i++) Roadside(w, i, At);
            Models.Street(w, At); return o;
        }

        static ModelMaker On(SurfaceSet s, string surface, double x, double y, double hx, double hy, double uv = 0.4) => new ModelMaker(s.On(surface)) { Uv = uv }.Place(x, y, hx, hy);

        /// <summary>The soft dark edge on the ground round a building. Shops in the front row stand on a step, so there it begins at the step.</summary>
        static void Planted(SurfaceSet s, Building b)
        { if (b.Style == 8 || b.Style == 10) return; double step = b.Style <= 4 && !b.Behind ? 0.62 : 0; Contact.Box(s.On("contact"), b.X, b.Y, b.Ux, b.Uy, b.W + step, b.D + step, Math.Min(2.6, 1.6 + b.H * 0.1), 0.7, step > 0); }

        static void Dress(World w, SurfaceSet s, Building b, int seed)
        {
            if (b.Style == 6 || b.Style == 8 || b.Style == 10) return; s.Foot.Hold(w.FloorOf(b)); bool own = Painted.Has(w, b), pitched = Pitched(b, seed) && !own; var c = Corners(b); if (own) Painted.Dress(w, s, b, seed); var top = On(s, "concrete", b.X, b.Y, b.Ux, b.Uy, 0.25); uint slab = Grey(0.86 + 0.1 * Rnd(seed + 9));
            if (b.Style < 4 && !own) top.Box(-b.W - 0.35, b.W + 0.35, b.D + 0.35, Ground - 0.16, Ground + 0.12, slab);
            if (b.Style < 4 && !pitched && !own)
            {   // raised edge round the roof and water tanks
                foreach (int e in new[] { -1, 1 }) { top.Box(-b.W - 0.22, b.W + 0.22, 0.14, b.H - 0.3, b.H + 0.75, slab, x: e * (b.D + 0.08)); top.Slab(e * (b.W + 0.08), 0, 0.14, b.D + 0.06, b.H - 0.3, b.H + 0.75, slab); }
                if (b.H < 26) for (int t = 0; t < 1 + seed % 3; t++)
                {
                    double tx = (Rnd(seed + t * 17) - 0.5) * b.W, ty = (Rnd(seed + t * 29) - 0.5) * b.D; top.Slab(tx, ty, 0.8, 0.8, b.H + 1.1, b.H + 1.25, slab); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) top.Slab(tx + e * 0.65, ty + f * 0.65, 0.09, 0.09, b.H, b.H + 1.1, slab);
                    var p = On(s, "paint", b.X, b.Y, b.Ux, b.Uy); p.Rod(ty, tx, b.H + 1.25, ty, tx, b.H + 2.6, 0.72, 0.72, seed % 4 == 0 ? 0x2E6DA8FFu : 0x202124FFu, 10); p.Rod(ty, tx, b.H + 2.6, ty, tx, b.H + 2.85, 0.72, 0.3, seed % 4 == 0 ? 0x2E6DA8FFu : 0x202124FFu, 10, true);
                }
            }
            for (int k = 0; k < 4 && !own; k++)
            {
                int n = (k + 1) % 4; double x0 = c[2 * k], y0 = c[2 * k + 1], dx = c[2 * n] - x0, dy = c[2 * n + 1] - y0, l = Math.Sqrt(dx * dx + dy * dy); dx /= l; dy /= l; int bays = Bays(l); double bay = l / bays; // (dy, -dx) points out of the wall
                if (w.RoadGap(x0 + dx * l / 2 + dy * 2, y0 + dy * l / 2 - dx * 2, out _) > 11) continue; // nobody sees the back yards
                if (b.Style <= 4 && Rnd(seed * 11 + k) < 0.75) s.On("pool").Rect(x0 + dx * l / 2 + dy * 1.6, y0 + dy * l / 2 - dx * 1.6, dx, dy, l * 0.55, 3.4, 0.05, 0xC08850FF); // light falling out of the shops after dark
                if ((b.Style == 0 || b.Style == 2) && l > 5)
                {
                    int floors = Floors(b); double high = (b.H - Ground) / floors; for (int f = 0; f < floors && f < 6; f++) for (int i = 0; i < bays; i++)
                    {
                        if ((bays - 1 - i) % 2 != 0) continue; double at = (i + 0.5) * bay, z = Ground + f * high + 0.12; // where the picture has its balcony doors
                        var m = On(s, "concrete", x0 + dx * at + dy * 0.45, y0 + dy * at - dx * 0.45, dx, dy, 0.3);
                        m.Box(-bay * 0.44, bay * 0.44, 0.5, z, z + 0.14, slab); if ((seed + f) % 3 == 0) { m.Box(-bay * 0.44, bay * 0.44, 0.05, z + 0.14, z + 1.05, slab, x: -0.45); continue; }
                        var p = On(s, "paint", x0 + dx * at + dy * 0.45, y0 + dy * at - dx * 0.45, dx, dy); uint rail = seed % 2 == 0 ? 0x2C2E30C0u : 0x7D3A2AC0u; foreach (double g in new[] { 1.02, 0.28 }) p.Mesh.Quad(p.V(-0.45, -bay * 0.44, z + g, rail), p.V(-0.45, -bay * 0.44, z + g + 0.05, rail), p.V(-0.45, bay * 0.44, z + g + 0.05, rail), p.V(-0.45, bay * 0.44, z + g, rail)); if (f < 3) for (int g = 0; g <= 9; g++) { double gy = -bay * 0.44 + g * bay * 0.88 / 9; p.Mesh.Quad(p.V(-0.45, gy - 0.014, z + 0.14, rail), p.V(-0.45, gy - 0.014, z + 1.05, rail), p.V(-0.45, gy + 0.014, z + 1.05, rail), p.V(-0.45, gy + 0.014, z + 0.14, rail)); }
                    }
                }
                if (w.RoadGap(x0 + dx * l / 2 + dy * 0.9, y0 + dy * l / 2 - dx * 0.9, out _) > 0.4) Front(s, b, seed, k, x0, y0, dx, dy, l);
                if (b.Style <= 4) for (int i = 0; i < bays; i++)
                {   // tin or canvas shade over the shop door
                    double q = Rnd(seed * 5 + k * 13 + i); if (q < 0.42) continue; double at = (i + 0.5) * bay, z = 2.62, deep = 1.1 + q * 0.6; bool tin = q < 0.7; uint col = tin ? Grey(0.85) : new[] { 0x2F6FA8FFu, 0xB23A2EFFu, 0x2F7D4CFFu, 0xD9A02CFFu, 0xE8E2D2FFu }[(seed + i) % 5];
                    var m = On(s, tin ? "iron" : "paint", x0 + dx * at, y0 + dy * at, dx, dy, 0.5); m.Sheet(-bay * 0.46, bay * 0.46, -0.05, z + 0.1, -deep, z - 0.42, 0.04, col); var p = On(s, "paint", x0 + dx * at, y0 + dy * at, dx, dy); foreach (int e in new[] { -1, 1 }) p.Bar(e * bay * 0.43, -deep + 0.08, 0, e * bay * 0.43, -deep + 0.08, z - 0.42, 0.03, 0x54504AC0);
                }
            }
            s.Foot.Follow(); if ((b.Style <= 4 || b.Style == 9) && !Painted.Yard(w, b, seed)) for (int k = 0; k < 4; k++)
            {   // people outside the shops: alone, or two talking
                if (Rnd(seed * 3 + k * 19) > 0.07) continue; int n = (k + 1) % 4, who = seed * 4 + k; double x0 = c[2 * k], y0 = c[2 * k + 1], dx = c[2 * n] - x0, dy = c[2 * n + 1] - y0, l = Math.Sqrt(dx * dx + dy * dy); dx /= l; dy /= l; double at = l * (0.2 + 0.6 * Rnd(who + 7)), x = x0 + dx * at + dy * 1.0, y = y0 + dy * at - dx * 1.0; double gap = w.RoadGap(x, y, out _); if (gap < 0.7 || gap > 9) continue;
                ModelMaker Crowd(double px, double py, double hx, double hy) { var m = On(s, "folk", px, py, hx, hy, 0); m.Edge(0, 0, 0.12, -1, 0.45, 0.6, true); return m; }
                if (Rnd(who + 3) < 0.5) Passers.Stand(Crowd(x, y, dy, -dx), Passers.Anyone(who)); else { Passers.Stand(Crowd(x, y, dx, dy), Passers.Anyone(who)); Passers.Stand(Crowd(x + dx * 0.85, y + dy * 0.85, -dx, -dy), Passers.Anyone(who + 1)); }
            }
            if (pitched)
            {   s.Foot.Hold(w.FloorOf(b)); // boards along the edge of the roof, caps on its ridges, and a small window or a water tank up there
                string sheet = RoofOf(b, seed, out uint cover, out bool gable); double over = 0.6, W = b.W + over, D = b.D + over, z0 = b.H - 0.1, rise = Rise(b), z1 = b.H + rise; bool turn = W < D; double L = turn ? D : W, S = turn ? W : D, ridge = gable ? L : Math.Max(0, L - S * 0.9); var m = turn ? On(s, "paint", b.X, b.Y, -b.Uy, b.Ux, 0) : On(s, "paint", b.X, b.Y, b.Ux, b.Uy, 0);
                uint board = seed % 3 == 0 ? 0x7A5238D0u : 0xF3EADAD0u, cap = ModelMaker.Shade(sheet == "rust" ? 0x9A5A3CFFu : cover, 0.75) & 0xFFFFFF00 | 0xC8;
                foreach (int e in new[] { -1, 1 }) { m.Box(-L, L, 0.04, z0 - 0.2, z0 + 0.03, board, x: e * S); if (!gable) m.Slab(e * L, 0, 0.04, S, z0 - 0.2, z0 + 0.03, board); foreach (int f in new[] { -1, 1 }) m.Bar(e * L, f * S, z0 + 0.04, e * ridge, 0, z1 + 0.04, 0.09, cap); }
                if (ridge > 0) m.Bar(-ridge, 0, z1 + 0.04, ridge, 0, z1 + 0.04, 0.11, cap);
                if (sheet == "tiles" && S > 3.2 && seed % 2 == 0) foreach (int e in new[] { -1, 1 })
                {   // a dormer on each long side
                    double x = e * S * 0.55, z = z0 + rise * 0.42, y = (Rnd(seed + 71) - 0.5) * ridge; m.Slab(y, x, 0.62, 0.55, z - 0.25, z + 0.85, 0xF6EEDCD0); m.Slab(y, x + e * 0.56, 0.42, 0.03, z + 0.08, z + 0.72, 0x3C6078FF & 0xFFFFFF20); var q = On(s, "tiles", b.X, b.Y, turn ? -b.Uy : b.Ux, turn ? b.Ux : b.Uy, 0.25);
                    foreach (int f in new[] { -1, 1 }) { int v = q.V(x + e * 0.75, y + f * 0.8, z + 0.78, cap); q.V(x - e * 1.0, y + f * 0.8, z + 0.78, cap); q.V(x - e * 1.0, y, z + 1.3, cap); q.V(x + e * 0.75, y, z + 1.3, cap); q.Mesh.Quad(v, v + 1, v + 2, v + 3); }
                    int g = m.V(x + e * 0.56, y - 0.62, z + 0.85, 0xF6EEDCD0); m.V(x + e * 0.56, y + 0.62, z + 0.85, 0xF6EEDCD0); m.V(x + e * 0.56, y, z + 1.26, 0xF6EEDCD0); m.Mesh.Tri.Add(g); m.Mesh.Tri.Add(g + 1); m.Mesh.Tri.Add(g + 2);
                }
            }
            s.Foot.Follow(); if (!own) Garden(w, s, b, seed, c);
        }
        /// <summary>What stands out from a wall beside the road: steps, pillars and sign boards of shops, open doors, window sills and porches. It lies exactly over the same things in the painted picture.</summary>
        static void Front(SurfaceSet s, Building b, int seed, int k, double x0, double y0, double dx, double dy, double l)
        {
            int bays = Bays(l); double bay = l / bays; if (b.Style > 4 && b.Style != 7 && b.Style != 9) return; ModelMaker At(string surface, double at, double off = 0, double uv = 0) => On(s, surface, x0 + dx * at + dy * off, y0 + dy * at - dx * off, dx, dy, uv); uint stone = Grey(0.78 + 0.1 * Rnd(seed + 3));
            if (b.Style <= 4)
            {
                At("concrete", l / 2, 0.32, 0.4).Box(-l / 2, l / 2, 0.32, 0, 0.17, stone); int from = (int)(Rnd(seed + k * 31) * 4), row = seed + k & 1; double tall = Math.Min(b.H - 0.1, Ground - 0.1); double t = 0.88 + 0.12 * Rnd(seed); uint col = b.Style == 4 ? Grey(t, (Rnd(seed + 5000) - 0.5) * 0.07) : Paint(seed, t);
                for (int i = 0; i <= bays; i++) At("concrete", Math.Max(0.12, Math.Min(l - 0.12, i * bay))).Box(-0.12, 0.12, 0.13, 0.1, tall, stone);
                if (b.H > 3.5) for (int i = 0; i < bays; i++)
                {   // the shop's own sign, lifted off the wall
                    int pic = bays - 1 - i; const double lo = 2.7, hi = 3.44; double a = i * bay + 0.13, e = (i + 1) * bay - 0.13; var m = s.On("shops"); double U(double at) => (from + (l - at) / bay) / 4; double V(double z) => row * 0.5 + z / Tile;
                    int P(double at, double z, double off, double v) => m.Vert(x0 + dx * at + dy * off, y0 + dy * at - dx * off, z, U(at), V(v), col); m.Quad(P(a, lo, 0.17, lo), P(a, hi, 0.24, hi), P(e, hi, 0.24, hi), P(e, lo, 0.17, lo)); m.Quad(P(a, hi, 0.24, hi - 0.02), P(a, hi, 0, hi - 0.02), P(e, hi, 0, hi - 0.02), P(e, hi, 0.24, hi - 0.02)); m.Quad(P(a, lo, 0.17, lo + 0.02), P(a, lo, 0, lo + 0.02), P(e, lo, 0, lo + 0.02), P(e, lo, 0.17, lo + 0.02));
                    double q = Rnd(seed * 3 + k * 7 + i); if (q > 0.3) continue; var p = At("paint", i * bay + 0.3); uint wood = q < 0.1 ? 0x5B7F9AD0u : q < 0.2 ? 0x7A4E30D0u : 0x3E6B4CD0u; p.Turned(-1.25 + q, () => { p.Box(0, 0.95, 0.025, 0.17, 2.35, wood); p.Box(0.12, 0.83, 0.035, 0.4, 1.1, ModelMaker.Shade(wood, 0.8)); p.Box(0.12, 0.83, 0.035, 1.3, 2.15, 0x27404E30); });
                }
            }
            bool low = b.Style == 9 || b.Style == 7; double z0 = low ? 0 : Ground, high = low ? b.H : (b.H - Ground) / Floors(b); if (b.Style == 4 || b.Style == 7 || Main(b) == "glass" && !low) return; int floors = low ? 1 : Math.Min(4, Floors(b)), shift = (int)(Rnd(seed + k * 31) * 4);
            for (int f = 0; f < floors; f++) for (int i = 0; i < bays; i++)
            {
                int pic = (low ? shift : 0) + bays - 1 - i; double at = (i + 0.5) * bay, z = z0 + f * high; var p = At("paint", at); if (pic % 2 != 0)
                {   // a window: frame, sill, shade above it, and here and there a cooler
                    double half = 0.8 * bay / 3.2, lo = z + high * 0.32, hi = z + high * 0.77; p.Box(-half - 0.08, half + 0.08, 0.13, lo - 0.09, lo, 0xF3EADAD0); p.Box(-half - 0.12, half + 0.12, 0.3, hi + 0.04, hi + 0.12, stone); foreach (int e in new[] { -1, 1 }) p.Mesh.Quad(p.V(-0.06, e * half - 0.05, lo, 0xF3EADAD0), p.V(-0.06, e * half - 0.05, hi, 0xF3EADAD0), p.V(-0.06, e * half + 0.05, hi, 0xF3EADAD0), p.V(-0.06, e * half + 0.05, lo, 0xF3EADAD0));
                    if (!low && (seed * 5 + f * 3 + i) % 7 == 0) { p.Box(half + 0.1, half + 0.85, 0.32, lo - 0.5, lo, 0xE6E6E0C0); p.Box(half + 0.2, half + 0.62, 0.335, lo - 0.44, lo - 0.06, 0x2A2C30C0); }
                }
                else if (low)
                {   // the front door: a step, a small porch on two posts
                    At("concrete", at, 0.45, 0.4).Box(-bay * 0.4, bay * 0.4, 0.45, 0, 0.16, stone); if ((seed + i + k) % 3 == 0) continue; double top = Math.Min(b.H - 0.25, 2.75); At("iron", at, 0, 0.5).Sheet(-bay * 0.42, bay * 0.42, 0, top, -1.15, top - 0.32, 0.04, seed % 2 == 0 ? 0xB86048FFu : 0xE0E0DCFFu); foreach (int e in new[] { -1, 1 }) p.Bar(e * bay * 0.38, -1.05, 0, e * bay * 0.38, -1.05, top - 0.3, 0.05, 0xE9E2D2D0);
                }
            }
        }
        /// <summary>Bushes, hedges and flowers along the walls, where there are no shop doors and room beside the paving.</summary>
        static void Garden(World w, SurfaceSet s, Building b, int seed, double[] c)
        {
            for (int k = 0; k < 4; k++)
            {
                int n = (k + 1) % 4; double x0 = c[2 * k], y0 = c[2 * k + 1], dx = c[2 * n] - x0, dy = c[2 * n + 1] - y0, l = Math.Sqrt(dx * dx + dy * dy); dx /= l; dy /= l; bool home = b.Style == 9 || b.Style == 7; double q = Rnd(seed * 7 + k * 41); if (!home && q > 0.35) continue;
                int kind = (int)(Rnd(seed + k * 97) * 6); bool hedge = home && q < 0.4; double step = hedge ? 0.75 : 1.9; for (double at = 0.5; at < l - 0.3; at += step)
                {
                    int id = seed * 13 + k * 7 + (int)(at * 5); if (!hedge && Rnd(id) < (home ? 0.35 : 0.6)) continue; double size = hedge ? 0.6 : 0.5 + 0.45 * Rnd(id + 3), x = x0 + dx * at + dy * (size + 0.15), y = y0 + dy * at - dx * (size + 0.15); if (w.RoadGap(x, y, out _) < 1.75 + size * 0.5) continue;
                    Models.Bush(s, x, y, size, hedge ? 0.95 : size * 1.25, hedge ? kind == 0 ? 1 : 0 : Rnd(id + 9) < 0.5 ? 0 : kind < 4 ? 1 : 2, id);
                }
                // bougainvillea climbing a wall
                if (home && q > 0.72 && l > 4) for (int i = 0; i < 7; i++) { double at = l * 0.2 + (i % 4) * 0.55 + (i / 4) * 0.3, x = x0 + dx * at + dy * 0.3, y = y0 + dy * at - dx * 0.3; if (w.RoadGap(x, y, out _) > 1.6) Models.Bush(s, x, y, 0.62, 0.8, 1, seed + i * 5, Math.Min(b.H - 0.9, 0.5 + i * 0.42)); }
            }
        }

        static void Roadside(World w, int index, Action<double, double, Action<SurfaceSet>> at)
        {
            var r = w.Strips[index]; if (r.Class == "busway") return; double x, y, tx, ty; bool big = r.Big;
            // kerb stones, painted in black and white near junctions
            if (r.Class != "service") for (int side = -1; side <= 1; side += 2) for (double d = 1; d + 2 < r.Line.Length; d += 2)
            {
                if (r.LiftAt(d + 1) > 0.05) continue; r.Line.Sample(d + 1, out x, out y, out tx, out ty); double kx = x - ty * side * (r.Half + 0.12), ky = y + tx * side * (r.Half + 0.12); if (!OffRoad(w, index, d, kx, ky, 2.2)) continue;
                bool paint = big && ((int)(d / 40) % 3 == 0); double hx = tx, hy = ty; uint col = paint ? ((int)(d / 2) % 2 == 0 ? 0xF2EFE6FFu : 0x2A2A2CFFu) : 0xC9C3B6FFu; at(kx, ky, s => On(s, "concrete", kx, ky, hx, hy, 0.5).Box(-1, 0.97, 0.13, 0, 0.17, col, -0.99, 0.96, 0.1));
                if (!MapMesh.HasVerge(r) || d % 4 > 2) continue; int tuft = (int)d * 3 + index * 7 + side; if (Rnd(tuft) < 0.3) continue; double gx = kx - ty * side * 0.4, gy = ky + tx * side * 0.4; at(gx, gy, s => Models.Tuft(s, gx, gy, 0.55 + 0.35 * Rnd(tuft + 5), tuft));
            }
            // power poles with wires, and lamps on the big roads
            foreach (var q in Poles(w, index))
            {
                double px = q.X, py = q.Y, hx = q.Tx, hy = q.Ty; int seed = (int)q.On + index, sd = q.Side; var from = q.From; at(px, py, s =>
                {
                    var p = On(s, "paint", px, py, hx, hy); if (q.Kind == 0)
                    {   // a wooden pole with wires, some with a transformer
                        On(s, "bark", px, py, hx, hy, 0.5).Rod(0, 0, 0, 0, 0, 8.6, 0.17, 0.11, 0xFFFFFFFF, 8); if (seed % 5 == 0) p.Rod(0.35, 0, 6.2, 0.35, 0, 7.3, 0.3, 0.3, 0x7F888CC0, 10, true);
                    }
                    else
                    {   // a steel lamp post: one arm at the kerb, two in the middle of the road
                        const uint steel = 0xC9CDD009; p.Rod(0, 0, 0, 0, 0, 0.5, 0.2, 0.17, 0xA2A7AA0A, 8); p.Rod(0, 0, 0.4, 0, 0, 8.6, 0.12, 0.07, steel, 8); for (int e = -1; e <= 1; e += 2) { if (q.Kind == 1 && e != -sd) continue; p.Bar(0, 0, 7.6, 0, e * 2.2, 8.35, 0.05, steel); p.Box(-0.14, 0.14, 0.42, 8.28, 8.4, 0xC9CDD0B0, x: e * 2.5); Light(s, px - hy * e * 2.5, py + hx * e * 2.5, px - hy * e * 4.5, py + hx * e * 4.5, hx, hy); }
                        if (q.Ad >= 0) { p.Box(-0.07, 0.07, 0.62, 2.95, 4.75, 0x2A2C30C0); foreach (int e in new[] { -1, 1 }) Advert(s, px + hx * 0.085 * e, py + hy * 0.085 * e, hx * e, hy * e, 0.56, 3.01, 4.69, q.Ad / 6.0, (q.Ad + 1) / 6.0, 0, 0.25); }
                    }
                    if (from == null) return; p.Box(-0.06, 0.06, 1.0, 7.9, 8.05, 0xA08A70FF); double ex = from[0] - px, ey = from[1] - py; bool few = Painted.Near(w, px, py); for (int k = -1; k <= 1; k += few ? 2 : 1) { double sx = -hy * k * 0.9, sy = hx * k * 0.9; Wire(s, px + sx, py + sy, 8.1, px + ex + sx, py + ey + sy, 8.1, 0.7, few ? 0.018 : 0.035); } if (!few) Wire(s, px, py, 6.7, px + ex, py + ey, 6.7, 1.0);
                });
            }
        }
        /// <summary>A lamp that burns after dark, and the light under it.</summary>
        static void Light(SurfaceSet s, double x, double y, double gx, double gy, double hx, double hy)
        {
            foreach (double wide in new[] { 1, 0.7 }) s.On("pool").Rect(gx, gy, hx, hy, 15 * wide, 9.5 * wide, 0.05, 0xB88A50FF); var g = s.On("glow"); g.Rect(x, y, hx, hy, 0.7, 0.7, 8.25, 0xFFC880FF); MapMesh.Cone(s.On("shaft"), x, y, 8.2, gx - x, gy - y, -8, 7.9, 0.25, 3.4, 0x6A5232FF, true);
            for (int e = 0; e < 2; e++) { double ax = (e == 0 ? hx : -hy) * 0.9, ay = (e == 0 ? hy : hx) * 0.9; int v = g.Vert(x - ax, y - ay, 7.4, 0, 0, 0xE09040FF); g.Vert(x + ax, y + ay, 7.4, 1, 0, 0xE09040FF); g.Vert(x + ax, y + ay, 9.2, 1, 1, 0xE09040FF); g.Vert(x - ax, y - ay, 9.2, 0, 1, 0xE09040FF); g.Quad(v, v + 1, v + 2, v + 3); }
        }
        /// <summary>A picture from ads.jpg on an upright board that looks along (tx, ty). u and v say which part of the picture.</summary>
        public static void Advert(SurfaceSet s, double x, double y, double tx, double ty, double half, double z0, double z1, double u0, double u1, double v0, double v1)
        {
            const double edge = 0.003; var m = s.On("ads"); double rx = ty * half, ry = -tx * half; u0 += edge; u1 -= edge; v0 += edge; v1 -= edge; int a = m.Vert(x - rx, y - ry, z0, u0, v0, 0xFFFFFFFF); m.Vert(x + rx, y + ry, z0, u1, v0, 0xFFFFFFFF); m.Vert(x + rx, y + ry, z1, u1, v1, 0xFFFFFFFF); m.Vert(x - rx, y - ry, z1, u0, v1, 0xFFFFFFFF); m.Quad(a, a + 1, a + 2, a + 3);
        }
        /// <summary>A billboard on one thick leg, with a picture on both sides (none yet when its number is -1: a plain board) and lamps below, or a tall sign with a place's name.</summary>
        public static void Board(SurfaceSet s, SpotData q)
        {
            double l = Math.Sqrt((double)q.tx * q.tx + (double)q.ty * q.ty), tx = q.tx / l, ty = q.ty / l, x = q.x / 10.0, y = q.y / 10.0, w = q.w / 10.0, h = q.d / 10.0, z = q.z / 10.0; var p = On(s, "paint", x, y, tx, ty); const uint steel = 0xAEB4B809, dark = 0x3A3D42C0;
            if (q.n == "billboard")
            {
                On(s, "concrete", x, y, tx, ty, 0.5).Box(-0.8, 0.8, 0.8, 0, 0.35, 0xC9C5BCFF); p.Rod(0, 0, 0.3, 0, 0, z + 0.2, 0.36, 0.32, steel, 12); p.Box(-0.3, 0.3, w * 0.96, z - 0.12, z + 0.12, dark); p.Box(-0.26, 0.26, w + 0.1, z + 0.1, z + 2 * h + 0.2, dark);
                foreach (int e in new[] { -1, 1 }) { int c = e > 0 ? q.c % 6 : (q.c + 2) % 6; if (q.c < 0) p.Slab(e * 0.27, 0, 0.012, w, z + 0.15, z + 0.15 + 2 * h, 0xF1EEE6E0); else Advert(s, x + tx * 0.28 * e, y + ty * 0.28 * e, tx * e, ty * e, w, z + 0.15, z + 0.15 + 2 * h, c % 2 / 2.0, (c % 2 + 1) / 2.0, 0.75 - c / 2 * 0.25, 1 - c / 2 * 0.25); for (int k = -1; k <= 1; k++) { p.Bar(e * 0.25, k * w * 0.6, z - 0.05, e * 1.3, k * w * 0.6, z - 0.3, 0.04, steel); p.Slab(e * 1.35, k * w * 0.6, 0.12, 0.3, z - 0.38, z - 0.24, dark); } }
                return;
            }
            // the name itself is written by the view; its board is in Models.Details
            uint own = (uint)q.c << 8 | 0xE0; foreach (int e in new[] { -1, 1 }) p.Slab(0, e * w * 0.55, 0.12, 0.12, 0, z, steel); p.Box(-0.16, 0.16, w, z, z + 2 * h, own); p.Box(-0.18, 0.18, w + 0.05, z + 2 * h, z + 2 * h + 0.14, 0xF4F2EAE0); p.Box(-0.18, 0.18, w + 0.05, z - 0.14, z, 0xF4F2EAE0);
        }
        static int Side(int index) => index % 2 == 0 ? 1 : -1;
        /// <summary>A pole beside or between roads. Kind: 0 wood with wires, 1 a lamp post at the kerb, 2 a lamp post in the middle, between the two directions. Side: 1 on the right of its road. Ad: which tall picture hangs on it, -1 for none.</summary>
        public class Pole { public double X, Y, Tx, Ty, On; public double[] From; public int Kind, Side, Ad = -1; }
        public static IEnumerable<Pole> Poles(World w) { for (int i = 0; i < w.Strips.Length; i++) foreach (var q in Poles(w, i)) yield return q; }
        /// <summary>Where the poles of one road stand. From is the pole before it, when a wire hangs between them.</summary>
        static IEnumerable<Pole> Poles(World w, int index)
        {
            var r = w.Strips[index]; if (r.Class == "busway" || r.Class == "service" || r.Line.Length < 40) yield break; bool big = r.Big, split = big && r.OneWay && !r.Class.EndsWith("_link"); int sd = split ? -1 : Side(index); double[] last = null; int n = 0;
            for (double d = 12; d < r.Line.Length - 8; d += 34, n++)
            {
                r.Line.Sample(d, out double x, out double y, out double tx, out double ty); bool ground = r.LiftAt(d) <= 0.05, middle = false; int ad = n % 3 == 1 ? -1 : (index * 5 + (int)(d / 420)) % 6; // the same advert on a whole stretch of poles, as it is done in town
                if (split && ground)
                {   // the strip between the two directions, where there are no bus lanes in it
                    double ex = x - ty * r.Half, ey = y + tx * r.Half, gap = w.RoadGapExcept(ex, ey, index, out int other); if (other >= 0 && gap > 1 && gap < 7 && w.Strips[other].OneWay && w.Strips[other].Class != "busway" && !w.Strips[other].Class.EndsWith("_link"))
                    {
                        double mx = ex - ty * gap / 2, my = ey + tx * gap / 2; w.Along(other, mx, my, out double ox, out double oy); middle = ox * tx + oy * ty < -0.9; if (middle && index < other && w.RoadGap(mx, my, out _) > 0.42 && !w.InWater(mx, my) && !Built(w, mx, my)) yield return new Pole { X = mx, Y = my, Tx = tx, Ty = ty, On = d, Kind = 2, Side = 1, Ad = ad };
                    }
                }
                double px = x - ty * sd * (r.Half + 2.1), py = y + tx * sd * (r.Half + 2.1); if (!ground || !OffRoad(w, index, d, px, py, 2.0) || w.InWater(px, py) || Built(w, px, py) || Boarded(w, px, py)) { last = null; continue; }
                var from = last; last = new[] { px, py }; yield return new Pole { X = px, Y = py, Tx = tx, Ty = ty, On = d, From = from, Kind = big && !middle ? 1 : 0, Side = sd, Ad = big && !middle ? ad : -1 };
            }
        }
        /// <summary>True under a billboard or in a daladala stop: no pole there, and no wires in front of the picture.</summary>
        static bool Boarded(World w, double x, double y) { foreach (var q in w.Data.waits ?? new SpotData[0]) { double dx = x - q.x / 10.0, dy = y - q.y / 10.0, r = q.d / 10.0 + 0.6; if (dx * dx + dy * dy < r * r) return true; } foreach (var q in w.Boards) { double dx = x - q.x / 10.0, dy = y - q.y / 10.0, r = q.n == "billboard" ? 10 : 4; if (dx * dx + dy * dy < r * r) return true; } return false; }
        /// <summary>True when a spot beside a road is not on another road, nor on another stretch of the same road coming back.</summary>
        static bool OffRoad(World w, int index, double along, double x, double y, double room)
        {
            if (w.RoadGapExcept(x, y, index) < room) return false; var r = w.Strips[index]; var l = r.Line; double far = r.Half + room; for (int k = 1; k < l.X.Length; k++)
            {
                if (l.S[k] > along - 30 && l.S[k - 1] < along + 30) continue; double dx = l.X[k] - l.X[k - 1], dy = l.Y[k] - l.Y[k - 1], q = dx * dx + dy * dy, t = q > 0 ? Math.Max(0, Math.Min(1, ((x - l.X[k - 1]) * dx + (y - l.Y[k - 1]) * dy) / q)) : 0, ex = x - l.X[k - 1] - t * dx, ey = y - l.Y[k - 1] - t * dy; if (ex * ex + ey * ey < far * far) return false;
            }
            return true;
        }
        public static bool Built(World w, double x, double y) { var near = w.BuildingsNear(x, y); if (near != null) foreach (int i in near) { var b = w.Buildings[i]; double dx = x - b.X, dy = y - b.Y; if (Math.Abs(dx * b.Ux + dy * b.Uy) < b.W + 0.5 && Math.Abs(-dx * b.Uy + dy * b.Ux) < b.D + 0.5) return true; } return false; }
        public static void Wire(SurfaceSet s, double x0, double y0, double z0, double x1, double y1, double z1, double sag, double thick = 0.035)
        {
            var m = s.On("paint"); int n = 6, prev = -1; for (int i = 0; i <= n; i++) { double t = i / (double)n, x = x0 + (x1 - x0) * t, y = y0 + (y1 - y0) * t, z = z0 + (z1 - z0) * t - sag * 4 * t * (1 - t); int a = m.Vert(x, y, z, 0.5, 0.5, 0x1A1A1CE0); m.Vert(x, y, z + thick, 0.5, 0.5, 0x1A1A1CE0); if (prev >= 0) m.Quad(prev, prev + 1, a + 1, a); prev = a; }
        }
    }
}
