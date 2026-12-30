using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>
    /// Rich detail for the streets where races start: Posta and Kariakoo. Painted shop signs, goods outside the doors, washing on balconies, dishes, cables, stains.
    /// All of it is picture only. It hangs on walls, stands against them, or stands where no vehicle can reach, so the race and the score server never notice it.
    /// </summary>
    public static class StreetKit
    {
        /// <summary>One street with full detail: its middle, how far the detail reaches in metres, and whether it is a market street or offices.</summary>
        class Stretch { public double X, Y, R; public bool Market; }
        static readonly Stretch[] Streets = { new Stretch { X = 520, Y = -2375, R = 190 }, new Stretch { X = -305, Y = -2215, R = 200, Market = true } };
        /// <summary>The town is furnished in squares of this size, in metres. Smaller than the ordinary ones, so that slow phones can stop close by.</summary>
        public const double Cell = 48;
        /// <summary>For phones: fewer people and sellers, and nothing small above the third floor or on the roofs. Picture only, like everything here.</summary>
        public static bool Light;

        // which of the sixteen shops in signs.jpg and stock.jpg belong where, the most common ones more than once
        static readonly int[] MarketShops = { 0, 0, 1, 1, 2, 2, 3, 3, 4, 4, 5, 6, 7, 8, 9, 9, 14 }, TownShops = { 10, 10, 11, 11, 12, 12, 13, 13, 14, 15, 15, 4, 9, 8 };
        static readonly uint[] Bright = { 0xD6402FE0, 0xF0B52CE0, 0x2F7FC1E0, 0x3F9A55E0, 0xF2EAD6E0, 0xE87A2CE0, 0x8A4FA3E0, 0x2AA39AE0 };
        const uint White = 0xFFFFFFFF, Wood = 0x8A6038F0, Steel = 0x9EA4AA07, Black = 0x1C1C1EE0;

        static double Rnd(int seed) { double v = Math.Abs((seed * 7919L % 10007) * 0.0099930); return v - Math.Floor(v); }
        static Stretch At(double x, double y, int seed)
        {   // thinner towards the end, so that nobody sees where it stops
            foreach (var q in Streets) { double dx = x - q.X, dy = y - q.Y, r = q.R * (0.78 + 0.22 * Rnd(seed * 3 + 1)); if (dx * dx + dy * dy < r * r) return q; }
            return null;
        }

        /// <summary>All of the painted trial street (Painted.cs) is a market street.</summary>
        static Stretch Of(World w, Building b, int seed) => At(b.X, b.Y, seed) ?? (Painted.Has(w, b) ? Streets[1] : null);

        /// <summary>One wall of a building beside a road. Measured from its corner: "at" along the wall, "off" out of it.</summary>
        class Side
        {
            public SurfaceSet S; public double X, Y, Dx, Dy, L, Bay; public int Bays, K, Seed, From, Row;
            /// <summary>Builds at a spot on the wall: y runs along it (to the left when you look at it), x runs into it, so -x is out over the street.</summary>
            public ModelMaker On(string surface, double at, double uv = 0) => new ModelMaker(S.On(surface)) { Uv = uv }.Place(X + Dx * at, Y + Dy * at, Dx, Dy);
            /// <summary>The same, looking out over the street.</summary>
            public ModelMaker Out(string surface, double at, double off) => new ModelMaker(S.On(surface)).Place(X + Dx * at + Dy * off, Y + Dy * at - Dx * off, Dy, -Dx);
            /// <summary>Whether the shop in this bay has its shutter down in shops.jpg.</summary>
            public bool Shut(int i) => (Row * 4 + (From + Bays - 1 - i) % 4) % 3 == 0;
        }
        /// <summary>The walls of a building that people see from a road.</summary>
        static IEnumerable<Side> Sides(World w, SurfaceSet s, Building b, int seed, double reach = 11)
        {
            for (int k = 0; k < 4; k++)
            {
                double sx = k == 0 || k == 3 ? -b.W : b.W, sy = k < 2 ? -b.D : b.D, ex = k < 2 ? b.W : -b.W, ey = k == 1 || k == 2 ? b.D : -b.D, x0 = b.X + b.Ux * sx - b.Uy * sy, y0 = b.Y + b.Uy * sx + b.Ux * sy, dx = b.X + b.Ux * ex - b.Uy * ey - x0, dy = b.Y + b.Uy * ex + b.Ux * ey - y0, l = Math.Sqrt(dx * dx + dy * dy); dx /= l; dy /= l;
                if (w.RoadGap(x0 + dx * l / 2 + dy * 2, y0 + dy * l / 2 - dx * 2, out _) > reach || w.RoadGap(x0 + dx * l / 2 + dy * 0.9, y0 + dy * l / 2 - dx * 0.9, out _) < 0.4) continue; int hid = 0; for (int j = 1; j < 4; j++) if (TownMesh.Built(w, x0 + dx * l * j / 4 + dy * 1.7, y0 + dy * l * j / 4 - dx * 1.7)) hid++; if (hid > 1) continue; // a neighbour stands in front of it
                int bays = Math.Max(1, (int)Math.Round(l / TownMesh.Floor)); yield return new Side { S = s, X = x0, Y = y0, Dx = dx, Dy = dy, L = l, Bays = bays, Bay = l / bays, K = k, Seed = seed, From = (int)(TownMesh.Rnd(seed + k * 31) * 4), Row = seed + k & 1 };
            }
        }

        // ---- pictures ----
        /// <summary>Four corners, each x, y, z: bottom left, top left, top right, bottom right as the picture is seen.</summary>
        static void Card(ModelMaker m, uint col, double u0, double u1, double v0, double v1, double ax, double ay, double az, double bx, double by, double bz, double cx, double cy, double cz, double dx, double dy, double dz)
        {
            int P(double x, double y, double z, double u, double v) { int i = m.V(x, y, z, col); m.Mesh.Uv[2 * i] = (float)u; m.Mesh.Uv[2 * i + 1] = (float)v; return i; }
            m.Mesh.Quad(P(ax, ay, az, u0, v0), P(bx, by, bz, u0, v1), P(cx, cy, cz, u1, v1), P(dx, dy, dz, u1, v0));
        }
        /// <summary>A picture flat against the wall, y0 to y1 along it; lean is how much further its top stands out.</summary>
        static void Flat(ModelMaker m, double y0, double y1, double off, double z0, double z1, double u0, double u1, double v0, double v1, uint col = White, double lean = 0) => Card(m, col, u0, u1, v0, v1, -off, y1, z0, -off - lean, y1, z1, -off - lean, y0, z1, -off, y0, z0);
        const double Edge = 0.003;
        static void Sheet16(ModelMaker m, int i, bool signs, double y0, double y1, double off, double z0, double z1, double lean = 0, uint col = White)
        {
            double u, v, w, h; if (signs) { u = i % 2 / 2.0; v = 1 - (i / 2 + 1) / 8.0; w = 0.5; h = 0.125; } else { u = i % 4 / 4.0; v = 1 - (i / 4 + 1) / 4.0; w = h = 0.25; }
            Flat(m, y0, y1, off, z0, z1, u + Edge, u + w - Edge, v + Edge, v + h - Edge, col, lean);
        }
        /// <summary>Cloths hung over a rail, for the balconies in Painted.cs: half is half the length of the rail, off how far it is from the wall.</summary>
        public static void Washing(SurfaceSet s, double x, double y, double dx, double dy, double half, double off, double rail, int id)
        { var m = new ModelMaker(s.On("kit")).Place(x, y, dx, dy); for (double at = -half; at < half - 0.3;) { double wide = 0.4 + 0.35 * Rnd(id + (int)(at * 20)); if (Rnd(id + (int)(at * 33)) < 0.7) Cloth(m, (int)(Rnd(id + (int)(at * 61)) * 8), at, at + wide, off, rail - 0.4 - 0.4 * Rnd(id + (int)(at * 47)), rail + 0.03); at += wide + 0.1; } }
        /// <summary>Where things are in kit.jpg.</summary>
        static void Cloth(ModelMaker m, int i, double y0, double y1, double off, double z0, double z1, double lean = 0) => Flat(m, y0, y1, off, z0, z1, i % 8 / 8.0 + Edge, (i % 8 + 1) / 8.0 - Edge, 0.75 + Edge, 1 - Edge, White, lean);
        static void Poster(ModelMaker m, int i, double y0, double y1, double off, double z0, double z1, double lean = 0) => Flat(m, y0, y1, off, z0, z1, i % 8 / 8.0 + Edge, (i % 8 + 1) / 8.0 - Edge, 0.5 + Edge, 0.75 - Edge, 0xF4F0E8FF, lean);
        /// <summary>A box with a picture on its sides: 0 wooden crate, 1 basket, 2 rice sack, 3 cardboard.</summary>
        static void Pack(ModelMaker m, int kind, double x, double y, double z, double hx, double hy, double h, double turn = 0, uint col = White)
        {
            double u0 = kind / 4.0 + Edge, u1 = (kind + 1) / 4.0 - Edge, v0 = Edge, v1 = 0.25 - Edge, c = 1 - turn * turn / 2, s = turn; double X(double a, double b) => x + a * hx * c - b * hy * s; double Y(double a, double b) => y + a * hx * s + b * hy * c;
            for (int k = 0; k < 4; k++) { double a0 = k == 0 || k == 3 ? -1 : 1, b0 = k < 2 ? 1 : -1, a1 = k == 0 || k == 1 ? 1 : -1, b1 = k == 0 || k == 3 ? 1 : -1; Card(m, col, u0, u1, v0, v1, X(a0, b0), Y(a0, b0), z, X(a0, b0), Y(a0, b0), z + h, X(a1, b1), Y(a1, b1), z + h, X(a1, b1), Y(a1, b1), z); }
            Card(m, col, u0, u1, v0, v0 + 0.09, X(-1, 1), Y(-1, 1), z + h, X(1, 1), Y(1, 1), z + h, X(1, -1), Y(1, -1), z + h, X(-1, -1), Y(-1, -1), z + h);
        }
        /// <summary>A stain from grime.png: 0 and 1 rain, 2 dust, 3 and 4 peeled paint, 5 soot, 6 a crack, 7 old posters. much: 0 to 1.</summary>
        static void Stain(Side q, int kind, double y0, double y1, double z0, double z1, double much, bool flip = false, double off = 0.02)
        {
            double u0 = kind % 4 / 4.0 + Edge, u1 = (kind % 4 + 1) / 4.0 - Edge, v0 = kind < 4 ? 0.5 + Edge : Edge, v1 = v0 + 0.5 - 2 * Edge; Flat(q.On("grime", 0), y0, y1, off, z0, z1, flip ? u1 : u0, flip ? u0 : u1, v0, v1, 0xFFFFFF00 | (uint)(much * 255));
        }

        // ---- shop fronts: drawn as far as the ordinary details, because the signs are read from far ----
        /// <summary>What a shop sells, by the wall and the bay it is in.</summary>
        static int Shop(Stretch h, Side q, int i) { var a = h.Market ? MarketShops : TownShops; return a[(int)(Rnd(q.Seed * 17 + q.K * 5 + i * 3) * a.Length) % a.Length]; }
        static bool Open(Side q, int i) => !q.Shut(i) || Rnd(q.Seed * 23 + q.K * 11 + i) < 0.6;
        /// <summary>New signs and full shops over the painted shop row, for a building beside a start street. Does nothing anywhere else.</summary>
        public static void Fronts(World w, SurfaceSet s, Building b, int seed)
        {
            if (b.Style > 4 || Painted.Yard(w, b, seed)) return; var h = Of(w, b, seed); if (h == null) return; s.Foot.Hold(w.FloorOf(b));
            foreach (var q in Sides(w, s, b, seed, 22)) for (int i = 0; i < q.Bays; i++)
            {
                double at = (i + 0.5) * q.Bay, half = q.Bay / 2 - 0.12, k = q.Bay / TownMesh.Floor; int shop = Shop(h, q, i); if (b.H > 3.5) { var m = q.On("signs", at); Sheet16(m, shop, true, -half, half, 0.19, 2.68, 3.46, 0.07); var p = q.On("paint", at); p.Box(-half - 0.03, half + 0.03, 0.02, 3.44, 3.49, Black, x: -0.25); p.Box(-half - 0.03, half + 0.03, 0.02, 2.65, 2.69, Black, x: -0.18); }
                double top = Math.Min(2.5, b.H - 0.3); if (!Open(q, i)) continue;
                Sheet16(q.On("stock", at), shop, false, -1.3 * k, 1.3 * k, 0.03, 0.14, top); var f = q.On("paint", at); uint frame = Bright[(seed + i * 3) % Bright.Length]; foreach (int e in new[] { -1, 1 }) f.Slab(e * 1.31 * k, -0.07, 0.05, 0.08, 0.14, top + 0.05, frame); f.Slab(0, -0.07, 1.36 * k, 0.08, top, top + 0.09, frame); // the frame stands out, so the room seems to lie behind it
            }
            s.Foot.Follow();
        }

        // ---- everything else, only close by ----
        /// <summary>What to build close to the player on the start streets, by small square of town. Empty for a race that never comes there.</summary>
        public static Dictionary<long, List<Action<SurfaceSet>>> Plan(World w)
        {
            var o = new Dictionary<long, List<Action<SurfaceSet>>>(); void Put(double x, double y, Action<SurfaceSet> make) { long k = Models.Block(x, y, Cell); if (!o.TryGetValue(k, out var l)) o[k] = l = new List<Action<SurfaceSet>>(); l.Add(make); }
            for (int i = 0; i < w.Buildings.Length; i++)
            {
                var b = w.Buildings[i]; int seed = i + 1; if (b.Behind || b.Style == 5 || b.Style == 6 || b.Style == 8 || b.Style > 9 || Stations.Stands(w, b)) continue; var h = Of(w, b, seed); if (h == null) continue;
                Put(b.X, b.Y, s => { s.Foot.Hold(w.FloorOf(b)); bool own = Painted.Has(w, b); if (Painted.Yard(w, b, seed)) return; foreach (var q in Sides(w, s, b, seed)) { if (b.Style <= 4) Outside(w, h, q, b, own); if (!own) Above(w, h, q, b); } if (!own && !Light && b.Style < 4 && b.H < 24) Roof(s, h, b, seed); s.Foot.Follow(); });
            }
            foreach (var q in TownMesh.Poles(w)) { var h = At(q.X, q.Y, (int)q.On); if (h == null || q.Kind == 2 || !h.Market && q.Kind == 1) continue; var pole = q; Put(q.X, q.Y, s => Tangle(w, s, pole)); }
            foreach (var h in Streets) Open(w, h, Put); return o;
        }

        /// <summary>In front of the shops: goods, traders, people, posters. Everything stays within 0.9 m of the wall, where vehicles cannot come.</summary>
        static void Outside(World w, Stretch h, Side q, Building b, bool painted)
        {
            for (int i = 0; i < q.Bays; i++)
            {
                double at = (i + 0.5) * q.Bay, k = q.Bay / TownMesh.Floor; int id = q.Seed * 31 + q.K * 7 + i, shop = Shop(h, q, i); double r = Rnd(id);
                if (Open(q, i)) { if (r < (h.Market ? 0.85 : 0.6)) Goods(q, shop, at, k, id); }
                else if (r < 0.75) { var m = q.On("kit", at); int n = 1 + (int)(Rnd(id + 5) * 4); for (int j = 0; j < n; j++) { double y = (j - (n - 1) / 2.0) * 0.52 * k, z = 1.0 + 0.25 * Rnd(id + j * 9); Poster(m, (int)(Rnd(id + j * 3) * 8), y - 0.23 * k, y + 0.23 * k, 0.03, z, z + 0.92); } if (h.Market) Trader(q, at, id); }
                else Stain(q, 7, at - 1.2 * k, at + 1.2 * k, 0.6, 2.4, 0.9);
                if (Rnd(id + 11) < (h.Market ? 0.2 : 0.1) * (Light ? 0.4 : 1)) Passers.Stand(q.Out("folk", at + q.Bay * (Rnd(id + 13) - 0.5) * 0.7, 0.82), Passers.Anyone(id * 3 + 1));
                Stain(q, 2, at - q.Bay / 2, at + q.Bay / 2, 0.1, 1.1, 0.85, i % 2 == 0);
                // the cloth or tin shade over the door, built in TownMesh.Dress, gets a striped edge
                double shade = TownMesh.Rnd(q.Seed * 5 + q.K * 13 + i); if (!painted) if (shade >= 0.7 || shade >= 0.42 && h.Market && Rnd(id + 17) < 0.4) Fringe(q.On("kit", at), q.Bay * 0.46, 1.1 + shade * 0.6, 2.2, (q.Seed + i) % 4);
                if (Rnd(id + 19) < (h.Market ? 0.3 : 0.22) && b.H > 6) Hanging(q, at + q.Bay / 2, shop, id);
            }
        }
        /// <summary>A striped edge with round tongues.</summary>
        static void Fringe(ModelMaker m, double half, double off, double z, int kind)
        {
            const int n = 10; for (int j = 0; j < n; j++)
            {
                double y1 = half - 2 * half * j / n, y0 = y1 - 2 * half / n, u = kind / 4.0 + (j % 8 + 0.5) / 32, mid = (y0 + y1) / 2, s = (y1 - y0) * 0.22; Flat(m, y0, y1, off + 0.01, z - 0.2, z + 0.02, u - 0.008, u + 0.008, 0.42, 0.48);
                Card(m, White, u, u, 0.42, 0.44, -off - 0.01, mid + s, z - 0.29, -off - 0.01, y1, z - 0.2, -off - 0.01, y0, z - 0.2, -off - 0.01, mid - s, z - 0.29);
            }
        }
        /// <summary>A small sign that sticks out over the pavement, readable from both sides.</summary>
        static void Hanging(Side q, double at, int shop, int id)
        {
            if (at > q.L - 0.3) return; int pic = shop == 15 ? 0 : shop == 14 || shop == 8 ? 2 : shop == 12 ? 4 : shop == 11 ? 5 : shop == 2 ? 6 : shop == 4 ? 7 : id % 2 == 0 ? 1 : 3; const double z = 3.78, size = 0.86, near = 0.22; var p = q.On("paint", at); p.Bar(0, 0, z + size + 0.06, 0, -near - size - 0.05, z + size + 0.06, 0.03, Black); p.Bar(0, 0, z + size + 0.45, 0, -near - size, z + size + 0.06, 0.015, Black); p.Slab(0, -near - size / 2, 0.035, size / 2 + 0.02, z - 0.02, z + size + 0.02, Black);
            var m = q.On("kit", at); double u0 = pic / 8.0 + Edge, u1 = (pic + 1) / 8.0 - Edge; foreach (int e in new[] { -1, 1 }) { double a = e > 0 ? -near : -near - size, b = e > 0 ? -near - size : -near; Card(m, White, u0, u1, 0.25 + Edge, 0.375 - Edge, a, e * 0.045, z, a, e * 0.045, z + size, b, e * 0.045, z + size, b, e * 0.045, z); }
        }
        /// <summary>Someone sitting on the step of a closed shop with a cloth of small things to sell.</summary>
        static void Trader(Side q, double at, int id)
        {
            if (Rnd(id + 23) > (Light ? 0.25 : 0.6)) return; var m = q.On("kit", at); double c = id % 8 / 8.0; Card(m, White, c + Edge, c + 0.125 - Edge, 0.75 + Edge, 1 - Edge, -0.62, 1.1, 0.19, -0.12, 1.1, 0.19, -0.12, -0.2, 0.19, -0.62, -0.2, 0.19); var p = q.On("paint", at);
            for (int j = 0; j < 14; j++) { double y = 1.0 - j % 7 * 0.17, x = -0.5 + j / 7 * 0.24; uint col = Bright[(int)(Rnd(id + j * 7) * Bright.Length)]; if (id % 3 == 0) Fruit(p, x, y, 0.2, 0.075, col); else p.Slab(y, x, 0.05, 0.08, 0.19, 0.24 + 0.08 * Rnd(id + j), col); }
            p.Slab(-0.75, -0.34, 0.17, 0.17, 0.17, 0.48, Bright[id % Bright.Length]); Passers.Stand(q.Out("folk", at - 0.75, 0.34), Passers.Trader + id / 2 % 2, z: 0.48); // he sits on a crate
        }

        /// <summary>What a shop puts out on its step. The numbers are the places of the signs in signs.jpg.</summary>
        static void Goods(Side q, int shop, double at, double k, int id)
        {
            var p = q.On("paint", at); var m = q.On("kit", at); const double step = 0.17; double side = id % 2 == 0 ? 1 : -1; uint Dye(int j) => Bright[(int)(Rnd(id + j * 13) * Bright.Length)];
            void Rail(double z) { p.Bar(-1.25 * k, -0.42, z, 1.25 * k, -0.42, z, 0.02, Steel); foreach (int e in new[] { -1, 1 }) p.Bar(e * 1.25 * k, 0, z, e * 1.25 * k, -0.42, z, 0.02, Steel); }
            void Shirt(double y, double x, double z, double w, double h, uint col)
            {   // seen from the street; hangs a little askew
                double t = (Rnd(id + (int)(y * 50)) - 0.5) * 0.2; void Piece(double a0, double z0, double a1, double z1, double a2, double z2, double a3, double z3) { int v = p.V(x - t * a0, y + a0 * w, z - z0 * h, ModelMaker.Shade(col, 0.88)); p.V(x - t * a1, y + a1 * w, z - z1 * h, col); p.V(x - t * a2, y + a2 * w, z - z2 * h, col); p.V(x - t * a3, y + a3 * w, z - z3 * h, ModelMaker.Shade(col, 0.88)); p.Mesh.Quad(v, v + 1, v + 2, v + 3); }
                Piece(-0.34, 1, -0.3, 0, 0.3, 0, 0.34, 1); Piece(-0.62, 0.34, -0.3, 0, -0.32, 0.22, -0.5, 0.42); Piece(0.62, 0.34, 0.3, 0, 0.32, 0.22, 0.5, 0.42);
            }
            void Table(double y, double half, uint col) { p.Slab(y, -0.38, half, 0.24, step + 0.62, step + 0.67, col); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Slab(y + e * (half - 0.05), -0.38 + f * 0.19, 0.025, 0.025, step, step + 0.62, col); }
            void Bucket(double y, double x, double z, double r, double h, uint col) => p.Rod(x, y, z, x, y, z + h, r * 0.72, r, col, 8);
            void Seat(double y, uint col) { p.Slab(y, -0.4, 0.2, 0.2, step + 0.4, step + 0.44, col); p.Slab(y, -0.21, 0.2, 0.02, step + 0.44, step + 0.86, col); foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) p.Slab(y + e * 0.17, -0.4 + f * 0.17, 0.022, 0.022, step, step + 0.4, col); }
            void Stand(int pic, double y) { foreach (int e in new[] { -1, 1 }) p.Bar(y + e * 0.27, -0.72, step, y + e * 0.27, -0.5, step + 1.08, 0.02, Wood); Poster(m, pic, y - 0.26, y + 0.26, 0.74, step + 0.08, step + 1.05, -0.2); }
            switch (shop)
            {
                case 0: case 8: Rail(2.28); for (int j = 0; j < 5; j++) { if (j == 2 && id % 3 != 0) continue; double y = (j - 2) * 0.5 * k; Cloth(m, id + j * 3, y - 0.22 * k, y + 0.22 * k, 0.43 + j % 2 * 0.05, 1.05 - 0.25 * Rnd(id + j), 2.28); } // kanga and kitenge
                    if (shop == 0) { for (int j = 0; j < 6; j++) p.Slab(side * 0.9 * k, -0.36, 0.26, 0.19, step + j * 0.09, step + j * 0.09 + 0.08, Dye(j)); }
                    else { Table(side * 0.7 * k, 0.42, Wood); p.Slab(side * 0.7 * k, -0.36, 0.2, 0.06, step + 0.67, step + 0.72, Black); p.Slab(side * 0.7 * k + 0.15, -0.36, 0.045, 0.05, step + 0.72, step + 0.95, Black); p.Slab(side * 0.7 * k, -0.36, 0.19, 0.045, step + 0.9, step + 0.98, Black); Cloth(m, id, side * 0.7 * k - 0.36, side * 0.7 * k + 0.02, 0.63, step + 0.3, step + 0.68); } break;
                case 1: Rail(2.3); for (int j = 0; j < 8; j++) { double y = (j - 3.5) * 0.31 * k; if (Math.Abs(y) < 0.3 && id % 2 == 0) continue; Shirt(y, -0.42 - j % 2 * 0.06, 2.28, 0.4, 0.55 + 0.2 * Rnd(id + j), Dye(j)); } for (int j = 0; j < 3; j++) Shirt(side * (0.55 + j * 0.3) * k, -0.36, 1.45, 0.36, 0.5, Dye(j + 9)); break;
                case 2: for (int row = 0; row < 3; row++) { double z = step + 0.25 + row * 0.32, x = -0.62 + row * 0.18; p.Slab(side * 0.55 * k, x, 0.75 * k, 0.1, z - 0.03, z, Wood); for (int j = 0; j < 7; j++) { double y = side * 0.55 * k + (j - 3) * 0.21 * k; uint c = Dye(j / 2 + row * 5); p.Box(y - 0.045, y + 0.045, 0.12, z, z + 0.12, c, y - 0.04, y + 0.04, 0.05, x: x); } } foreach (int e in new[] { -1, 1 }) p.Bar(side * 0.55 * k + e * 0.76 * k, -0.7, step, side * 0.55 * k + e * 0.76 * k, -0.2, step + 1.0, 0.025, Wood); break;
                case 3: for (int j = 0; j < 4; j++) { double y = side * (1.1 - j * 0.36) * k; uint c = Dye(j); int n = 1 + (int)(Rnd(id + j) * 4); for (int e = 0; e < n; e++) Bucket(y, -0.38, step + e * 0.11 + (e > 0 ? 0.14 : 0), 0.17, e > 0 ? 0.13 : 0.27, e % 2 == 0 ? c : Dye(j + 5)); } for (int j = 0; j < 4; j++) p.Rod(-0.13, (j - 1.5) * 0.55 * k, 2.12, -0.2, (j - 1.5) * 0.55 * k, 2.1, 0.23, 0.17, j % 2 == 0 ? 0xC4CACE70u : Dye(j + 2), 8, true); break; // buckets below, basins above
                case 4: p.Slab(side * 0.6 * k, -0.38, 0.6 * k, 0.24, step, step + 0.5, 0x2F7FC1D0); p.Slab(side * 0.6 * k, -0.38, 0.58 * k, 0.22, step + 0.5, step + 0.86, 0xA9C8D430); for (int j = 0; j < 7; j++) p.Slab(side * 0.6 * k + (j - 3) * 0.15 * k, -0.42, 0.04, 0.1, step + 0.86, step + 0.885, j % 3 == 0 ? Black : Dye(j)); Stand(4, -side * 0.85 * k); break;
                case 5: for (int j = 0; j < 5; j++) { double y = (j - 2) * 0.5 * k; if (j == 2) continue; Pack(m, id % 3 == 0 ? 1 : 2, -0.38, y, step, 0.2, 0.21, 0.36); uint c = j % 5 == 0 ? 0xC9421FFFu : j % 5 == 1 ? 0xE0A020FFu : j % 5 == 3 ? 0xF1E6CAFFu : 0x7A4A24FFu; p.Rod(-0.38, y, step + 0.34, -0.38, y, step + 0.56, 0.21, 0.02, c, 9); } break;
                case 6: for (int j = 0; j < 4; j++)
                    {   // crates tipped towards the street, full of fruit
                        double y = (j - 1.5) * 0.62 * k; if (j == 1 && id % 2 == 0) continue; Pack(m, 0, -0.36, y, step, 0.22, 0.27, 0.34 + j % 2 * 0.18, 0, White); double z = step + 0.38 + j % 2 * 0.18; uint c = j == 0 ? 0xF39A1EC0u : j == 1 ? 0xD6402FB0u : j == 2 ? 0x7FB23AC0u : 0xE8C52AC0u; for (int e = 0; e < 9; e++) Fruit(p, -0.5 + e / 3 * 0.14, y + (e % 3 - 1) * 0.165, z - 0.04 + e / 3 * 0.035, 0.092, ModelMaker.Shade(c, 0.88 + 0.12 * Rnd(id + e)));
                    }
                    for (int j = 0; j < 3; j++) for (int e = 0; e < 5; e++) p.Rod(-0.4 - 0.06 * (e % 2), (j - 1) * 0.85 * k + (e - 2) * 0.05, 1.98 - 0.05 * e, -0.44, (j - 1) * 0.85 * k + (e - 2) * 0.08, 1.8 - 0.06 * e, 0.03, 0.014, 0xE3C22CD0, 3); break; // bananas on a string
                case 7: for (int j = 0; j < 5; j++) { double y = (j - 2) * 0.48 * k, z = 2.02 - j % 2 * 0.18; uint c = Dye(j); p.Rod(-0.1, y, z, -0.24, y, z, 0.19, 0.19, c, 9); for (int e = 0; e < 9; e++) { double a = e * Math.PI * 2 / 9, a1 = (e + 1) * Math.PI * 2 / 9; int v = p.V(-0.24, y + Math.Cos(a) * 0.1, z + Math.Sin(a) * 0.1, c); p.V(-0.24, y + Math.Cos(a) * 0.19, z + Math.Sin(a) * 0.19, c); p.V(-0.24, y + Math.Cos(a1) * 0.19, z + Math.Sin(a1) * 0.19, c); p.V(-0.24, y + Math.Cos(a1) * 0.1, z + Math.Sin(a1) * 0.1, c); p.Mesh.Quad(v, v + 1, v + 2, v + 3); } } // coils of cable
                    for (int j = 0; j < 7; j++) p.Bar(side * (0.95 + 0.05 * j) * k, -0.5 + j % 3 * 0.07, step, side * (0.95 + 0.05 * j) * k, -0.08, 2.1 - 0.1 * (j % 4), 0.022, j % 2 == 0 ? 0xE6E6E0D0u : 0xE87A2CD0u); Pack(m, 3, -0.36, -side * 0.8 * k, step, 0.22, 0.26, 0.36, 0.1); break;
                case 9: Rail(2.26); for (int j = 0; j < 6; j++) { double y = (j - 2.5) * 0.42 * k, z = 1.62 + j % 2 * 0.1; uint c = Dye(j); p.Box(y - 0.16, y + 0.16, 0.08, z, z + 0.36, c, y - 0.12, y + 0.12, 0.05, x: -0.42); p.Box(y - 0.11, y + 0.11, 0.1, z + 0.04, z + 0.18, ModelMaker.Shade(c, 0.75), x: -0.42); foreach (int e in new[] { -1, 1 }) p.Bar(y + e * 0.07, -0.42, z + 0.34, y, -0.42, 2.26, 0.012, Black); }
                    for (int j = 0; j < 3; j++) p.Box(side * (0.3 + j * 0.4) * k - 0.17, side * (0.3 + j * 0.4) * k + 0.17, 0.13, step + 0.05, step + 0.55 + j * 0.1, Dye(j + 7), x: -0.36); break;
                case 10: for (int j = 0; j < 2; j++) { double y = side * (0.5 + j * 0.62) * k; foreach (int e in new[] { -1, 1 }) p.Bar(y + e * 0.3, -0.68, step, y + e * 0.3, -0.24, step + 1.35, 0.02, Wood); for (int e = 0; e < 3; e++) for (int f = 0; f < 2; f++) { double z = step + 0.3 + e * 0.34; Poster(m, (e + f + j) % 3 == 0 ? 7 : (id + e * 2 + f) % 8, y + (f - 1) * 0.29, y + (f - 1) * 0.29 + 0.26, 0.6 - e * 0.11, z, z + 0.32, -0.1); } } break; // newspapers and magazines
                case 11: { double y = side * 0.35 * k; uint c = id % 3 == 0 ? 0xC8332BC0u : id % 3 == 1 ? 0x2F6FA8C0u : 0xEFEBE0C0u; p.Rod(-0.42, y, step + 0.68, -0.42, y, step + 0.72, 0.33, 0.33, c, 12, true); p.Rod(-0.42, y, step, -0.42, y, step + 0.68, 0.04, 0.04, c, 6); foreach (int e in new[] { -1, 1 }) Seat(y + e * 0.68, c); for (int j = 0; j < 2; j++) p.Rod(-0.5 + j * 0.16, y - 0.1 + j * 0.22, step + 0.72, -0.5 + j * 0.16, y - 0.1 + j * 0.22, step + 0.8, 0.035, 0.045, 0xF8F5EC90, 7, true, 0x5A2F1AFF); if (!Light && id % 2 == 0) Passers.Stand(q.Out("folk", at + y - 0.68, 0.42), Passers.Trader + id / 4 % 2, z: step + 0.47); break; }
                case 12: Stand(id % 2 == 0 ? 0 : 6, side * 0.9 * k); break;
                case 13: for (int j = 0; j < 3; j++) { double y = side * (0.45 + j * 0.42) * k, z = 0.42 + 0.14 * (j % 2); p.Rod(-0.38, y, step, -0.38, y, step + z, 0.1, 0.17, 0x7A3F1EE0, 10); p.Rod(-0.38, y, step + z, -0.38, y, step + z + 0.03, 0.18, 0.18, 0xF1E0BCF0, 10, true); } for (int j = 0; j < 3; j++) { double y = -side * (0.1 + j * 0.5) * k; Cloth(m, id + j * 5, y - 0.2 * k, y + 0.2 * k, 0.14, 1.5, 2.2, 0.05); } // drums and paintings
                    for (int j = 0; j < 2; j++) { double y = -side * (0.6 + j * 0.45) * k, z = 1.0 + j * 0.2; p.Rod(-0.38, y, step + z * 0.45, -0.42, y, step + z * 0.9, 0.05, 0.03, 0x5B3018E0, 6); p.Box(y - 0.05, y + 0.11, 0.035, step + z * 0.88, step + z, 0x5B3018E0, x: -0.42); p.Box(y - 0.16, y + 0.06, 0.05, step + z * 0.36, step + z * 0.5, 0x5B3018E0, x: -0.38); foreach (int e in new[] { -1, 1 }) p.Bar(y - 0.05 + e * 0.08, -0.38, step, y - 0.05 + e * 0.07, -0.38, step + z * 0.4, 0.016, 0x5B3018E0); } break; // carved giraffes
                case 14: Stand(0, side * 0.95 * k); Seat(-side * 0.8 * k, 0xD8487EC0); break;
                default: { double y = side * 1.0 * k; p.Rod(-0.4, y, step, -0.4, y, step + 0.36, 0.15, 0.21, 0xB5643CF0, 10); Models.Bush(q.S, q.X + q.Dx * (at + y) + q.Dy * 0.4, q.Y + q.Dy * (at + y) - q.Dx * 0.4, 0.42, 0.9, id % 2, id, step + 0.3); Stand(5, -side * 0.9 * k); break; }
            }
        }

        /// <summary>On the upper floors: washing, plants, dishes, coolers, window bars, pipes, cables, and what the rain and the sun did to the paint.</summary>
        static void Above(World w, Stretch h, Side q, Building b)
        {
            bool low = b.Style == 9 || b.Style == 7 || b.Style == 4, glass = !low && b.Style == 3 && b.H > 17; if (b.Style == 7) return; double z0 = low ? 0 : TownMesh.Ground; int floors = low ? 1 : Math.Max(1, (int)Math.Round((b.H - z0) / TownMesh.Floor)); double high = (b.H - z0) / floors; bool named = Named(w, q);
            if (!low && !glass) for (int f = 0; f < floors && f < (Light ? 3 : 6); f++) for (int i = 0; i < q.Bays; i++)
            {
                int pic = q.Bays - 1 - i, id = q.Seed * 41 + q.K * 13 + f * 101 + i * 7; double at = (i + 0.5) * q.Bay, z = z0 + f * high, k = q.Bay / TownMesh.Floor, r = Rnd(id); var p = q.On("paint", at); bool balcony = pic % 2 == 0 && (b.Style == 0 || b.Style == 2);
                if (balcony)
                {
                    double rail = z + 0.12 + 1.05, y = -1.2 * k; if (r < (h.Market ? 0.55 : 0.2)) { var m = q.On("kit", at); while (y < 0.9 * k) { double wide = (0.32 + 0.4 * Rnd(id + (int)(y * 20))) * k; if (Rnd(id + (int)(y * 33)) < 0.7) { double drop = 0.45 + 0.45 * Rnd(id + (int)(y * 47)); Cloth(m, (int)(Rnd(id + (int)(y * 61)) * 8), y, y + wide, 0.94, rail - drop, rail + 0.02); Cloth(m, (int)(Rnd(id + (int)(y * 61)) * 8), y, y + wide, 0.86, rail - drop * 0.6, rail + 0.02); } y += wide + 0.08; } } // washing over the rail
                    else if (r < 0.62 && f < 4) for (int j = 0; j < 3; j++) { double a = at + (j - 1) * 0.8 * k; q.On("paint", a).Slab(0, -0.72, 0.17, 0.1, z + 0.26, z + 0.48, 0xB5643CF0); Models.Bush(q.S, q.X + q.Dx * a + q.Dy * 0.75, q.Y + q.Dy * a - q.Dx * 0.75, 0.42, 0.72, j == id % 3 ? 1 : 0, id + j, z + 0.42); }
                    Stain(q, id % 2, at - 1.35 * k, at + 1.35 * k, z - 1.5, z - 0.02, 0.8, id % 3 == 0);
                }
                else
                {
                    double lo = z + high * 0.32, hi = z + high * 0.77, half = 0.8 * k; if (r < 0.75) Stain(q, id % 2, at - half * 1.15, at + half * 1.15, Math.Max(z0, lo - 1.6), lo - 0.08, 0.55 + 0.4 * Rnd(id + 3), id % 3 == 0);
                    if (Rnd(id + 5) < 0.3 && f < (Light ? 1 : 3) && b.Style != 1) { uint bar = id % 3 == 0 ? 0xE9E4D6D0u : 0x33312FD0u; void Strip(double x0, double y0, double s0, double x1, double y1, double s1, double ty, double tz) { int v = p.V(x0, y0 - ty, s0 - tz, bar); p.V(x0, y0 + ty, s0 + tz, bar); p.V(x1, y1 + ty, s1 + tz, bar); p.V(x1, y1 - ty, s1 - tz, bar); p.Mesh.Quad(v, v + 1, v + 2, v + 3); } for (int j = 0; j <= 8; j++) { double y = (j / 4.0 - 1) * half; Strip(-0.27, y, lo, -0.27, y, hi, 0.013, 0); } for (int j = 0; j < 4; j++) { double s = lo + (hi - lo) * j / 3; Strip(-0.27, -half, s, -0.27, half, s, 0, 0.013); foreach (int e in new[] { -1, 1 }) Strip(0, e * half, s, -0.27, e * half, s, 0, 0.013); } } // a cage of bars, as nearly every lower window has
                    if (r > 0.6) { double y = (id % 2 == 0 ? 1 : -1) * 1.18 * k, s = lo - 0.35; Cooler(p, y, s); Stain(q, 1, at + y - 0.5, at + y + 0.5, Math.Max(z0, s - 1.9), s, 0.95); }
                }
                double t = Rnd(id + 7); if (t < (h.Market ? 0.16 : 0.07)) Dish(p, (id % 2 == 0 ? 1 : -1) * 1.45 * k, z + high * 0.55, 0.3 + 0.12 * Rnd(id + 9)); if (t > 0.87) Stain(q, 3 + id % 2, at - 1.3 * k + 0.6 * t, at + 0.7 * t, z + 0.3, z + 2.2, 0.75, id % 2 == 0, 0.024); else if (t > 0.82) Stain(q, 6, at - 0.9, at + 0.9, z + 0.2, z + 2.9, 0.8, id % 2 == 0, 0.024);
            }
            if (!glass) for (int i = 0; i < q.Bays; i++) { int id = q.Seed * 43 + q.K * 17 + i; double at = (i + 0.5) * q.Bay, top = low ? b.H : b.H - 0.3; if (Rnd(id) < 0.8) Stain(q, id % 2, at - q.Bay / 2, at + q.Bay / 2, Math.Max(low ? 0.8 : z0, top - 1.2 - 1.6 * Rnd(id + 1)), top, 0.8, id % 4 < 2, 0.026); if (b.Style == 9) Stain(q, 2, at - q.Bay / 2, at + q.Bay / 2, 0, 1.1, 1, i % 2 == 0, 0.026); }
            if (low || glass) return;
            // a rain pipe down one corner, and the electricity: meters, a riser, and cables along the wall
            if (Rnd(q.Seed * 7 + q.K) < 0.6) { var p = q.On("paint", q.L - 0.3); const uint pipe = 0xD8D2C2E0; p.Bar(0, -0.09, z0 + 0.15, 0, -0.09, b.H - 0.3, 0.055, pipe); for (double z = z0 + 1; z < Math.Min(b.H - 1, 16); z += 2.4) p.Slab(0, -0.07, 0.09, 0.07, z, z + 0.06, 0x8E8A80E0); }
            if (named || !h.Market && Rnd(q.Seed * 7 + q.K + 50) < 0.5) return; double from = TownMesh.Ground + 0.42; int wires = h.Market ? 4 : 2; for (int j = 0; j < wires; j++) { double z = from + j * 0.07; int spans = Math.Max(1, (int)Math.Round(q.L / 4.5)); for (int e = 0; e < spans; e++) { double a = q.L * e / spans, c = q.L * (e + 1) / spans, off = 0.1 + 0.05 * (j % 3); TownMesh.Wire(q.S, q.X + q.Dx * a + q.Dy * off, q.Y + q.Dy * a - q.Dx * off, z, q.X + q.Dx * c + q.Dy * off, q.Y + q.Dy * c - q.Dx * off, z, 0.05 + 0.22 * Rnd(q.Seed + j * 11 + e * 5)); } }
            if (q.L > 5) { double a = q.L * (0.25 + 0.5 * Rnd(q.Seed + 77)); a = Math.Round(a / q.Bay) * q.Bay; if (a < 0.7 || a > q.L - 0.7) return; var p = q.On("paint", a); for (int j = 0; j < 3; j++) { p.Slab((j - 1) * 0.3, -0.09, 0.12, 0.09, from + 0.45, from + 0.82, 0xB4B8B6D0); p.Slab((j - 1) * 0.3, -0.185, 0.06, 0.005, from + 0.62, from + 0.74, 0x2A3A4450); } p.Bar(0, -0.08, from, 0, -0.08, Math.Min(b.H - 0.5, from + 9), 0.03, 0x3A3A3CE0); }
        }
        /// <summary>True when a real name is written on this wall: nothing may hang in front of it.</summary>
        static bool Named(World w, Side q) { foreach (var n in w.Data.named) { double x = n.x / 10.0 - q.X, y = n.y / 10.0 - q.Y, a = x * q.Dx + y * q.Dy, o = x * q.Dy - y * q.Dx; if (a > -1 && a < q.L + 1 && Math.Abs(o) < 2) return true; } return false; }
        /// <summary>The upper half of a round thing, resting in or on something.</summary>
        static void Fruit(ModelMaker p, double x, double y, double z, double r, uint col)
        {
            const int n = 6; int o = p.Mesh.Count; for (int i = 0; i < 2; i++) for (int j = 0; j < n; j++) { double a = j * Math.PI * 2 / n; p.V(x + Math.Cos(a) * r * (i == 0 ? 1 : 0.72), y + Math.Sin(a) * r * (i == 0 ? 1 : 0.72), z + (i == 0 ? 0 : r * 0.72), ModelMaker.Shade(col, i == 0 ? 0.8 : 0.96)); } int top = p.V(x, y, z + r, col);
            for (int j = 0; j < n; j++) { int k = (j + 1) % n; p.Mesh.Quad(o + j, o + n + j, o + n + k, o + k); p.Mesh.Tri.Add(o + n + j); p.Mesh.Tri.Add(top); p.Mesh.Tri.Add(o + n + k); }
        }
        /// <summary>A flat round plate that looks out from the wall.</summary>
        static void Disc(ModelMaker p, double x, double y, double z, double r, uint col, int n) { int o = p.V(x, y, z, col); for (int j = 0; j < n; j++) { double a = j * Math.PI * 2 / n; p.V(x, y + Math.Cos(a) * r, z + Math.Sin(a) * r, col); } for (int j = 0; j < n; j++) { p.Mesh.Tri.Add(o); p.Mesh.Tri.Add(o + 1 + j); p.Mesh.Tri.Add(o + 1 + (j + 1) % n); } }
        static void Cooler(ModelMaker p, double y, double z)
        {
            p.Slab(y, -0.24, 0.4, 0.17, z, z + 0.56, 0xE4E3DAC0); Disc(p, -0.415, y + 0.1, z + 0.28, 0.22, 0x33363AC0, 10); Disc(p, -0.425, y + 0.1, z + 0.28, 0.07, 0xB9BEC2C0, 5);
        }
        static void Dish(ModelMaker p, double y, double z, double r)
        {
            p.Bar(y, 0, z - 0.1, y, -0.3, z, 0.025, Steel); p.Rod(-0.36, y, z, -0.56, y + 0.08, z + 0.13, 0.08, r, 0xDEDDD6E0, 10); p.Bar(y, -0.42, z - r * 0.7, y + 0.12, -0.92, z + 0.2, 0.012, Steel); p.Bar(y + 0.12, -0.92, z + 0.16, y + 0.12, -0.92, z + 0.25, 0.05, 0xF0EEE6D0);
        }
        /// <summary>On flat roofs: masts, washing lines, and columns with bare iron, waiting for the next floor.</summary>
        static void Roof(SurfaceSet s, Stretch h, Building b, int seed)
        {
            ModelMaker On(string surface, double uv = 0) => new ModelMaker(s.On(surface)) { Uv = uv }.Place(b.X, b.Y, b.Ux, b.Uy); if (TownMesh.Pitched(b, seed) || b.W < 2 || b.D < 2) return; var p = On("paint"); double z = b.H;
            if (Rnd(seed * 3) < (h.Market ? 0.4 : 0.15)) { var c = On("concrete", 0.4); foreach (int e in new[] { -1, 1 }) for (int j = 0; j < 3; j++) { double y = (j - 1) * (b.W - 0.35), x = e * (b.D - 0.35), t = z + 1.2 + 0.7 * Rnd(seed + j + e); c.Slab(y, x, 0.17, 0.17, z, t, 0xCFC8BAFF); foreach (int f in new[] { -1, 1 }) foreach (int g in new[] { -1, 1 }) p.Bar(y + f * 0.1, x + g * 0.1, t, y + f * (0.1 + 0.08 * Rnd(seed + j)), x + g * 0.12, t + 0.7 + 0.3 * Rnd(seed + f + g * 3 + j), 0.014, 0x8A4A2CF0); } }
            if (Rnd(seed * 5) < 0.6) { double y = b.W * (Rnd(seed + 4) - 0.5), x = b.D * (Rnd(seed + 6) - 0.5), t = z + 3 + 1.5 * Rnd(seed); p.Bar(y, x, z, y, x, t, 0.03, Steel); p.Bar(y - 0.8, x, t - 0.1, y + 0.8, x, t - 0.1, 0.015, Steel); for (int j = 0; j < 7; j++) p.Bar(y - 0.75 + j * 0.25, x - 0.45 + j * 0.03, t - 0.1, y - 0.75 + j * 0.25, x + 0.45 - j * 0.03, t - 0.1, 0.01, Steel); }
            if (Rnd(seed * 9) < (h.Market ? 0.55 : 0.15)) { var m = On("kit"); double x = b.D - 0.5; foreach (int e in new[] { -1, 1 }) p.Bar(e * (b.W - 0.6), x, z, e * (b.W - 0.6), x, z + 2.3, 0.03, Steel); p.Bar(-b.W + 0.6, x, z + 2.2, b.W - 0.6, x, z + 2.2, 0.01, Black); for (double y = -b.W + 0.8; y < b.W - 1.4; y += 0.85) if (Rnd(seed + (int)(y * 10)) < 0.75) Cloth(m, (int)(Rnd(seed + (int)(y * 17)) * 8), y, y + 0.7, -x, z + 1.0, z + 2.2); }
        }
        /// <summary>The knot of cables on a power pole: boxes, coils, and lines to the houses around it.</summary>
        static void Tangle(World w, SurfaceSet s, TownMesh.Pole q)
        {
            var p = new ModelMaker(s.On("paint")).Place(q.X, q.Y, q.Tx, q.Ty); int seed = (int)(q.X * 3 + q.Y * 7), n = 0; seed = Math.Abs(seed); p.Slab(0.2, 0, 0.09, 0.14, 5.2, 5.7, 0x9AA0A0D0); p.Slab(-0.2, 0, 0.09, 0.12, 5.6, 5.95, 0x4A4E52D0); for (int j = 0; j < 3; j++) p.Rod(0.12, 0.02, 6.1 + j * 0.16, 0.17, 0.02, 6.1 + j * 0.16, 0.2 + 0.04 * j, 0.22 + 0.04 * j, Black, 9);
            var near = w.BuildingsNear(q.X, q.Y); if (near == null) return; foreach (int i in near)
            {
                var b = w.Buildings[i]; if (n >= 4 || b.Behind || b.Style == 10 || b.H < 5 || Painted.Has(w, b) || Stations.Stands(w, b)) continue; double dx = q.X - b.X, dy = q.Y - b.Y, a = Math.Max(-b.W + 0.3, Math.Min(b.W - 0.3, dx * b.Ux + dy * b.Uy)), c = Math.Max(-b.D, Math.Min(b.D, -dx * b.Uy + dy * b.Ux)), x = b.X + b.Ux * a - b.Uy * c, y = b.Y + b.Uy * a + b.Ux * c, far = Math.Sqrt((x - q.X) * (x - q.X) + (y - q.Y) * (y - q.Y)); if (far > 17 || far < 1) continue; n++;
                for (int j = 0; j < 3; j++) { double z = Math.Min(b.H - 0.4, 4.3 + 1.1 * j + Rnd(seed + n * 5 + j)), e = (j - 1) * 0.8; TownMesh.Wire(s, q.X, q.Y, 6.4 + j * 0.3, x + b.Ux * e, y + b.Uy * e, w.FloorOf(b) + z - w.Ground(x, y), 0.25 + 0.5 * Rnd(seed + n + j * 3)); }
            }
        }

        /// <summary>Open ground too far from the road for any vehicle: carts, crates and sacks at the market; benches and flower tubs in town.</summary>
        static void Open(World w, Stretch h, Action<double, double, Action<SurfaceSet>> put)
        {
            // first a food stall or a loaded cart every now and then beside the roads of this race, where everybody passes them
            var taken = new List<(double X, double Y)>(); bool Far(double x, double y, double room) { foreach (var q in taken) if ((q.X - x) * (q.X - x) + (q.Y - y) * (q.Y - y) < room * room) return false; return true; }
            foreach (var route in w.Routes) foreach (var way in route.Ways) for (double at = 6; at < Math.Min(way.Line.Length, 420); at += 2.5)
            {
                way.Line.Sample(at, out var x0, out var y0, out var tx, out var ty); if ((x0 - h.X) * (x0 - h.X) + (y0 - h.Y) * (y0 - h.Y) > h.R * h.R) continue;
                foreach (int e in new[] { -1, 1 }) for (double off = World.Verge + 2; off < 17; off += 1.1)
                {
                    double x = x0 - ty * off * e, y = y0 + tx * off * e; if (w.RoadGap(x, y, out _) < World.Verge + 1.8 || w.InWater(x, y) || !Far(x, y, 24) || !Clear(w, x, y, 1.9)) continue;
                    int id = 7 * (int)(Math.Abs(x) + Math.Abs(y) * 3) + taken.Count * 2 + 1; bool food = taken.Count % 2 == 0; taken.Add((x, y)); double hx = food ? tx * e : tx, hy = food ? ty * e : ty; // the front of a stall looks at the road
                    put(x, y, s => { var p = new ModelMaker(s.On("paint")).Place(x, y, hx, hy); var m = new ModelMaker(s.On("kit")).Place(x, y, hx, hy); if (food) Food(p, m, new ModelMaker(s.On("folk")).Place(x, y, hx, hy), id); else Cart(p, m, id); }); break;
                }
            }
            int n = 0; for (double gx = h.X - 120; gx < h.X + 120; gx += 5.5) for (double gy = h.Y - 120; gy < h.Y + 120; gy += 5.5)
            {
                int id = Math.Abs((int)(gx * 13) + (int)(gy * 7)); double x = gx + 2 * Rnd(id), y = gy + 2 * Rnd(id + 1), gap = w.RoadGap(x, y, out int road); if (gap < World.Verge + 1.8 || gap > 17 || road < 0 || Rnd(id + 2) > (h.Market ? 0.6 : 0.35) || w.InWater(x, y) || !Far(x, y, 4.5) || !Clear(w, x, y, 1.9) || ++n > 40) continue;
                w.Along(road, x, y, out double tx, out double ty); double turn = Rnd(id + 3) - 0.5, hx = tx - ty * turn, hy = ty + tx * turn, l = Math.Sqrt(hx * hx + hy * hy); hx /= l; hy /= l; put(x, y, s => { var p = new ModelMaker(s.On("paint")).Place(x, y, hx, hy); var m = new ModelMaker(s.On("kit")).Place(x, y, hx, hy); if (h.Market) { if (id % 3 == 0) Cart(p, m, id); else Pile(p, m, new ModelMaker(s.On("folk")).Place(x, y, hx, hy), id); } else if (id % 2 == 0) Bench(p); else Tub(s, p, x, y, id); });
            }
        }
        static bool Clear(World w, double x, double y, double room)
        {
            var near = w.BuildingsNear(x, y); if (near != null) foreach (int i in near) { var b = w.Buildings[i]; double dx = x - b.X, dy = y - b.Y; if (Math.Abs(dx * b.Ux + dy * b.Uy) < b.W + room && Math.Abs(-dx * b.Uy + dy * b.Ux) < b.D + room) return false; }
            foreach (var q in w.Data.landmarks) { double dx = x - q.x / 10.0, dy = y - q.y / 10.0, r = Math.Max(q.w, q.d) / 10.0 + room; if (dx * dx + dy * dy < r * r) return false; }
            foreach (var q in w.Data.waits ?? new SpotData[0]) { double dx = x - q.x / 10.0, dy = y - q.y / 10.0, r = q.d / 10.0 + room; if (dx * dx + dy * dy < r * r) return false; }
            var t = w.Data.trees; for (int i = 0; i + 3 < t.Length; i += 4) { double dx = x - t[i] / 10.0, dy = y - t[i + 1] / 10.0; if (dx * dx + dy * dy < 7) return false; }
            foreach (var q in w.Boards) { double dx = x - q.x / 10.0, dy = y - q.y / 10.0; if (dx * dx + dy * dy < 16) return false; } return true;
        }
        /// <summary>A worn plank with its grain, lying flat: half sizes hx across and hy along.</summary>
        static void Plank(ModelMaker m, double x, double y, double z, double hx, double hy, uint col = White) => Card(m, col, 0.03, 0.22, 0.207, 0.238, x - hx, y - hy, z, x + hx, y - hy, z, x + hx, y + hy, z, x - hx, y + hy, z);
        /// <summary>A bicycle wheel with thin spokes.</summary>
        static void Spokes(ModelMaker p, double x, double y, double r)
        {
            int n = Light ? 12 : 18, wires = Light ? 6 : 12; double Y(double a, double k) => y + Math.Cos(a) * r * k; double Z(double a, double k) => r + 0.02 + Math.Sin(a) * r * k;
            for (int j = 0; j < n; j++) { double a = j * Math.PI * 2 / n, b = (j + 1) * Math.PI * 2 / n; p.Bar(Y(a, 1), x, Z(a, 1), Y(b, 1), x, Z(b, 1), 0.026, 0x1A1A1CF0); p.Bar(Y(a, 0.9), x, Z(a, 0.9), Y(b, 0.9), x, Z(b, 0.9), 0.014, Steel); }
            for (int j = 0; j < wires; j++) { double a = j * Math.PI * 2 / wires; p.Rod(x, y, r + 0.02, x, Y(a, 0.9), Z(a, 0.9), 0.006, 0.006, Steel, 3); } p.Rod(x - 0.07, y, r + 0.02, x + 0.07, y, r + 0.02, 0.035, 0.035, Steel, 6, true);
        }
        /// <summary>A bunch of bananas lying on its side, every finger bent.</summary>
        static void Bananas(ModelMaker p, double x, double y, double z, uint col, int id)
        {
            int n = Light ? 8 : 14; p.Rod(x, y - 0.2, z + 0.1, x, y + 0.26, z + 0.13, 0.022, 0.016, 0x6B5A2EF0, 4);
            for (int j = 0; j < n; j++) { double a = (j % 7 - 3) * 0.42 + 0.1 * Rnd(id + j), c = Math.Sin(a), d = Math.Cos(a), y0 = y - 0.13 + j / 7 * 0.17 + 0.02 * Rnd(id + j * 3); uint q = ModelMaker.Shade(col, 0.86 + 0.16 * Rnd(id + j * 5)); p.Rod(x + c * 0.03, y0, z + 0.1 + d * 0.03, x + c * 0.14, y0 + 0.03, z + 0.1 + d * 0.1, 0.018, 0.028, q, 5); p.Rod(x + c * 0.14, y0 + 0.03, z + 0.1 + d * 0.1, x + c * 0.2, y0 + 0.12, z + 0.1 + d * 0.13, 0.028, 0.008, q, 5); }
        }
        /// <summary>A full woven sack lying down, tied at both ends.</summary>
        static void Bag(ModelMaker m, double x, double y, double z, double rx, double ry, double rz, uint col)
        {
            const int seg = 10, rings = 6; int o = m.Mesh.Count; double P(double v) => Math.Sign(v) * Math.Pow(Math.Abs(v), 0.75);
            for (int i = 0; i <= rings; i++) for (int k = 0; k <= seg; k++)
            {
                double t = 2 * Math.PI * k / seg, along = 2.0 * i / rings - 1, fat = i == 0 || i == rings ? 0.22 : Math.Pow(1 - Math.Pow(Math.Abs(along), 3.2), 0.5) * (1 + 0.05 * Math.Sin(i * 2.1 + k % seg * 1.7 + x * 9)); int v = m.V(x + P(Math.Cos(t)) * rx * fat, y + along * ry, z + P(Math.Sin(t)) * rz * fat, ModelMaker.Shade(col, 0.88 + 0.12 * Math.Sin(t)));
                m.Mesh.Uv[2 * v] = (float)(0.51 + 0.23 * Math.Abs(1 - 2.0 * k / seg)); m.Mesh.Uv[2 * v + 1] = (float)(0.165 + 0.08 * i / rings);
            }
            for (int i = 0; i < rings; i++) for (int k = 0; k < seg; k++) { int a = o + i * (seg + 1) + k; m.Mesh.Quad(a, a + 1, a + seg + 2, a + seg + 1); }
        }
        /// <summary>Plastic basins, one in the other.</summary>
        static void Basins(ModelMaker p, double x, double y, double z, int id)
        {
            for (int j = 0; j < 5; j++) { uint col = Bright[(id + j * 3) % Bright.Length]; double b = z + j * 0.065; p.Rod(x, y, b, x, y, b + 0.15, 0.17, 0.235, col, 10); p.Rod(x, y, b + 0.15, x, y, b + 0.162, 0.25, 0.25, ModelMaker.Shade(col, 1.1), 10); if (j == 4) p.Rod(x, y, b + 0.03, x, y, b + 0.034, 0.17, 0.17, ModelMaker.Shade(col, 0.7), 10, true); }
        }
        /// <summary>A mkokoteni: two bicycle wheels, a bed of worn planks, two long handles joined by a bar, and a load.</summary>
        static void Cart(ModelMaker p, ModelMaker m, int id)
        {
            foreach (int e in new[] { -1, 1 }) { Spokes(p, e * 0.66, -0.05, 0.36); p.Bar(-1.1, e * 0.44, 0.6, 2.1, e * 0.34, 0.8, 0.035, Wood); p.Bar(0.9, e * 0.42, 0, 0.9, e * 0.42, 0.7, 0.03, Wood); } p.Bar(1.95, -0.42, 0.79, 1.95, 0.42, 0.79, 0.028, Wood); p.Rod(-0.68, -0.05, 0.38, 0.68, -0.05, 0.38, 0.022, 0.022, 0x4A4542E0, 5); foreach (double y in new[] { -0.95, -0.05, 0.85 }) p.Slab(y, 0, 0.04, 0.5, 0.55, 0.62, Wood);
            p.Box(-1.12, 1.0, 0.55, 0.62, 0.665, Wood); for (int j = 0; j < 5; j++) Plank(m, (j - 2) * 0.22, -0.06, 0.67, 0.106, 1.06, ModelMaker.Shade(White, 0.8 + 0.2 * Rnd(id + j))); foreach (int e in new[] { -1, 1 }) p.Bar(-1.1, e * 0.54, 0.72, 0.98, e * 0.54, 0.72, 0.022, ModelMaker.Shade(Wood, 0.85));
            if (id % 2 == 0) { for (int j = 0; j < 6; j++) Pack(m, 3, (j % 2 - 0.5) * 0.5, -0.75 + j % 3 * 0.62, 0.67, 0.23, 0.29, 0.38, 0.12 * (Rnd(id + j) - 0.5)); for (int j = 0; j < 2; j++) Pack(m, 2, 0, -0.45 + j * 0.65, 1.05, 0.3, 0.27, 0.32, 0.3 * (Rnd(id + j + 9) - 0.5)); return; }
            for (int j = 0; j < 3; j++) Bag(m, j == 2 ? 0 : (j - 0.5) * 0.52, j == 2 ? -0.72 : -0.76, j == 2 ? 1.1 : 0.83, 0.27, 0.35, 0.18, j == 1 ? 0xD8C8A4FFu : 0xF0E6D0FFu); // sacks behind, basins in the middle, bananas in front
            Basins(p, -0.24, -0.08, 0.67, id); Basins(p, 0.27, -0.12, 0.67, id + 1); for (int j = 0; j < 5; j++) Bananas(p, j < 3 ? (j - 1) * 0.34 : (j - 3.5) * 0.34, j < 3 ? 0.62 : 0.6, j < 3 ? 0.66 : 0.84, j % 2 == 0 ? 0x7FA834E0u : 0xF0C030E0u, id + j);
            foreach (double y in new[] { -0.88, -0.6 }) { p.Bar(y, -0.52, 0.72, y, -0.2, 1.27, 0.01, 0x3F7FB0F0); p.Bar(y, -0.2, 1.27, y, 0.2, 1.27, 0.01, 0x3F7FB0F0); p.Bar(y, 0.2, 1.27, y, 0.52, 0.72, 0.01, 0x3F7FB0F0); }
        }
        /// <summary>A mama ntilie: chapati and mandazi in a glass case on a wooden counter, a charcoal stove with a pot, a faded cloth on four poles, two stools. The street is at -x.</summary>
        static void Food(ModelMaker p, ModelMaker m, ModelMaker f, int id)
        {
            // the counter, with boards in front and at the ends
            const double front = -0.4, back = 0.3, left = -1.05, right = 0.55, top = 0.86; foreach (double x in new[] { front + 0.05, back - 0.05 }) foreach (double y in new[] { left + 0.06, right - 0.06 }) p.Slab(y, x, 0.035, 0.035, 0, top - 0.04, Wood); p.Box(left - 0.06, right + 0.06, 0.4, top - 0.04, top, Wood, x: -0.05); for (int j = 0; j < 4; j++) Plank(m, -0.35 + j * 0.2, -0.25, top + 0.004, 0.096, 0.86, ModelMaker.Shade(White, 0.85 + 0.15 * Rnd(id + j)));
            for (int j = 0; j < 2; j++) Flat(m, left + j * 0.8, left + 0.8 + j * 0.8, -front, 0.14, top - 0.05, 0.03, 0.22, 0.01, 0.24, 0xE8DCCCFF); foreach (double y in new[] { left, right }) Card(m, 0xCFC2B0FF, 0.03, 0.22, 0.01, 0.24, front, y, 0.14, front, y, top - 0.05, back, y, top - 0.05, back, y, 0.14);
            // the glass case: only its frame and two streaks of light, so that you see the food
            const double c0 = -0.95, c1 = 0.12, cf = -0.34, cb = 0.14, low = top + 0.03, high = top + 0.56, mid = top + 0.3; p.Box(c0, c1, (cb - cf) / 2, top, low, 0x6E4A2AE0, x: (cb + cf) / 2); p.Box(c0 - 0.02, c1 + 0.02, (cb - cf) / 2 + 0.02, high, high + 0.03, 0x2F7FC1D0, x: (cb + cf) / 2); p.Box(c0 + 0.02, c1 - 0.02, (cb - cf) / 2 - 0.02, mid, mid + 0.012, 0xC4D4D6A0, x: (cb + cf) / 2);
            foreach (double x in new[] { cf, cb }) foreach (double y in new[] { c0, c1 }) p.Bar(y, x, low, y, x, high, 0.016, Steel); for (int j = 0; j < 2; j++) p.Bar(-0.28 + j * 0.07, cf - 0.004, low + 0.03, -0.1 + j * 0.07, cf - 0.004, high - 0.02, 0.006, 0xF2F8F8A0);
            for (int j = 0; j < 4; j++) { double y = c0 + 0.17 + j * 0.245, x = -0.12 + 0.05 * Rnd(id + j); int n = 3 + (int)(Rnd(id + j * 3) * 4); for (int e = 0; e < n; e++) p.Rod(x + 0.012 * Rnd(id + e), y, low + e * 0.026, x, y + 0.012 * Rnd(id + e + 7), low + e * 0.026 + 0.02, 0.105, 0.1, e % 2 == 0 ? 0xE3BC78F0u : 0xCF9A52F0u, 9, e == n - 1, 0xDDAF66F0); }
            int buns = Light ? 12 : 22; for (int j = 0; j < buns; j++) { double y = c0 + 0.12 + j % 8 * 0.118 + 0.03 * Rnd(id + j), x = -0.2 + j / 8 * 0.12, z = mid + 0.014 + (j >= 16 ? 0.05 : 0), a = Rnd(id + j * 5) * 2; p.Rod(x, y, z, x + 0.015 * Math.Cos(a), y + 0.015 * Math.Sin(a), z + 0.055, 0.075, 0.045, j % 3 == 0 ? 0xB8702AE0u : 0xD08A38E0u, 3, true); }
            // beside it on the counter: cups and a flask
            p.Rod(-0.1, 0.4, top, -0.1, 0.4, top + 0.3, 0.075, 0.07, 0xC8332BC0, 8); p.Rod(-0.1, 0.4, top + 0.3, -0.1, 0.4, top + 0.37, 0.06, 0.05, 0xF2EAD6C0, 8, true); for (int j = 0; j < 3; j++) p.Rod(-0.3, 0.28 + j * 0.1, top, -0.3, 0.28 + j * 0.1, top + 0.08, 0.028, 0.036, 0xF4F1E8C0, 6, true, 0x5A2F1AE0);
            // the stove and its pot
            const double sx = -0.12, sy = 0.98; for (int j = 0; j < 3; j++) { double a = j * 2.094; p.Bar(sy + Math.Cos(a) * 0.16, sx + Math.Sin(a) * 0.16, 0, sy + Math.Cos(a) * 0.12, sx + Math.Sin(a) * 0.12, 0.16, 0.014, 0x4A4542E0); } p.Rod(sx, sy, 0.12, sx, sy, 0.22, 0.13, 0.13, 0x6A5C50E0, 10, true); p.Rod(sx, sy, 0.22, sx, sy, 0.38, 0.14, 0.23, 0x8A5A40E0, 10, true, 0xF0601AFF);
            for (int j = 0; j < 6; j++) { double a = j * 1.047; p.Slab(sy + Math.Cos(a) * 0.17, sx + Math.Sin(a) * 0.17, 0.035, 0.03, 0.375, 0.415, j % 2 == 0 ? 0x2A2422FFu : 0xE8501AFFu); } p.Rod(sx, sy, 0.42, sx, sy, 0.66, 0.18, 0.2, 0xA9AFB209, 12, true); p.Rod(sx, sy, 0.66, sx, sy, 0.7, 0.21, 0.12, 0xC0C5C808, 12, true); p.Rod(sx, sy, 0.7, sx, sy, 0.735, 0.022, 0.026, Black, 5, true); foreach (int e in new[] { -1, 1 }) p.Slab(sy + e * 0.22, sx, 0.03, 0.05, 0.58, 0.6, 0xA9AFB209);
            // poles, and a cloth that hangs through between them
            const double pf = -0.72, pb = 0.72, pl = -1.3, pr = 1.3; double Up(double x) => 2.2 + (x - pf) / (pb - pf) * 0.22; foreach (double x in new[] { pf, pb }) foreach (double y in new[] { pl, pr }) p.Rod(x, y, 0, x + 0.02, y, Up(x) + 0.05, 0.034, 0.026, Wood, 5);
            const int nx = 3, ny = 5; int kind = id / 7 % 4; double Sag(int a, int b) => Up(pf + (pb - pf) * a / nx) - 0.13 * Math.Sin(Math.PI * a / nx) * Math.Sin(Math.PI * b / ny) - 0.05 * Math.Sin(Math.PI * b / ny); double X(int a) => pf + (pb - pf) * a / nx; double Y(int b) => pl + (pr - pl) * b / ny;
            for (int a = 0; a < nx; a++) for (int b = 0; b < ny; b++) { double u0 = kind / 4.0 + Edge + b * (0.25 - 2 * Edge) / ny, u1 = u0 + (0.25 - 2 * Edge) / ny; Card(m, 0xE6DED0FF, u0, u1, 0.42, 0.48, X(a), Y(b), Sag(a, b), X(a + 1), Y(b), Sag(a + 1, b), X(a + 1), Y(b + 1), Sag(a + 1, b + 1), X(a), Y(b + 1), Sag(a, b + 1)); }
            Fringe(m, pr, -pf, Up(pf) - 0.04, kind);
            for (int j = 0; j < 2; j++) { double y = -0.6 + j * 0.75, x = -0.86 - 0.1 * Rnd(id + j); uint col = j == 0 ? 0x2F7FC1C0u : 0xD6402FC0u; p.Rod(x, y, 0, x, y, 0.4, 0.17, 0.125, col, 8); p.Rod(x, y, 0.4, x, y, 0.43, 0.15, 0.145, ModelMaker.Shade(col, 1.08), 8, true); }
            if (Light && id % 2 == 0) return; f.Turned(-Math.PI / 2, () => Passers.Stand(f, Passers.Cook, 0.2, -0.64)); // behind the counter, bringing the next pot
        }
        /// <summary>Crates of fruit, baskets, boxes and sacks waiting to be carried in, and someone minding them.</summary>
        static void Pile(ModelMaker p, ModelMaker m, ModelMaker f, int id)
        {
            int kind = id / 3 % 4; for (int j = 0; j < 7; j++) { double x = (j % 3 - 1) * 0.62, y = j / 3 * 0.66 - 0.6; int high = 1 + (int)(Rnd(id + j) * 3); for (int e = 0; e < high; e++) Pack(m, kind == 1 ? 0 : kind, x + 0.06 * (Rnd(id + e + j) - 0.5), y, e * 0.36, 0.28, 0.3, 0.35, 0.2 * (Rnd(id + j * 3 + e) - 0.5)); if (kind == 0) for (int e = 0; e < 5; e++) Fruit(p, x + (e % 2 - 0.5) * 0.24, y + (e / 2 - 1) * 0.18, high * 0.36 - 0.03, 0.12, j % 3 == 0 ? 0xF39A1EC0u : j % 3 == 1 ? 0x3F9A55C0u : 0xD6402FB0u); }
            if (Light && id % 2 == 0) return; Passers.Stand(f, Passers.Anyone(id), 1.3, -0.2);
        }
        static void Bench(ModelMaker p) { foreach (int e in new[] { -1, 1 }) { p.Slab(e * 0.7, 0, 0.04, 0.22, 0, 0.42, 0x3A3D42C0); p.Bar(e * 0.7, 0.2, 0.42, e * 0.7, 0.3, 0.9, 0.03, 0x3A3D42C0); } for (int j = 0; j < 4; j++) p.Slab(0, -0.18 + j * 0.12, 0.9, 0.05, 0.42, 0.46, 0xA5713EE0); for (int j = 0; j < 3; j++) p.Slab(0, 0.24 + j * 0.03, 0.9, 0.015, 0.55 + j * 0.13, 0.65 + j * 0.13, 0xA5713EE0); }
        static void Tub(SurfaceSet s, ModelMaker p, double x, double y, int id) { p.Rod(0, 0, 0, 0, 0, 0.55, 0.42, 0.6, 0xD8CFBCF0, 12); p.Rod(0, 0, 0.55, 0, 0, 0.6, 0.64, 0.64, 0xC9BFAAF0, 12, true, 0x4A3524FF); Models.Bush(s, x, y, 0.75, 0.95, 1 + id % 3 % 2, id, 0.5); }
    }
}
