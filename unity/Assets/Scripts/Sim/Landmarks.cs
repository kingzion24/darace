using System;

namespace Darace.Sim
{
    /// <summary>The places everyone in Dar knows, and the mwendokasi stations. Where they stand and which way they look comes from the map.</summary>
    public static partial class Landmarks
    {
        const uint White = 0xE4DFD3E0, Stone = 0xD8D0C0FF, Grey = 0xB4B0A8FF, Tile = 0xB0553AFF, Dark = 0x14181CFF, Pane = 0x1C2A3430, Gold = 0xD9A02C60, Steel = 0xB4BAC007, Blue = 0x1D5FA840, Bronze = 0x5A4630A0;

        public static void Build(SurfaceSet s, SpotData q, World town)
        {
            if (Stations.Has(q)) { if (q.n == "landmark_askari") AskariGarden(s, q.x / 10.0, q.y / 10.0); return; } double l = Math.Sqrt((double)q.tx * q.tx + (double)q.ty * q.ty), tx = q.tx / l, ty = q.ty / l, x = q.x / 10.0, y = q.y / 10.0; ModelMaker On(string surface, double uv = 0.35) => new ModelMaker(s.On(surface)) { Uv = uv }.Place(x, y, tx, ty);
            if (Shore((f, uv) => On(f, uv), q, q.w / 10.0, q.d / 10.0)) return;
            switch (q.n)
            {
                case "landmark_askari": Askari(On("concrete"), On("paint", 0)); AskariGarden(s, x, y); Models.Stand(s, "soldier", x, y, tx, ty, 3.3, Bronze); break;
                case "landmark_clocktower": ClockTower(On("paint", 0), On("paint", 0)); break;
                case "landmark_stjoseph": StJoseph(On("paint", 0), On("iron", 0.33), On("paint", 0)); break;
                case "landmark_azania": Azania(On("paint", 0), On("iron", 0.33), On("paint", 0)); break;
                case "landmark_uhuru": Uhuru(On("paint", 0), On("paint", 0)); break;
                case "landmark_kariakoo": Kariakoo(On("concrete"), On("shops", 1 / 12.8), On("paint", 0), q.w / 10.0, q.d / 10.0); break;
                case "landmark_stadium": Stadium(On("concrete"), On("paint", 0), q.w / 10.0, q.d / 10.0); break;
                default: Known((f, uv) => On(f, uv), q.n, q.w / 10.0, q.d / 10.0, (along, across) => town.RoadGap(x + tx * along - ty * across, y + ty * along + tx * across, out _)); break;
            }
        }

        // ---- parts ----
        /// <summary>A tall window with a pointed top, on a wall that faces sideways (across) or along the building.</summary>
        static void Lancet(ModelMaker p, bool side, double wall, double at, double z0, double z1, double half, uint col)
        { int P(double a, double z) => side ? p.V(wall, at + a, z, col) : p.V(at + a, wall, z, col); double top = z1 - half * 1.8; int o = P(-half, z0); P(-half, top); P(half, top); P(half, z0); P(0, z1); p.Mesh.Quad(o, o + 1, o + 2, o + 3); p.Mesh.Tri.Add(o + 1); p.Mesh.Tri.Add(o + 4); p.Mesh.Tri.Add(o + 2); }
        static void Roof(ModelMaker m, double y0, double y1, double half, double z0, double z1, uint col) { foreach (int e in new[] { -1, 1 }) m.Sheet(y0, y1, e * half, z0, 0, z1, 0.12, col); }
        static void Cross(ModelMaker p, double y, double z, double tall) { p.Slab(y, 0, 0.06, 0.06, z, z + tall, Gold); p.Slab(y, 0, 0.06, tall * 0.3, z + tall * 0.58, z + tall * 0.7, Gold); }
        static void Clock(ModelMaker p, double half, double z, double r)
        {
            for (int k = 0; k < 4; k++) p.Turned(k * Math.PI / 2, () =>
            {
                double f = half + 0.03; p.Rod(0, half - 0.02, z, 0, f, z, r, r, Dark, 20, true); p.Rod(0, f, z, 0, f + 0.02, z, r * 0.88, r * 0.88, 0xFFFBEFFF, 20, true, 0xFFFBEFFF);
                for (int i = 0; i < 12; i++) { double a = i * Math.PI / 6, c = Math.Cos(a), b = Math.Sin(a); p.Rod(c * r * 0.72, f + 0.03, z + b * r * 0.72, c * r * 0.84, f + 0.03, z + b * r * 0.84, r * 0.03, r * 0.03, Dark, 4); }
                p.Rod(0, f + 0.04, z, r * 0.36, f + 0.04, z + r * 0.36, r * 0.05, r * 0.03, Dark, 4); p.Rod(0, f + 0.04, z, -r * 0.1, f + 0.04, z + r * 0.7, r * 0.04, r * 0.02, Dark, 4);
            });
        }

        // ---- monuments ----
        static void Askari(ModelMaker m, ModelMaker p)
        {   // the bronze soldier of 1927 on his plinth, looking towards the harbour
            m.Rod(0, 0, 0, 0, 0, 0.25, 2.3, 2.25, Stone, 24, true); m.Slab(0, 0, 1.35, 1.35, 0.25, 0.55, White); m.Slab(0, 0, 1.1, 1.1, 0.55, 0.9, White); m.Box(-0.85, 0.85, 0.85, 0.9, 2.9, White, -0.75, 0.75, 0.75); m.Slab(0, 0, 0.95, 0.95, 2.9, 3.08, White); m.Slab(0, 0, 0.8, 0.8, 3.08, 3.3, White);
            for (int k = 0; k < 4; k++) p.Turned(k * Math.PI / 2, () => { p.Slab(0.83, 0, 0.02, 0.52, 1.25, 2.35, Bronze); p.Slab(0.85, 0, 0.02, 0.44, 1.35, 2.25, 0x6E5638A0); });
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 8; i++) { double y = -0.36 + i * 0.103; p.Rod(e * 0.87, y, 1.38, e * 0.88, y + 0.02, 1.95, 0.035, 0.045, Bronze, 5); p.Ball(e * 0.885, y + 0.03, 2.02, 0.03, 0.035, 0.045, Bronze, 6, 4); } // eight soldiers on one side, eight carriers on the other
            for (int k = 0; k < 8; k++) { double a = (k + 0.5) * Math.PI / 4, b = a + Math.PI / 4, c = Math.Cos(a) * 2.05, d = Math.Sin(a) * 2.05, e = Math.Cos(b) * 2.05, f = Math.Sin(b) * 2.05; p.Rod(c, d, 0.25, c, d, 0.85, 0.06, 0.05, Dark, 8, true); p.Rod(c, d, 0.75, (c + e) / 2, (d + f) / 2, 0.55, 0.015, 0.015, Dark, 4); p.Rod((c + e) / 2, (d + f) / 2, 0.55, e, f, 0.75, 0.015, 0.015, Dark, 4); }
        }
        static void ClockTower(ModelMaker m, ModelMaker p)
        {
            m.Rod(0, 0, 0, 0, 0, 0.3, 2.3, 2.2, Stone, 24, true); m.Slab(0, 0, 1.4, 1.4, 0.3, 0.7, White); m.Box(-0.95, 0.95, 0.95, 0.7, 8.2, White, -0.75, 0.75, 0.75);
            for (int k = 0; k < 4; k++) p.Turned(k * Math.PI / 2, () => { for (int i = -1; i <= 1; i++) p.Box(0.8, 0.955, 0.09, 1.6, 7.4, 0x8D8576FF, 0.7, 0.8, 0.08, i * 0.42); });
            m.Slab(0, 0, 1.0, 1.0, 8.2, 8.4, Stone); m.Slab(0, 0, 0.95, 0.95, 8.4, 10.5, White); m.Slab(0, 0, 1.15, 1.15, 10.5, 10.72, Stone); m.Box(-0.95, 0.95, 0.95, 10.72, 11.5, Stone, -0.15, 0.15, 0.15); p.Rod(0, 0, 11.5, 0, 0, 12.8, 0.05, 0.02, Dark, 6); Clock(p, 0.95, 9.45, 0.76);
        }
        static void Uhuru(ModelMaker m, ModelMaker p)
        {   // the Uhuru torch at Mnazi Mmoja
            for (int i = 0; i < 3; i++) m.Slab(0, 0, 2.6 - i * 0.55, 2.6 - i * 0.55, i * 0.3, i * 0.3 + 0.3, White); m.Box(-0.9, 0.9, 0.9, 0.9, 10, White, -0.4, 0.4, 0.4); for (int k = 0; k < 4; k++) p.Turned(k * Math.PI / 2, () => p.Slab(0.88, 0, 0.03, 0.45, 1.4, 2.5, 0x2F7D4CFF));
            p.Rod(0, 0, 10, 0, 0, 11.1, 0.22, 0.7, Gold, 12); p.Rod(0, 0, 11.1, 0, 0, 11.35, 0.78, 0.78, Gold, 12, true); p.Ball(0, 0, 11.8, 0.42, 0.42, 0.65, 0xF08A1EFF, 10, 7); p.Rod(0, 0, 12.0, 0.06, 0.05, 13.2, 0.33, 0.02, 0xFFC02EFF, 8);
        }

        // ---- churches ----
        static void StJoseph(ModelMaker m, ModelMaker r, ModelMaker p)
        {   // white Gothic walls, a long nave with lower aisles, and one thin spire over the door
            const uint roof = 0xC0604AFF, spire = 0x6E8278FF; m.Box(-11.5, 11.5, 4.1, 0, 9, White); m.Box(-11.5, 10.5, 7.3, 0, 4.6, White); Roof(r, -11.9, 11.7, 4.6, 8.8, 13.2, roof); m.Gable(-11.5, 4.1, 9, 13, White); m.Gable(11.5, 4.1, 9, 13, White);
            foreach (int e in new[] { -1, 1 })
            {
                r.Sheet(-11.8, 10.8, e * 7.7, 4.5, e * 4.1, 6.6, 0.12, roof);
                for (int i = 0; i < 7; i++)
                {   // a small gable over every window of the aisle
                    double y = -9.9 + i * 3.1; int a = m.V(e * 7.34, y - 1.3, 4.5, White); m.V(e * 7.34, y + 1.3, 4.5, White); m.V(e * 7.34, y, 6.2, White); m.Mesh.Tri.Add(a); m.Mesh.Tri.Add(a + 1); m.Mesh.Tri.Add(a + 2);
                    foreach (int f in new[] { -1, 1 }) { int v = r.V(e * 7.7, y + f * 1.5, 4.4, roof); r.V(e * 4.1, y + f * 1.5, 4.4, roof); r.V(e * 4.1, y, 6.45, roof); r.V(e * 7.7, y, 6.45, roof); r.Mesh.Quad(v, v + 1, v + 2, v + 3); }
                }
                for (int i = 0; i < 7; i++) { double y = -9.9 + i * 3.1; Lancet(p, true, e * 7.33, y, 1.3, 3.9, 0.5, Pane); Lancet(p, true, e * 4.13, y, 6.9, 8.6, 0.42, Pane); m.Box(y + 1.3, y + 1.8, 0.35, 0, 4.9, White, y + 1.35, y + 1.75, 0.15, e * 7.45); }
                m.Slab(11.2, e * 5.8, 0.9, 0.9, 0, 7.2, White); m.Box(10.3, 12.1, 0.9, 7.2, 10.6, spire, 11.18, 11.22, 0.02, e * 5.8); Lancet(p, false, 12.13, e * 5.8, 3.4, 6.2, 0.35, Pane);
                Lancet(p, true, e * 2.13, 12.9, 11.6, 15, 0.5, Dark); Lancet(p, true, e * 2.13, 12.9, 5.8, 8.8, 0.4, Pane);
            }
            for (int k = 0; k < 5; k++) { double a = -Math.PI / 2 + (k - 2) * 0.6, c = Math.Cos(a) * 3.6, d = Math.Sin(a) * 3.6; p.Slab(-11.5 + d, c, 0.35, 0.35, 2.5, 6, Pane); } m.Rod(0, -11.5, 0, 0, -11.5, 7.2, 3.6, 3.6, White, 14); m.Rod(0, -11.5, 7.2, 0, -11.5, 10.8, 4.0, 0.1, roof, 14);
            m.Slab(12.9, 0, 2.1, 2.1, 0, 16, White); m.Slab(12.9, 0, 2.3, 2.3, 9.8, 10.1, Stone); m.Slab(12.9, 0, 2.35, 2.35, 16, 16.35, Stone); Lancet(p, false, 15.03, 0, 0, 4.2, 0.95, 0x4A2F1EFF); Lancet(p, false, 15.03, 0, 5.4, 9, 0.7, Pane); Lancet(p, false, 15.03, 0, 11.6, 15, 0.5, Dark); Lancet(p, false, 10.77, 0, 13.4, 15, 0.4, Dark);
            foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 }) m.Box(12.9 + f * 1.95 - 0.35, 12.9 + f * 1.95 + 0.35, 0.35, 16.35, 19, spire, 12.9 + f * 1.95 - 0.02, 12.9 + f * 1.95 + 0.02, 0.02, e * 1.95); m.Rod(0, 12.9, 16.35, 0, 12.9, 31, 2.05, 0.04, spire, 8); Cross(p, 12.9, 30.9, 1.8);
        }
        static void Azania(ModelMaker m, ModelMaker r, ModelMaker p)
        {   // white walls under red tiles, and the bell tower with its little stepped roofs
            m.Box(-12.6, 8.6, 4.2, 0, 7.2, White); m.Box(-9, 6, 6.6, 0, 4, White); Roof(r, -13, 8.9, 4.9, 6.9, 11.6, Tile); m.Gable(-12.6, 4.2, 7.2, 11.3, White); m.Gable(8.6, 4.2, 7.2, 11.3, White); m.Box(-5.5, -0.5, 6.6, 0, 7, White); foreach (int e in new[] { -1, 1 })
            {
                r.Sheet(-9.3, 6.3, e * 7.1, 3.8, e * 4.2, 5.6, 0.12, Tile); for (int i = 0; i < 5; i++) { double y = -7.8 + i * 3.1; if (i == 1 || i == 2) continue; Lancet(p, true, e * 6.63, y, 1.0, 2.8, 0.5, Pane); r.Sheet(y - 0.8, y + 0.8, e * 7.45, 2.75, e * 6.55, 3.35, 0.1, Tile); Lancet(p, true, e * 4.23, y, 5.0, 6.7, 0.42, Pane); } Lancet(p, true, e * 6.63, -3, 1.4, 5.4, 0.9, Pane); r.Sheet(-4.3, -1.7, e * 7.5, 5.4, e * 6.55, 6.1, 0.1, Tile); // tiled canopies over the windows
                // a small gable across the roof on each side
                r.Mesh.Quad(r.V(e * 7.1, -5.9, 6.8, Tile), r.V(e * 7.1, -3, 9.6, Tile), r.V(0, -3, 9.6, Tile), r.V(0, -5.9, 6.8, Tile)); r.Mesh.Quad(r.V(e * 7.1, -0.1, 6.8, Tile), r.V(e * 7.1, -3, 9.6, Tile), r.V(0, -3, 9.6, Tile), r.V(0, -0.1, 6.8, Tile)); int o = m.V(e * 6.6, -5.5, 7, White); m.V(e * 6.6, -0.5, 7, White); m.V(e * 6.6, -3, 9.4, White); m.Mesh.Tri.Add(o); m.Mesh.Tri.Add(o + 1); m.Mesh.Tri.Add(o + 2);
            }
            m.Slab(10.4, 0, 2.3, 2.3, 0, 14.5, White); r.Box(7.6, 13.2, 2.8, 9.0, 9.9, Tile, 8.2, 12.6, 2.2); m.Slab(10.4, 0, 2.0, 2.0, 14.5, 17.8, White); r.Box(7.7, 13.1, 2.7, 14.4, 15.4, Tile, 8.4, 12.4, 2.0); r.Box(7.8, 13.0, 2.6, 17.7, 18.9, Tile, 9.2, 11.6, 1.2); r.Box(9.2, 11.6, 1.2, 18.9, 24, Tile, 10.38, 10.42, 0.02); Cross(p, 10.4, 23.9, 1.6);
            m.Slab(13, 0, 0.5, 1.7, 0, 4, White); r.Box(12.3, 14, 2.0, 4, 5.2, Tile, 12.5, 12.9, 0.3); Lancet(p, false, 13.53, 0, 0, 3.5, 0.95, 0x4A2F1EFF); Lancet(p, false, 12.73, 0, 5.7, 8.6, 0.6, Pane); for (int k = 0; k < 4; k++) { double a = k % 2 == 0 ? (k == 0 ? 12.43 : 8.37) : (k == 1 ? 2.03 : -2.03); foreach (int e in new[] { -1, 1 }) Lancet(p, k % 2 == 1, a, (k % 2 == 1 ? 10.4 : 0) + e * 0.75, 15.5, 17.4, 0.45, Dark); }
            p.Slab(10.4, 0, 2.35, 0.9, 11.4, 13.2, Dark); p.Slab(10.4, 0, 2.38, 0.8, 11.5, 13.1, 0xFFFBEFFF); p.Slab(10.4, 0, 2.4, 0.04, 12.3, 12.95, Dark);
        }

        // ---- Kariakoo market: a hall under concrete funnels that catch the rain ----
        static void Kariakoo(ModelMaker m, ModelMaker shop, ModelMaker p, double w, double d)
        {
            m.Box(-w, w, d, 0, 0.35, Stone); double a = w - 1.6, b = d - 1.6;
            void Front(double x0, double y0, double x1, double y1)
            {   // a row of shops; the signs read from left to right as seen from the street
                int o = shop.Mesh.Count; double wide = (Math.Abs(x1 - x0) + Math.Abs(y1 - y0)) * shop.Uv; for (int k = 0; k < 4; k++) { shop.V(k < 2 ? x0 : x1, k < 2 ? y0 : y1, k % 3 == 0 ? 0.35 : 3.6, 0xFFFFFFFF); shop.Mesh.Uv[2 * (o + k)] = (float)(k < 2 ? 0 : wide); shop.Mesh.Uv[2 * (o + k) + 1] = (float)(k % 3 == 0 ? 0 : TownMesh.Ground * shop.Uv); }
                shop.Mesh.Quad(o, o + 1, o + 2, o + 3);
            }
            foreach (int e in new[] { -1, 1 })
            {
                Front(e * b, -e * a, e * b, e * a); Front(e * b, e * a, -e * b, e * a);
                for (int i = 0; i < 24; i++) { double y = -a + (i + 0.5) * a / 12; p.Box(y - 0.05, y + 0.05, 0.3, 4.2, 6.6, 0xC9BFA8FF, x: e * b); }
            }
            m.Box(-a - 0.3, a + 0.3, b + 0.3, 3.6, 4.2, Grey); m.Box(-a + 0.6, a - 0.6, b - 0.6, 4.2, 5.4, 0x6A6660FF);
            // 24 funnels, four by six. The eight in the middle stand a metre higher, and hot air leaves through the gap.
            const int across = 4, along = 6, steps = 4; double sy = w / along, sx = d / across, deep = 2.7; for (int i = 0; i < along; i++) for (int k = 0; k < across; k++)
            {
                double y = -w + (2 * i + 1) * sy, x = -d + (2 * k + 1) * sx, top = i > 0 && i < along - 1 && k > 0 && k < across - 1 ? 10.4 : 9.4, hy = sy * 0.97, hx = sx * 0.97; m.Slab(y, x, 0.26, 0.26, 0.3, top - deep + 0.35, Grey);
                foreach (int e in new[] { -1, 1 }) foreach (int f in new[] { -1, 1 })
                {   // a quarter of the funnel: straight lines both ways, but curved as a whole
                    int o = m.Mesh.Count; for (int u = 0; u <= steps; u++) for (int v = 0; v <= steps; v++) { double p1 = u / (double)steps, p2 = v / (double)steps; int n = m.V(x + f * hx * p2, y + e * hy * p1, top - deep * (1 - p1) * (1 - p2), Stone); m.Mesh.Uv[2 * n] = (float)((x + f * hx * p2) * m.Uv); m.Mesh.Uv[2 * n + 1] = (float)((y + e * hy * p1) * m.Uv); }
                    for (int u = 0; u < steps; u++) for (int v = 0; v < steps; v++) { int q = o + u * (steps + 1) + v; m.Mesh.Quad(q, q + 1, q + steps + 2, q + steps + 1); }
                }
                foreach (int e in new[] { -1, 1 }) { m.Slab(y + e * hy, x, 0.07, hx + 0.07, top - 0.22, top + 0.16, Stone); m.Slab(y, x + e * hx, hy, 0.07, top - 0.22, top + 0.16, Stone); }
            }
            p.Box(-3.4, 3.4, 0.12, 4.3, 5.5, 0x1F6B45FF, x: -b - 0.4); p.Box(-1.8, 1.8, 0.1, 0.35, 3.5, 0x17181AFF, x: -b - 0.05); // the main way in is on the west side
        }

        // ---- the national stadium: a bowl of seats in the colours of the flag, under a white ring ----
        static void Stadium(ModelMaker m, ModelMaker p, double w, double d)
        {
            const int n = 64; double iw = w * 0.62, id = d * 0.55; uint[] seats = { 0x1E8A4CFF, 0xE8B92CFF, 0x1C1C20FF, 0x2580C4FF }; int P(ModelMaker o, double kw, double kd, double z, int i, uint c) { double a = i * 2 * Math.PI / n, x = Math.Cos(a), y = Math.Sin(a); double q = 1 / Math.Pow(x * x * x * x + y * y * y * y, 0.25); q = 1 + (q - 1) * 0.6; return o.V(y * kd * q, x * kw * q, z, c); }
            void Ring(ModelMaker o, double aw, double ad, double az, double bw, double bd, double bz, Func<int, uint> c) { for (int i = 0; i < n; i++) { uint k = c(i); o.Mesh.Quad(P(o, aw, ad, az, i, k), P(o, bw, bd, bz, i, k), P(o, bw, bd, bz, i + 1, k), P(o, aw, ad, az, i + 1, k)); } }
            w *= 0.86; d *= 0.86; double mw = (iw + w) / 2, md = (id + d) / 2; Ring(p, 0, 0, 0.06, iw * 0.98, id * 0.98, 0.06, i => 0x9C4A34FF); Ring(p, 0, 0, 0.12, iw * 0.82, id * 0.78, 0.12, i => i % 4 < 2 ? 0x3F7D34FFu : 0x4B8C3EFFu); // running track and grass
            Ring(m, iw, id, 0, iw, id, 1.4, i => Grey); for (int t = 0; t < 6; t++) { double a = t / 6.0, b = (t + 1) / 6.0; Ring(p, iw + (mw - iw) * a, id + (md - id) * a, 1.4 + 5 * b, iw + (mw - iw) * b, id + (md - id) * b, 1.4 + 5 * b, i => i % 8 == 0 ? Grey : seats[(i / 8 + t / 3) % 4]); Ring(m, iw + (mw - iw) * a, id + (md - id) * a, 1.4 + 5 * a, iw + (mw - iw) * a, id + (md - id) * a, 1.4 + 5 * b, i => Grey); }
            Ring(m, mw, md, 6.4, mw, md, 9.4, i => Stone); for (int t = 0; t < 6; t++) { double a = t / 6.0, b = (t + 1) / 6.0; Ring(p, mw + (w - mw) * a, md + (d - md) * a, 9.4 + 8 * b, mw + (w - mw) * b, md + (d - md) * b, 9.4 + 8 * b, i => i % 8 == 0 ? Grey : seats[(i / 8 + 2 + t / 3) % 4]); Ring(m, mw + (w - mw) * a, md + (d - md) * a, 9.4 + 8 * a, mw + (w - mw) * a, md + (d - md) * a, 9.4 + 8 * b, i => Grey); }
            // outside: floors standing on columns
            Ring(m, w * 0.93, d * 0.93, 0, w * 0.93, d * 0.93, 13, i => i % 2 == 0 ? 0x6B6862FFu : 0x77736CFFu); foreach (double z in new[] { 4.2, 8.6, 13.0, 17.4 }) { Ring(m, w * 1.01, d * 1.01, z, w * 1.01, d * 1.01, z + 1.0, i => White); Ring(m, w * 0.93, d * 0.93, z, w * 1.01, d * 1.01, z, i => Grey); }
            for (int i = 0; i < n; i += 2) { double a = i * 2 * Math.PI / n, x = Math.Cos(a), y = Math.Sin(a), q = 1 + (1 / Math.Pow(x * x * x * x + y * y * y * y, 0.25) - 1) * 0.6; m.Rod(y * d * q, x * w * q, 0, y * d * q, x * w * q, 17.6, 0.55, 0.45, White, 6); p.Rod(y * d * 1.02 * q, x * w * 1.02 * q, 17.6, y * d * 1.04 * q, x * w * 1.04 * q, 24.5, 0.3, 0.2, Steel, 6); p.Rod(y * d * 1.04 * q, x * w * 1.04 * q, 24.4, y * d * 0.76 * q, x * w * 0.76 * q, 21.4, 0.08, 0.08, Steel, 4); }
            // the roof: cream cloth in deep folds all the way round, open in the middle
            for (int i = 0; i < n; i++) for (int t = 0; t < 3; t++) { double K(int j) => 1.08 - j * 0.12 + (j == 0 ? 0.03 : 0); int V(int j, int e) { bool up = (e & 1) == 0; double k = K(j) + (j == 0 ? up ? 0.02 : -0.03 : 0); return P(p, w * k, d * k, (j == 0 ? 20.4 : j == 1 ? 22.6 : j == 2 ? 23.0 : 21.8) + (up ? 1.1 : -1.1) * (j == 3 ? 0.4 : 1), e, 0xF6EEDCD8); } p.Mesh.Quad(V(t, i), V(t + 1, i), V(t + 1, i + 1), V(t, i + 1)); }
        }

        /// <summary>Where a building's own name goes on its front, how big the letters are, and half the size of the board behind them.</summary>
        public static void Name(SpotData q, out double x, out double y, out double z, out double tx, out double ty, out double size, out double wide, out double high)
        {
            double l = Math.Sqrt((double)q.tx * q.tx + (double)q.ty * q.ty), len = Math.Max(4, q.n.Length); tx = q.tx / l; ty = q.ty / l; size = Math.Max(0.06, Math.Min(q.d > 0 ? q.d / 100.0 : 0.15, (q.w / 5.0 - 0.6) / (2.7 * len))); wide = 1.35 * size * len + 0.2; high = 2.7 * size;
            bool over = q.z == 38; z = over ? 3.76 + high : q.z / 10.0; double off = over ? 0.8 : 0; x = q.x / 10.0 - tx * off; y = q.y / 10.0 - ty * off;
        }
        /// <summary>A mwendokasi station between the bus lanes: a raised platform with sliding doors, a long roof, and people waiting.</summary>
        public static void Station(SurfaceSet s, SpotData q)
        {
            if (Stations.On) { Stations.Waiting(s, q, true); return; } double l = Math.Sqrt((double)q.tx * q.tx + (double)q.ty * q.ty), tx = q.tx / l, ty = q.ty / l, x = q.x / 10.0, y = q.y / 10.0, w = q.w / 10.0, d = q.d / 10.0, end = w - 4; ModelMaker On(string surface, double uv) => new ModelMaker(s.On(surface)) { Uv = uv }.Place(x, y, tx, ty);
            var c = On("concrete", 0.4); var p = On("paint", 0); var r = On("iron", 0.4); const double floor = 0.9; c.Box(-end, end, d, 0, floor, Stone); foreach (int e in new[] { -1, 1 }) { p.Box(-end, end, 0.09, floor, floor + 0.02, 0xE8B92CFF, x: e * (d - 0.12)); p.Box(-end, end, 0.02, 0.35, 0.62, Blue, x: e * (d + 0.015)); }
            // ramps down to the crossing at both ends, with rails
            foreach (int e in new[] { -1, 1 })
            {
                int a = c.V(-d * 0.8, e * end, floor, Stone); c.V(d * 0.8, e * end, floor, Stone); c.V(d * 0.8, e * w, 0.05, Stone); c.V(-d * 0.8, e * w, 0.05, Stone); c.Mesh.Quad(a, a + 1, a + 2, a + 3); foreach (int f in new[] { -1, 1 }) { int b = c.V(f * d * 0.8, e * end, floor, Grey); c.V(f * d * 0.8, e * end, 0, Grey); c.V(f * d * 0.8, e * w, 0, Grey); c.Mesh.Tri.Add(b); c.Mesh.Tri.Add(b + 1); c.Mesh.Tri.Add(b + 2); p.Bar(e * end, f * d * 0.78, floor + 0.95, e * w, f * d * 0.78, 1.0, 0.03, Steel); p.Bar(e * w, f * d * 0.78, 0, e * w, f * d * 0.78, 1.0, 0.03, Steel); }
                p.Slab(e * (end - 2.4), 0, 0.5, d * 0.5, floor, floor + 1.9, 0x2B6CB040); p.Slab(e * (end - 2.4), 0, 0.52, d * 0.3, floor + 1.0, floor + 1.7, Pane); // ticket machine
            }
            // posts, glass sides with open doors, roof
            int bays = Math.Max(4, (int)(2 * end / 5)); double bay = 2 * end / bays; for (int i = 0; i <= bays; i++) { double at = -end + i * bay; foreach (int e in new[] { -1, 1 }) { p.Slab(at, e * (d - 0.3), 0.08, 0.08, floor, 3.75, Steel); p.Bar(at, e * (d - 0.3), 3.3, at, e * (d + 0.55), 3.78, 0.04, Steel); } }
            for (int i = 0; i < bays; i++) foreach (int e in new[] { -1, 1 })
            {
                double a = -end + i * bay, b = a + bay, side = e * (d - 0.3); bool door = i % 2 == 1; double to = door ? a + bay * 0.3 : b; p.Box(a + 0.1, to - 0.05, 0.02, floor, floor + 0.35, Blue, x: side); p.Box(a + 0.1, to - 0.05, 0.015, floor + 1.15, floor + 1.22, Steel, x: side); p.Box(a + 0.1, to - 0.05, 0.015, floor + 1.95, floor + 2.02, Steel, x: side); if (door) { p.Box(b - bay * 0.3, b - 0.1, 0.02, floor, floor + 0.35, Blue, x: side); p.Box(b - bay * 0.3, b - 0.1, 0.015, floor + 1.95, floor + 2.02, Steel, x: side); p.Box(a + bay * 0.3, a + bay * 0.3 + 0.08, 0.04, floor, floor + 2.0, Steel, x: side); p.Box(b - bay * 0.3 - 0.08, b - bay * 0.3, 0.04, floor, floor + 2.0, Steel, x: side); }
                for (double g = a + 0.3; g < to - 0.1; g += 0.42) p.Slab(g, side, 0.012, 0.012, floor + 0.35, floor + 1.95, Steel);
            }
            foreach (int e in new[] { -1, 1 }) { r.Sheet(-end - 0.9, end + 0.9, e * (d + 0.95), 3.72, e * d * 0.5, 4.12, 0.06, White); r.Sheet(-end - 0.9, end + 0.9, e * d * 0.5, 4.12, 0, 4.22, 0.06, White); p.Box(-end - 0.9, end + 0.9, 0.04, 3.52, 3.78, Blue, x: e * (d + 0.95)); p.Slab(e * (end + 0.92), 0, 0.04, d + 0.95, 3.45, 4.1, Blue); }
            // people waiting
            int seed = (int)Math.Abs(x * 3 + y * 7), many = 7 + seed % 5; for (int i = 0; i < many; i++)
            {
                double along = -end + 4 + (2 * end - 8) * ((i * 0.618 + seed * 0.13) % 1), off = i % 3 == 0 ? 0.55 : i % 3 == 1 ? -0.5 : 0.05, face = i % 2 == 0 ? 1 : -1; var m = new ModelMaker(s.On("folk")).Place(x + tx * along - ty * off, y + ty * along + tx * off, -ty * face, tx * face, floor); Passers.Stand(m, Passers.Anyone(seed + i));
            }
        }
    }
}
