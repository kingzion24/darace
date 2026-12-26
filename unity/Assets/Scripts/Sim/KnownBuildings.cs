using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>The buildings people in Dar steer by: the towers at Posta, the railway stations, the bridge and the flyover, bus terminal, airport and petrol stations.
    /// Likenesses from looking at them, not measured copies. In every model y is forward, towards the road the building looks at, and x is across.</summary>
    public static partial class Landmarks
    {
        const uint Cream = 0xF1E3C2E0, Peach = 0xF0C29AFF, Clay = 0xC4623CFF, Ribs = 0xC79A86E0, Metal = 0xC4CACF08;

        static void Known(Func<string, double, ModelMaker> on, string n, double w, double d, Func<double, double, double> gap)
        {
            ModelMaker On(string surface, double uv = 0.35) => on(surface, uv);
            if (n.StartsWith("fuel_")) { Fuel(On, n.Substring(5), w, d); return; }
            if (n.StartsWith("campus_")) { Campus(On, n.Substring(7), w, d); return; }
            if (n.StartsWith("food_")) { Grill(On, n.Substring(5), w, d); return; }
            if (n.StartsWith("works_")) { Site(On, n.Substring(6), w, d); return; }
            switch (n)
            {
                case "landmark_askaricentre": AskariCentre(On, w, d); break;
                case "landmark_mkapatowers": MkapaTowers(On, w, d); break;
                case "landmark_pssf": Twin(On, w, d); break;
                case "landmark_tpa": Ports(On, w, d); break;
                case "landmark_jubilee": Jubilee(On, w, d); break;
                case "landmark_millennium": Millennium(On, w, d); break;
                case "landmark_sgr": Crystal(On, w, d); break;
                case "landmark_tazara": Tazara(On, w, d); break;
                case "landmark_airport": Airport(On, w, d); break;
                case "landmark_magufuli": Terminal(On, w, d); break;
                case "landmark_eaclc": Eaclc(On, w, d); break;
                case "landmark_mlimani": Mlimani(On, w, d); break;
                case "landmark_mwenge": Mwenge(On, w, d); break;
                case "landmark_oldstation": OldStation(On, w, d); break;
                case "landmark_stpeter": StPeter(On, w, d); break;
                case "landmark_nyerere": Bridge(On, w, d - 7.2, gap); break;
                case "landmark_toll": Toll(On, d, gap); break;
                case "landmark_crane": Crane(On); break;
                case "landmark_tanzanite": Fork(On, w, d, true); break;
                case "bridge_fork": Fork(On, w, d, false); break;
                case "landmark_oceanroad": OceanRoad(On, w, d); break;
                case "landmark_agakhan": AgaKhan(On, w, d); break;
                case "landmark_seacliff": SeaCliff(On, w, d); break;
                case "landmark_slipway": Slipway(On, w, d); break;
                case "landmark_coco": CocoBeach(On, w, d); break;
            }
        }

        // ---- parts ----
        /// <summary>A wall that follows a line of points (x, y, x, y ...), with whole windows: the picture is four bays and four floors.</summary>
        static void Skin(ModelMaker m, double[] at, double z0, double z1, uint col, double bay = 3.2, double floor = 3.2)
        {
            double run = 0; int o = m.Mesh.Count; double total = 0; for (int i = 2; i < at.Length; i += 2) total += Gone(at, i); double k = Math.Max(1, Math.Round(total / bay)) / 4 / total, top = Math.Max(1, Math.Round((z1 - z0) / floor)) / 4;
            for (int i = 0; i < at.Length; i += 2)
            {
                if (i > 0) run += Gone(at, i); for (int e = 0; e < 2; e++) { int v = m.V(at[i], at[i + 1], e == 0 ? z0 : z1, col); m.Mesh.Uv[2 * v] = (float)(run * k); m.Mesh.Uv[2 * v + 1] = (float)(e * top); }
                if (i > 0) m.Mesh.Quad(o + i - 2, o + i - 1, o + i + 1, o + i);
            }
        }
        static double Gone(double[] at, int i) => Math.Sqrt((at[i] - at[i - 2]) * (at[i] - at[i - 2]) + (at[i + 1] - at[i - 1]) * (at[i + 1] - at[i - 1]));
        /// <summary>Four walls and a flat roof.</summary>
        static void Block(Func<string, double, ModelMaker> on, string walls, double x0, double x1, double y0, double y1, double z0, double z1, uint col, uint roof = Grey, double bay = 3.2, double floor = 3.2)
        {
            var m = on(walls, 0.1); Skin(m, new[] { x0, y0, x1, y0 }, z0, z1, col, bay, floor); Skin(m, new[] { x1, y0, x1, y1 }, z0, z1, col, bay, floor); Skin(m, new[] { x1, y1, x0, y1 }, z0, z1, col, bay, floor); Skin(m, new[] { x0, y1, x0, y0 }, z0, z1, col, bay, floor);
            Lid(on("concrete", 0.3), new[] { x0, y0, x1, y0, x1, y1, x0, y1 }, z1, roof);
        }
        static void Lid(ModelMaker m, double[] at, double z, uint col)
        { double x = 0, y = 0; int n = at.Length / 2; for (int i = 0; i < n; i++) { x += at[2 * i] / n; y += at[2 * i + 1] / n; } int o = m.V(x, y, z, col); for (int i = 0; i < n; i++) m.V(at[2 * i], at[2 * i + 1], z, col); for (int i = 0; i < n; i++) { m.Mesh.Tri.Add(o); m.Mesh.Tri.Add(o + 1 + i); m.Mesh.Tri.Add(o + 1 + (i + 1) % n); } }
        /// <summary>Points on a curve that bulges forward between (-half, y) and (half, y).</summary>
        static double[] Bow(double half, double y, double bulge, int n = 8) { var p = new double[2 * n + 2]; for (int i = 0; i <= n; i++) { double t = 2.0 * i / n - 1; p[2 * i] = t * half; p[2 * i + 1] = y + bulge * (1 - t * t); } return p; }
        static double[] Moved(double[] p, double x, double y = 0) { var o = (double[])p.Clone(); for (int i = 0; i < o.Length; i += 2) { o[i] += x; o[i + 1] += y; } return o; }
        /// <summary>A window or door with a round top, on a wall that looks forward.</summary>
        static void Arch(ModelMaker p, double x, double y, double z0, double z1, double half, uint col)
        { int o = p.V(x - half, y, z0, col); p.V(x + half, y, z0, col); for (int i = 0; i <= 8; i++) { double a = i * Math.PI / 8; p.V(x + Math.Cos(a) * half, y, z1 - half + Math.Sin(a) * half, col); } for (int i = 1; i < 10; i++) { p.Mesh.Tri.Add(o); p.Mesh.Tri.Add(o + i); p.Mesh.Tri.Add(o + i + 1); } }
        /// <summary>A flat piece between any four points.</summary>
        static void Facet(ModelMaker m, double[] a, double[] b, double[] c, double[] d, uint col) { int o = m.V(a[0], a[1], a[2], col); m.V(b[0], b[1], b[2], col); m.V(c[0], c[1], c[2], col); m.V(d[0], d[1], d[2], col); m.Mesh.Quad(o, o + 1, o + 2, o + 3); }

        // ---- Posta ----
        /// <summary>The round garden the soldier stands in: a painted kerb, lawn, a clipped hedge, red leaves and flowers.</summary>
        static void AskariGarden(SurfaceSet s, double x, double y)
        {
            const int n = 20; const double r = 4.4; ModelMaker On(string f, double uv) => new ModelMaker(s.On(f)) { Uv = uv }.Place(x, y, 0, 1); var kerb = On("paint", 0); var lawn = On("grass", 0.2); { var ring = new double[48]; for (int i = 0; i < 24; i++) { ring[2 * i] = Math.Cos(i * Math.PI / 12) * r; ring[2 * i + 1] = Math.Sin(i * Math.PI / 12) * r; } int v = lawn.Mesh.Count; Lid(lawn, ring, 0.16, 0xFFFFFFFF); for (int i = v; i < lawn.Mesh.Count; i++) { lawn.Mesh.Uv[2 * i] = lawn.Mesh.Pos[3 * i] * 0.2f; lawn.Mesh.Uv[2 * i + 1] = lawn.Mesh.Pos[3 * i + 1] * 0.2f; } }
            for (int i = 0; i < n; i++) { double a = (i + 0.5) * 2 * Math.PI / n; uint c = i % 2 == 0 ? 0xF2C230E0u : 0x1C1C1EE0u; kerb.Turned(a, () => kerb.Slab(r, 0, 0.13, r * Math.PI / n * 1.02, 0, 0.26, c)); }
            for (int i = 0; i < 16; i++) { double a = i * Math.PI / 8, c = Math.Cos(a), d = Math.Sin(a); Models.Bush(s, x + c * 3.75, y + d * 3.75, 0.36, 0.5, 0, i * 7 + 3); if (i % 2 == 0) Models.Bush(s, x + c * 2.95, y + d * 2.95, 0.36, 0.62, i % 4 == 0 ? 1 : 2, i * 11 + 5); }
        }
        /// <summary>Peach walls, arched windows upstairs and a big tiled roof, right behind the soldier.</summary>
        static void AskariCentre(Func<string, double, ModelMaker> on, double w, double d)
        {
            var m = on("concrete", 0.3); var p = on("paint", 0); var t = on("tiles", 0.25); double f = w - 0.7, s = d - 0.5; m.Box(-w + 0.5, f, s, 0, 7.6, Peach); m.Box(-w + 0.3, f + 0.2, s + 0.2, 7.3, 7.75, White); m.Box(-w + 0.4, f + 0.12, s + 0.12, 3.95, 4.2, White); m.Box(-w + 0.3, f + 0.35, s + 0.1, 0, 0.2, Stone);
            t.Box(-w - 0.3, w - 0.1, d + 0.1, 7.75, 11.6, Clay, -0.7, 0.3, d * 0.45); int n = (int)(2 * s / 2.4); double step = 2 * s / n;
            for (int i = 0; i < n; i++) { double x = -s + (i + 0.5) * step; Arch(p, x, f + 0.03, 4.75, 7.0, 0.72, 0xFBF3E2E0); Arch(p, x, f + 0.05, 4.85, 6.88, 0.6, Pane); p.Box(f + 0.05, f + 0.08, 0.03, 4.85, 6.8, 0xFBF3E2E0, x: x); p.Slab(f + 0.04, x, 0.04, step * 0.4, 0.3, 2.6, Pane); p.Box(f, f + 0.1, 0.03, 0.2, 2.6, White, x: x); m.Box(f, f + 0.22, 0.17, 0, 4, Peach, x: x - step / 2); }
            // the other three sides are seen from the streets round it
            foreach (int e in new[] { -1, 1 }) for (double y = -w + 1.7; y < f - 1; y += 2.4) { Lancet(p, true, e * (s + 0.03), y, 4.85, 6.9, 0.66, 0xFBF3E2E0); Lancet(p, true, e * (s + 0.05), y, 4.95, 6.78, 0.54, Pane); p.Slab(y, e * (s + 0.02), 0.8, 0.03, 0.4, 2.8, Pane); }
            for (int i = 0; i < n; i++) { double x = -s + (i + 0.5) * step, y = -w + 0.5; Arch(p, x, y - 0.03, 4.75, 7.0, 0.72, 0xFBF3E2E0); Arch(p, x, y - 0.05, 4.85, 6.88, 0.6, Pane); p.Slab(y - 0.02, x, 0.03, step * 0.36, 0.4, 2.8, Pane); p.Slab(y - 0.5, x, 0.5, step * 0.44, 3.0, 3.08, 0x2D7A55E0); }
            m.Box(f, f + 0.22, 0.17, 0, 4, Peach, x: s - 0.1); { int o = p.V(-s, f + 0.1, 3.35, 0x2D7A55E0); p.V(s, f + 0.1, 3.35, 0x2D7A55E0); p.V(s, f + 1.25, 2.75, 0x2D7A55E0); p.V(-s, f + 1.25, 2.75, 0x2D7A55E0); p.Mesh.Quad(o, o + 1, o + 2, o + 3); p.Box(f + 1.22, f + 1.26, s, 2.5, 2.78, 0x23664AE0); }
        }
        /// <summary>Cream and red-brown ribs from the ground to the top, dark curved glass in the middle, and a stepped crown.</summary>
        static void MkapaTowers(Func<string, double, ModelMaker> on, double w, double d)
        {
            const double top = 66; double f = w - 1.2; Block(on, "glass", -d + 0.2, d - 0.2, -w + 0.2, f - 0.2, 0, top, 0xB8A294FF, 0x9A948AFF); var p = on("paint", 0); var m = on("concrete", 0.2); m.Box(-w - 0.4, w + 0.2, d + 0.4, 0, 5, Cream); p.Box(w + 0.18, w + 0.24, d - 0.6, 0.4, 3.9, Pane);
            for (int i = 0; i < 6; i++) { double x = d - 0.35 - i * (d - 2.3) / 5; uint c = i % 2 == 0 ? Cream : Ribs; foreach (int e in new[] { -1, 1 }) { p.Box(f - 0.4, f + 0.25, 0.28, 5, top + 1, c, x: e * x); p.Box(-w - 0.1, -w + 0.5, 0.28, 5, top + 1, c, x: e * x); } }
            int side = 5; for (int i = 0; i < side; i++) { double y = -w + 0.4 + (f + w - 0.8) * i / (side - 1); foreach (int e in new[] { -1, 1 }) p.Box(y - 0.28, y + 0.28, 0.28, 5, top + 1, i % 2 == 0 ? Cream : Ribs, x: e * d); }
            Skin(on("glass", 0.1), Bow(2.3, f - 0.1, 1.7), 5, top + 3, 0x8A6A58FF); Lid(m, Bow(2.3, f - 0.1, 1.7), top + 3, Stone); foreach (int e in new[] { -1, 1 }) p.Box(f - 0.4, f + 0.5, 0.22, 5, top + 4, Cream, x: e * 2.35);
            m.Box(-w - 0.3, f + 0.5, d + 0.3, top, top + 1.4, Cream); m.Box(-w + 1, f - 0.6, d - 1.4, top + 1.4, top + 5, Ribs); m.Box(-w + 2, f - 1.6, d - 2.6, top + 5, top + 8, Cream); m.Box(-1, 1, 1, top + 8, top + 10.5, Cream, -0.1, 0.1, 0.1); p.Rod(0, 0, top + 10, 0, 0, top + 19, 0.16, 0.05, Metal, 6);
        }
        /// <summary>One of the two tallest towers: sea-green glass, a curved front, and a light crown.</summary>
        static void Twin(Func<string, double, ModelMaker> on, double w, double d)
        {
            const double top = 92; double f = w - 2; Block(on, "glass", -d + 0.3, d - 0.3, -w, f, 0, top, 0x9FE2DAFF); Skin(on("glass", 0.1), Bow(d - 0.4, f, 2, 10), 4, top + 2, 0xA8EAE0FF); Lid(on("concrete", 0.3), Bow(d - 0.4, f, 2, 10), top + 2, White);
            var p = on("paint", 0); p.Box(-w - 0.15, f + 0.35, 0.95, 0, top * 0.68, Cream, x: -d + 0.75); p.Box(-w - 0.15, f + 0.2, 0.5, 0, top + 1, 0xDDE6E4C0, x: d - 0.35); for (int i = 1; i < 12; i++) p.Box(f + 0.3, f + 0.42, 0.95, i * 5.2, i * 5.2 + 1.4, Pane, x: -d + 0.75);
            var m = on("concrete", 0.2); m.Box(-w - 0.4, w + 0.4, d + 0.4, 0, 4.2, Stone); p.Box(w + 0.38, w + 0.44, d - 0.8, 0.3, 3.4, Pane); for (int i = 0; i < 10; i++) { double a = -d + 2 * d * i / 10, b = -d + 2 * d * (i + 1) / 10, za = top + 2.5 + 3.4 * (1 - a * a / d / d), zb = top + 2.5 + 3.4 * (1 - b * b / d / d); Facet(p, new[] { a, -w - 0.6, za }, new[] { b, -w - 0.6, zb }, new[] { b, w + 0.3, zb }, new[] { a, w + 0.3, za }, 0xEFF2EEC0); Facet(p, new[] { a, w + 0.3, za - 1.1 }, new[] { b, w + 0.3, zb - 1.1 }, new[] { b, w + 0.3, zb }, new[] { a, w + 0.3, za }, 0xEFF2EEC0); }
            p.Rod(0, -1, top + 5, 0, -1, top + 14, 0.14, 0.05, Metal, 6);
        }
        /// <summary>The ports authority: a pale slab with a bulging blue front and a white fin like a sail.</summary>
        static void Ports(Func<string, double, ModelMaker> on, double w, double d)
        {
            const double top = 96; double f = w - 2.2; Block(on, "flats_white", -d + 0.2, d - 0.2, -w, f, 4, top, Cream); Skin(on("glass", 0.1), Moved(Bow(d * 0.62, f, 2.3, 10), d * 0.18), 4, top + 3, 0xC8E2FFFF); Lid(on("concrete", 0.3), Moved(Bow(d * 0.62, f, 2.3, 10), d * 0.18), top + 3, White);
            var p = on("paint", 0); for (int i = 0; i < 12; i++) { double z = 4 + i * 8.6, t = i / 11.0, out1 = 1.2 + 1.9 * Math.Sin(t * Math.PI); p.Box(f - 1, f + out1, 0.3, z, z + 8.65, 0xF4F2EAD0, tw: 0.3, ty1: f + 1.2 + 1.9 * Math.Sin(Math.Min(1, (i + 1) / 11.0) * Math.PI), x: -d * 0.5); }
            var m = on("concrete", 0.2); m.Box(-w - 0.4, w + 0.4, d + 0.4, 0, 4.4, Stone); p.Box(w + 0.38, w + 0.44, d - 0.8, 0.3, 3.5, Pane); p.Rod(0, -2, top, 0, -2, top + 11, 0.16, 0.05, Metal, 6); m.Box(-w + 1.5, f - 1.5, d * 0.5, top, top + 4, White);
        }
        static void Jubilee(Func<string, double, ModelMaker> on, double w, double d)
        {   // grey stone round blue-grey glass
            const double top = 52; Block(on, "glass", -d + 0.3, d - 0.3, -w + 0.3, w - 0.8, 5, top, 0xD4DCE2FF); var m = on("concrete", 0.2); var p = on("paint", 0); m.Box(-w, w, d, 0, 5, 0xA6A5A2FF); p.Box(w, w + 0.05, d - 1, 0.4, 4, Pane); foreach (int e in new[] { -1, 1 }) { m.Box(-w, w - 0.3, 1.3, 5, top + 2, 0xB2B1ADFF, x: e * (d - 1.3)); m.Box(w - 1, w - 0.2, 0.4, 5, top - 6, 0xB2B1ADFF, x: e * d * 0.3); }
            m.Box(-w, w - 0.3, d, top, top + 2.6, 0xB2B1ADFF); m.Box(-w + 2, w - 3, d * 0.5, top + 2.6, top + 6, 0x9A9996FF);
        }

        // ---- along the roads out of town ----
        static void Millennium(Func<string, double, ModelMaker> on, double w, double d)
        {   // grey and white bands with a curved green-blue strip down the middle, on a round tiled base
            const double top = 58; double f = w - 4; var m = on("concrete", 0.3); var p = on("paint", 0); Block(on, "flats_white", -d + 3, d - 3, -w + 1, f, 5, top, 0xDCE0E4FF); for (int i = 0; i < 16; i++) p.Box(-w + 0.8, f + 0.2, d - 2.8, 7.4 + i * 3.2, 8.1 + i * 3.2, i % 2 == 0 ? 0xF4F2ECE0u : 0xB9BDC2E0u);
            Skin(on("glass", 0.1), Bow(3.2, f, 1.9), 5, top + 5, 0xA4E8E4FF); Lid(m, Bow(3.2, f, 1.9), top + 5, White); Skin(m, Bow(d, w - 4, 4, 14), 0, 5.4, 0xDCC6A2FF); Lid(m, Bow(d, w - 4, 4, 14), 5.4, Stone); m.Box(-w, w - 4, d, 0, 5.4, 0xDCC6A2FF); Skin(p, Bow(d - 0.4, w - 3.9, 4, 14), 0.4, 3.6, Pane); m.Box(-w + 2, f - 2, d - 6, top, top + 4, White);
        }
        /// <summary>The new railway station: a dark blue crystal of glass, like tanzanite.</summary>
        static void Crystal(Func<string, double, ModelMaker> on, double w, double d)
        {
            var p = on("paint", 0); var m = on("concrete", 0.3); m.Box(-w, w, d, 0, 0.5, Stone); double[][] low = new double[10][], mid = new double[10][], high = new double[10][]; double[] kx = { -1, -0.55, 0.1, 0.62, 1, 1, 0.55, -0.1, -0.6, -1 }, ky = { 0.62, 0.95, 0.88, 1, 0.6, -0.55, -0.95, -0.9, -1, -0.6 }, up = { 8.5, 10.5, 7.8, 10, 8.4, 9.4, 8, 10.4, 8.4, 10 };
            for (int i = 0; i < 10; i++) { low[i] = new[] { kx[i] * d * 0.86, ky[i] * w * 0.84, 0.5 }; mid[i] = new[] { kx[i] * d, ky[i] * w, up[i] }; high[i] = new[] { kx[i] * d * 0.42 + (i % 3 - 1) * 1.1, ky[i] * w * 0.4, 16.5 + (i * 7 % 5) * 0.9 }; } double[] peak = { 0.8, -0.5, 21 };
            uint[] blue = { 0x1B2E5222, 0x24407022, 0x16264622, 0x2D4E8822 }; for (int i = 0; i < 10; i++) { int j = (i + 1) % 10; Facet(p, low[i], low[j], mid[j], mid[i], blue[i % 4]); Facet(p, mid[i], mid[j], high[j], high[j], blue[(i + 1) % 4]); Facet(p, mid[i], high[j], high[i], high[i], blue[(i + 3) % 4]); Facet(p, high[i], high[j], peak, peak, blue[(i + 2) % 4]);
                void Edge(double[] a, double[] b) => p.Bar(a[1], a[0], a[2], b[1], b[0], b[2], 0.07, 0x9FB6D0A0); Edge(low[i], mid[i]); Edge(mid[i], mid[j]); Edge(mid[i], high[i]); Edge(mid[i], high[j]); Edge(high[i], high[j]); Edge(high[i], peak); }
            p.Box(w * 0.8, w + 0.9, d * 0.42, 3.7, 4.0, White); p.Box(w * 0.86, w * 0.9, d * 0.36, 0.5, 3.6, 0xBFD8E030); for (int i = 0; i < 4; i++) p.Rod(-d * 0.38 + i * d * 0.76 / 3, w + 0.6, 0, -d * 0.38 + i * d * 0.76 / 3, w + 0.6, 3.7, 0.13, 0.13, White, 8);
        }
        /// <summary>A long cream front of tall narrow windows between columns, under a wide flat roof.</summary>
        static void Tazara(Func<string, double, ModelMaker> on, double w, double d)
        {
            var m = on("concrete", 0.3); var p = on("paint", 0); double f = w - 2.6; m.Box(-w, f, d - 1, 0, 12, Cream); m.Box(-w - 0.4, w, d, 12, 12.7, 0xF7EEDAFF); m.Box(f, w - 0.4, d - 5, 3.5, 3.9, 0xF7EEDAFF); m.Box(-w - 0.4, w + 1.2, d + 0.6, 0, 0.35, Stone); p.Box(w - 0.5, w - 0.42, d - 5, 3.9, 4.8, 0xD8CDB2E0); int n = (int)((2 * d - 10) / 2.1); double s = (2 * d - 10) / n;
            for (int i = 0; i <= n; i++) { double x = -d + 5 + i * s; m.Box(f, f + 0.45, 0.24, 3.9, 12, 0xF7EEDAFF, x: x); if (i % 2 == 0) m.Rod(x, w - 0.7, 0.3, x, w - 0.7, 3.5, 0.24, 0.24, 0xF7EEDAFF, 8); if (i < n) { p.Slab(f + 0.03, x + s / 2, 0.03, s * 0.3, 4.6, 11.3, Pane); for (int k = 1; k < 3; k++) p.Slab(f + 0.06, x + s / 2, 0.05, s * 0.32, 4.6 + k * 2.25, 4.95 + k * 2.25, Cream); p.Slab(f + 0.03, x + s / 2, 0.03, s * 0.36, 0.4, 3, Pane); } }
            foreach (int e in new[] { -1, 1 }) { double x = e * (d - 3); p.Slab(f + 0.05, x, 0.05, 1.9, 1, 11.4, 0x6E675AFF); for (int i = 0; i < 6; i++) m.Box(f, f + 0.25, 0.09, 1, 11.4, Cream, x: x - 1.9 + i * 0.76); for (int i = 0; i < 14; i++) m.Box(f, f + 0.25, 1.95, 1 + i * 0.8, 1.16 + i * 0.8, Cream, x: x); }
            p.Rod(0, f + 0.4, 10.4, 0, f + 0.62, 10.4, 0.85, 0.85, Dark, 18, true); p.Rod(0, f + 0.62, 10.4, 0, f + 0.66, 10.4, 0.75, 0.75, White, 18, true, 0xFFFBEFFF); p.Slab(f + 0.68, 0, 0.02, 0.04, 10.4, 11, Dark); p.Slab(f + 0.68, 0.2, 0.02, 0.2, 10.36, 10.44, Dark);
        }
        static void Airport(Func<string, double, ModelMaker> on, double w, double d)
        {   // a glass hall under one long white wave of a roof, on slim columns
            Block(on, "glass", -d + 1, d - 1, -w + 1, w - 5, 0, 9, 0xD8F0F4FF); var p = on("paint", 0); var m = on("concrete", 0.3); m.Box(-w, w, d, 0, 0.3, Stone); const int n = 14; double Z(int i) => 9.4 + 4.4 * Math.Sin(Math.PI * Math.Min(1, i * 1.15 / n)); for (int i = 0; i < n; i++) { double a = w + 0.5 - (2 * w + 0.5) * i / n, b = w + 0.5 - (2 * w + 0.5) * (i + 1) / n; Facet(p, new[] { -d, a, Z(i) }, new[] { d, a, Z(i) }, new[] { d, b, Z(i + 1) }, new[] { -d, b, Z(i + 1) }, 0xF4F5F2B0); foreach (int e in new[] { -1, 1 }) Facet(p, new[] { e * (d - 1.05), a, 8.9 }, new[] { e * (d - 1.05), b, 8.9 }, new[] { e * (d - 1.05), b, Z(i + 1) }, new[] { e * (d - 1.05), a, Z(i) }, Metal); }
            p.Box(w + 0.35, w + 0.55, d, 8.6, 9.5, 0xF4F5F2B0); for (double x = -d + 3; x < d - 2; x += 7) { p.Rod(x, w - 1.6, 0, x, w - 1.6, 5.4, 0.2, 0.16, White, 8); foreach (int e in new[] { -1, 1 }) p.Bar(w - 1.6, x, 5.3, w - 1.0, x + e * 2.4, 9.6, 0.1, White); } p.Box(w - 4.95, w - 4.7, d - 1, 3.5, 4.2, 0x1D5FA8C0);
        }
        /// <summary>The upcountry bus terminal: a half-round hall of grey metal with long curved roofs on both sides.</summary>
        static void Terminal(Func<string, double, ModelMaker> on, double w, double d)
        {
            var p = on("paint", 0); var r = on("iron", 0.33); var m = on("concrete", 0.3); double big = d * 0.4; m.Box(-w, w, d, 0, 0.3, Stone); const int n = 14; void Vault(double x, double half, double low, double rise, double y0, double y1, uint col) { for (int i = 0; i < n; i++) { double a = Math.PI * i / n, b = Math.PI * (i + 1) / n; Facet(r, new[] { x + Math.Cos(a) * half, y0, low + Math.Sin(a) * rise }, new[] { x + Math.Cos(a) * half, y1, low + Math.Sin(a) * rise }, new[] { x + Math.Cos(b) * half, y1, low + Math.Sin(b) * rise }, new[] { x + Math.Cos(b) * half, y0, low + Math.Sin(b) * rise }, col); } }
            Vault(0, big, 0, big * 1.12, -w, w - 0.6, 0xD2D8DCFF); foreach (int e in new[] { -1, 1 }) { double x = e * (big + (d - big) / 2), half = (d - big) / 2 + 0.3; Vault(x, half, 5.6, 2.6, -w, w - 1.5, 0xC2CACFFF); Block(on, "glass", x - half + 0.6, x + half - 0.6, -w + 1, w - 3, 0, 5.6, 0xE2E8EAFF); p.Box(w - 3, w - 2.8, half - 0.6, 3.0, 4.0, 0xE07B28D0, x: x); for (int i = 0; i < 5; i++) p.Rod(x - half + 0.8 + i * (half - 0.8) / 2, w - 1.9, 0, x - half + 0.8 + i * (half - 0.8) / 2, w - 1.9, 5.8, 0.16, 0.16, White, 8); }
            // the round glass front, with its ribs and the way in
            { var g = on("paint", 0); int o = g.V(0, w - 1.2, 0, 0x5E7F9428); for (int i = 0; i <= 20; i++) { double a = Math.PI * i / 20; g.V(Math.Cos(a) * (big - 0.2), w - 1.2, Math.Sin(a) * (big * 1.12 - 0.2), 0x5E7F9428); if (i > 0) { g.Mesh.Tri.Add(o); g.Mesh.Tri.Add(o + i); g.Mesh.Tri.Add(o + i + 1); } } }
            for (int i = 1; i < 8; i++) { double x = -big + 2 * big * i / 8, z = Math.Sqrt(Math.Max(0, 1 - x * x / big / big)) * big * 1.12; p.Box(w - 1.2, w - 0.95, 0.1, 0, z, White, x: x); } for (int i = 1; i < 5; i++) { double z = i * big * 0.23, x = Math.Sqrt(Math.Max(0, 1 - z * z / big / big / 1.2544)) * big; p.Box(w - 1.2, w - 1.0, x, z, z + 0.16, White); }
            p.Box(w - 1, w + 0.45, big * 0.62, 5.5, 7.3, 0xE07B28D0); foreach (int e in new[] { -1, 1 }) p.Rod(e * big * 0.55, w + 0.1, 0, e * big * 0.55, w + 0.1, 5.5, 0.2, 0.2, White, 8);
        }
        /// <summary>The East Africa Commercial and Logistics Centre at Ubungo: four long floors with round corners, and a round glass hall in front. Outline from the open map, the rest is a likeness.</summary>
        static void Eaclc(Func<string, double, ModelMaker> on, double w, double d)
        {
            const double top = 17; double f = w - 6, r = 6; var m = on("concrete", 0.3); var p = on("paint", 0); var at = new List<double> { d, -w }; for (int i = 0; i <= 6; i++) { double a = i * Math.PI / 12; at.Add(d - r + Math.Cos(a) * r); at.Add(f - r + Math.Sin(a) * r); }
            for (int i = 6; i >= 0; i--) { double a = i * Math.PI / 12; at.Add(-d + r - Math.Cos(a) * r); at.Add(f - r + Math.Sin(a) * r); } at.Add(-d); at.Add(-w); at.Add(d); at.Add(-w); var ring = at.ToArray(); double[] Out(double by) { var o = (double[])ring.Clone(); for (int i = 0; i < o.Length; i += 2) { o[i] *= 1 + by / d; o[i + 1] *= 1 + by / w; } return o; }
            Skin(on("glass", 0.1), ring, 0, top, 0xBCD8E6FF, 3.2, 4.2); Lid(m, ring, top, Grey); for (int i = 0; i <= 4; i++) { var b = Out(0.25); double z = i == 0 ? 3.7 : i * 4.2; Skin(p, b, z - 0.55, z + 0.75, i == 4 ? 0xC4161CE0 : 0xF1EEE6E0); }
            for (double x = -d + r; x <= d - r + 0.1; x += (2 * d - 2 * r) / 12) p.Box(f, f + 0.5, 0.35, 0, top + 0.6, 0xF1EEE6E0, x: x); m.Box(-w - 0.5, w, d + 0.5, 0, 0.2, Stone);
            // the round hall, with the name over the doors
            double hall = Math.Min(17, d * 0.36); Skin(on("glass", 0.1), Bow(hall, f, 5.4, 12), 0.2, 13.6, 0xA9D6EAFF, 3.2, 4.2); Skin(p, Bow(hall + 0.4, f, 5.9, 12), 13.4, 18.6, 0xF1EEE6E0); Lid(m, Bow(hall + 0.4, f, 5.9, 12), 18.6, Grey); Skin(p, Bow(hall + 0.6, f, 6.1, 12), 4.2, 4.9, 0xC4161CE0); p.Box(w - 0.7, w + 0.95, 7.8, 13.6, 18.8, 0x1B3F7AE0);
        }
        /// <summary>The shopping mall at Mlimani: long and low in sand and brick colours, a covered walk along the shops, and a high gate in the middle.</summary>
        static void Mlimani(Func<string, double, ModelMaker> on, double w, double d)
        {
            var m = on("concrete", 0.3); var p = on("paint", 0); var r = on("iron", 0.33); double f = w - 3; m.Box(-w, f, d, 0, 8, 0xE9D3AAFF); m.Box(-w - 0.2, f + 0.25, d + 0.2, 7.4, 8.3, Clay); m.Box(-w, w, d, 0, 0.18, Stone); p.Box(f, f + 0.05, d - 0.6, 0.3, 3.7, Pane); p.Box(f, w + 0.02, d - 0.4, 3.95, 4.3, Clay); int n = (int)(d / 3); double s = 2 * d / n;
            for (int i = 0; i <= n; i++) { double x = -d + i * s; if (Math.Abs(x) < 8) continue; m.Rod(x * 0.995, w - 0.4, 0.18, x * 0.995, w - 0.4, 3.95, 0.24, 0.24, 0xE9D3AAFF, 8); if (i % 4 == 2) { m.Box(f - 0.2, f + 0.5, s * 0.55, 0, 9.4, 0xD9A873FF, x: x); m.Box(f - 0.3, f + 0.6, s * 0.6, 9.4, 9.8, Clay, x: x); } else p.Box(f + 0.02, f + 0.06, s * 0.3, 5.2, 6.7, Pane, x: x); }
            foreach (int e in new[] { -1, 1 }) for (int k = 0; k < 2; k++) { double x = e * d * (0.32 + k * 0.4); for (int i = 0; i < 6; i++) { double a = Math.PI * i / 6, b = Math.PI * (i + 1) / 6, h = d * 0.13; Facet(r, new[] { x + Math.Cos(a) * h, -w + 2, 8 + Math.Sin(a) * 2.6 }, new[] { x + Math.Cos(a) * h, f - 1.5, 8 + Math.Sin(a) * 2.6 }, new[] { x + Math.Cos(b) * h, f - 1.5, 8 + Math.Sin(b) * 2.6 }, new[] { x + Math.Cos(b) * h, -w + 2, 8 + Math.Sin(b) * 2.6 }, 0xC2CACFFF); } }
            m.Box(f - 5, w, 1.3, 0, 12.8, 0xD9A873FF, x: 8); m.Box(f - 5, w, 1.3, 0, 12.8, 0xD9A873FF, x: -8); m.Box(f - 5, w + 0.9, 10, 9.4, 13, 0xE9D3AAFF); m.Box(f - 5.2, w + 1.05, 10.3, 13, 13.5, Clay); p.Box(f + 0.4, f + 0.5, 6.8, 0.2, 9.4, 0x9CC6D828); for (int i = -2; i <= 2; i++) p.Box(f + 0.5, f + 0.6, 0.07, 0.2, 9.4, White, x: i * 2.6);
        }
        /// <summary>Mwenge bus terminal: two floors of shops behind long iron roofs where the daladalas stop.</summary>
        static void Mwenge(Func<string, double, ModelMaker> on, double w, double d)
        {
            var m = on("concrete", 0.3); var p = on("paint", 0); var r = on("iron", 0.33); double f = w - 7; m.Box(-w, f, d - 1, 0, 7.8, 0xEFE6D0FF); m.Box(-w - 0.3, f + 0.4, d - 0.7, 7.8, 8.3, Blue | 0xE0); m.Box(-w, w, d, 0, 0.18, Stone); m.Box(f, f + 1.6, d - 1, 3.7, 3.95, White); int n = (int)(d / 2); double s = (2 * d - 2) / n; for (int i = 0; i < n; i++) { double x = -d + 1 + (i + 0.5) * s; p.Box(f, f + 0.05, s * 0.4, 0.2, 2.9, i % 3 == 0 ? 0x1D5FA8C0 : i % 3 == 1 ? Pane : 0x7C8A90C0, x: x); p.Box(f, f + 0.05, s * 0.32, 4.7, 6.3, Pane, x: x); m.Rod(x - s / 2, f + 1.4, 0, x - s / 2, f + 1.4, 3.7, 0.13, 0.13, White, 6); }
            p.Box(f + 1.5, f + 1.56, d - 1, 3.95, 4.9, 0xB4B0A8E0); foreach (int e in new[] { -1, 1 }) Facet(r, new[] { -d + 1, w - 2.5, 4.6 }, new[] { d - 1, w - 2.5, 4.6 }, new[] { d - 1, w - 2.5 + e * 2.4, 5.4 }, new[] { -d + 1, w - 2.5 + e * 2.4, 5.4 }, 0x9DB6C8FF); for (double x = -d + 3; x < d - 2; x += 5.5) p.Rod(x, w - 2.5, 0.18, x, w - 2.5, 4.7, 0.14, 0.14, White, 8); p.Box(w - 0.3, w + 0.2, 9, 6.4, 8.2, 0x1D5FA8E0); foreach (int e in new[] { -1, 1 }) p.Rod(e * 8.4, w - 0.05, 0, e * 8.4, w - 0.05, 6.4, 0.18, 0.18, White, 8);
        }
        /// <summary>A fast food restaurant beside the road, in the colours of the chain. The name hangs over the front (see KNOWN in build-map.mjs).</summary>
        /// <summary>The gate of a university or college: two pillars with the name between them on a beam, a guard's hut, walls with railings, flags and flowers.</summary>
        static void Campus(Func<string, double, ModelMaker> on, string kind, double w, double d)
        {
            uint own = 0x16305AE0, line = 0xE8B92CE0; switch (kind) { case "udsm": case "coict": case "duce": own = 0x1B3F8BE0; break; case "dit": own = 0x7A1F1CE0; break; case "cbe": own = 0x14532DE0; break; case "veta": own = 0x0F4C81E0; break; case "police": own = 0x14213DE0; line = 0xF4F2EAE0; break; case "muhas": own = 0x0B6E4FE0; line = 0xF4F2EAE0; break; }
            var p = on("paint", 0); var m = on("concrete", 0.3); double post = d * 0.62; m.Box(-w, w, post, 0, 0.06, 0xC9C5BCFF);
            foreach (int e in new[] { -1, 1 })
            {
                double x = e * post; m.Slab(0, x, 0.55, 0.55, 0, 6.3, White); p.Slab(0, x, 0.6, 0.6, 0, 0.5, own); p.Slab(0, x, 0.6, 0.6, 3.5, 3.75, line); m.Slab(0, x, 0.68, 0.68, 6.3, 6.5, Stone); double from = post + 0.55, to = d, mid = e * (from + to) / 2, half = (to - from) / 2; m.Slab(0, mid, 0.14, half, 0, 1.0, 0xE9DFC8FF); p.Slab(0, mid, 0.17, half, 1.0, 1.1, own); for (double a = from + 0.15; a < to; a += 0.32) p.Slab(0, e * a, 0.025, 0.025, 1.1, 2.1, Dark); p.Slab(0, mid, 0.03, half, 2.0, 2.08, Dark);
                p.Rod(e * (d - 0.4), w - 0.4, 0, e * (d - 0.4), w - 0.4, 7.6, 0.05, 0.035, 0xD8DCE0B0, 6); p.Slab(w - 0.4 - 0.62, e * (d - 0.4), 0.6, 0.015, 6.6, 7.5, e > 0 ? 0x1EB53AE0 : own); if (e > 0) p.Slab(w - 0.4 - 0.62, e * (d - 0.4), 0.6, 0.02, 6.95, 7.15, 0x1B1B1EE0);
            }
            m.Box(-0.38, 0.38, post, 4.05, 6.0, White); p.Box(-0.42, 0.42, post - 0.2, 4.12, 5.94, own); p.Box(-0.46, 0.46, post + 0.1, 6.0, 6.14, line); p.Box(-0.5, 0.5, post - 0.4, 3.95, 4.05, line);
            // the hut in the middle, with a barrier on each side
            m.Box(-1.1, 0.5, 0.75, 0, 2.5, 0xEFE6D2FF); p.Box(0.5, 0.53, 0.5, 1.0, 2.1, Pane); foreach (int e in new[] { -1, 1 }) { p.Box(-0.7, 0.2, 0.02, 1.0, 2.1, Pane, x: e * 0.77); for (int i = 0; i < 6; i++) p.Slab(0.75, e * (0.95 + (i + 0.5) * (post - 1.5) / 6), 0.05, (post - 1.5) / 12, 0.95, 1.08, i % 2 == 0 ? 0xC8261CE0u : White); } p.Box(-1.3, 0.75, 0.95, 2.5, 2.64, own);
        }
        static void Grill(Func<string, double, ModelMaker> on, string kind, double w, double d)
        {
            uint band = 0xC8102EE0, line = 0xF4F2EAE0; switch (kind) { case "subway": band = 0x00793AE0; line = 0xF2C230E0; break; case "marrybrown": line = 0xF2C230E0; break; case "pizzahut": band = 0xB5121BE0; line = 0x23262BE0; break; case "steers": band = 0x8C1D18E0; line = 0xE8A81EE0; break; case "samakisamaki": case "azamicecream": band = 0x15508CE0; break; case "realburger": band = 0xB8461BE0; line = 0xF2C230E0; break; }
            var m = on("concrete", 0.3); var p = on("paint", 0); double f = w - 1.2, s = d - 0.5; m.Box(-w, w, d, 0, 0.14, Stone); m.Box(-w + 0.2, f, s, 0.14, 4.9, White); p.Box(f, f + 0.04, s - 0.5, 0.5, 3.0, Pane); foreach (int e in new[] { -1, 1 }) p.Box(-w + 1.6, f - 0.6, 0.03, 0.8, 3.0, Pane, x: e * (s + 0.02)); for (int i = 0; i <= 5; i++) p.Box(f + 0.03, f + 0.1, 0.05, 0.14, 3.0, line, x: -s + 0.5 + i * (2 * s - 1) / 5);
            p.Box(-w + 0.05, f + 0.2, s + 0.15, 3.45, 5.3, band); p.Box(-w, f + 0.24, s + 0.19, 3.3, 3.45, line); { int o = p.V(-s + 0.3, f + 0.2, 3.35, band); p.V(s - 0.3, f + 0.2, 3.35, band); p.V(s - 0.3, w - 0.05, 2.75, band); p.V(-s + 0.3, w - 0.05, 2.75, band); p.Mesh.Quad(o, o + 1, o + 2, o + 3); }
            p.Slab(w - 0.3, d - 0.4, 0.13, 0.13, 0, 6.2, 0x55595DE0); p.Slab(w - 0.3, d - 0.4, 0.2, 0.85, 6.2, 8.2, band); p.Slab(w - 0.3, d - 0.4, 0.22, 0.6, 6.6, 7.8, line);
        }
        static void StPeter(Func<string, double, ModelMaker> on, double w, double d)
        {
            var m = on("paint", 0); var p = on("paint", 0); m.Box(-w, w - 3, d - 0.8, 0, 5, White); Roof(on("tiles", 0.25), -w - 0.4, w - 2.6, d, 4.8, 10, Clay); m.Gable(w - 3, d - 0.8, 5, 9.4, White); m.Gable(-w, d - 0.8, 5, 9.4, White); for (int i = 0; i < 5; i++) foreach (int e in new[] { -1, 1 }) Lancet(p, true, e * (d - 0.77), -w + 2 + i * 3, 1.3, 4, 0.55, Pane);
            Lancet(p, false, w - 2.97, 0, 0, 3.6, 0.9, 0x4A2F1EFF); p.Rod(0, w - 3, 6.4, 0, w - 2.93, 6.4, 1, 1, Pane, 16, true); m.Slab(w - 1.6, -d + 1.4, 1.2, 1.2, 0, 13, White); on("tiles", 0.25).Box(w - 3, w - 0.2, 1.4, 13, 16.4, Clay, w - 1.65, w - 1.55, 0.05, -d + 1.4); p.Slab(w - 0.38, -d + 1.4, 0.03, 0.5, 10.4, 12.2, Dark); p.Slab(w - 1.6, -d + 1.4, 0.06, 0.06, 16.2, 18, Gold); p.Slab(w - 1.6, -d + 1.4, 0.06, 0.45, 17.2, 17.35, Gold);
        }

        // ---- bridge, toll gate, port ----
        static void Bridge(Func<string, double, ModelMaker> on, double w, double half, Func<double, double, double> gap)
        {
            var m = on("concrete", 0.3); var p = on("paint", 0); // the slab, the parapets and the columns are drawn by MapMesh.Decks
            foreach (int e in new[] { -1, 1 })
            {   // a slim white mast in the middle of the deck, and one fan of cables on each side of it
                double at = e * w * 0.42, x = 0; for (double q = 0; q < 6 && gap(at, x) < 0.7; q += 0.25) x = gap(at, q) > gap(at, -q) ? q : -q; m.Slab(at, x, 1.5, 0.55, 0, 1.2, 0xD9D6CCFF); p.Box(at - 0.75, at + 0.75, 0.42, 1.2, 31, 0xF4F4F0D0, at - 0.45, at + 0.45, 0.34, x); p.Box(at - 0.6, at + 0.6, 0.42, 31, 32.4, 0xF4F4F0D0, at - 0.2, at + 0.2, 0.2, x);
                for (int k = 0; k < 9; k++) foreach (int f in new[] { -1, 1 }) p.Rod(x, at, 30.4 - k * 1.5, x, at + f * (43 - k * 4.4), 0.5, 0.055, 0.055, 0xF7F7F4C0, 4);
            }
        }
        /// <summary>One of the five forks of the Tanzanite Bridge: a stem in the sea, a prong on each side of the road and cables down to the edge of the deck. z is 0 on the road.
        /// The middle one carries the blue gem that gives the bridge its name; where exactly it hangs in real life we do not know.</summary>
        static void Fork(Func<string, double, ModelMaker> on, double reach, double half, bool gem)
        {
            const uint pale = 0xF1F0EAE0, wire = 0xF7F7F4C0, blue = 0x3B4FD0A0, deep = 0x26309A90; const double top = 15; var m = on("concrete", 0.3); var p = on("paint", 0); double x = half + 0.75;
            m.Box(-2.4, 2.4, half * 0.55, -7, -2.6, 0xC9C6BDFF, -1.5, 1.5, half * 0.8); m.Box(-1.5, 1.5, x + 0.55, -2.6, -1.3, 0xD9D6CCFF);
            foreach (int e in new[] { -1, 1 })
            {
                p.Box(-1.25, 1.25, 0.55, -1.6, 1.2, pale, -1.1, 1.1, 0.5, e * x); p.Box(-1.1, 1.1, 0.5, 1.2, top, pale, -0.6, 0.6, 0.36, e * x); p.Box(-0.72, 0.72, 0.44, top, top + 0.35, pale, -0.3, 0.3, 0.2, e * x);
                for (int k = 0; k < 6; k++) foreach (int f in new[] { -1, 1 }) p.Rod(e * x, f * 0.3, top - 0.9 - k * 1.25, e * (half - 0.1), f * (reach * 0.93 - k * 4), 0.6, 0.07, 0.07, wire, 4);
                if (!gem) continue; p.Rod(e * x, 0, top + 0.35, e * x, 0, top + 1.5, 0.12, 1.15, deep, 6); p.Rod(e * x, 0, top + 1.5, e * x, 0, top + 2.15, 1.15, 0.7, blue, 6, true);
            }
        }
        /// <summary>The old German hospital of 1897 by the sea: white, two floors of shaded verandas with round arches, and two square water towers, each under an eight-sided dome with a star.</summary>
        static void OceanRoad(Func<string, double, ModelMaker> on, double w, double d)
        {
            const uint wall = 0xF3EEE2E0, trim = 0xFBF8F0E0, shade = 0x4A4038FF, dome = 0xB9C2BEC0; var p = on("paint", 0); double f = w - 2.4, side = 1.9, tower = d * 0.52; on("concrete", 0.3).Box(-w, w + 0.3, d + 0.3, 0, 0.4, Stone);
            p.Box(-w + 0.3, f, d - 0.2, 0.4, 8.4, wall); foreach (double z in new[] { 4.0, 8.0 }) { p.Box(f, w, d - 0.2, z, z + 0.4, trim); p.Box(w - 0.12, w, d - 0.2, z + 0.4, z + 1.0, trim); }
            int n = Math.Max(6, (int)(d / 1.25)); double bay = (d - 0.2) * 2 / n; for (int i = 0; i <= n; i++) p.Slab(w - 0.2, -d + 0.2 + i * bay, 0.19, 0.2, 0.4, 8, trim);
            for (int i = 0; i < n; i++)
            {
                double x = -d + 0.2 + (i + 0.5) * bay; foreach (double z in new[] { 0.4, 4.4 }) { Arch(p, x, f + 0.03, z + 0.1, z + 3.0, bay * 0.3, shade); for (int k = 0; k < 6; k++) { double a = k * Math.PI / 6, b = (k + 1) * Math.PI / 6, r = bay / 2 - 0.2, h = z + 3.6 - r - 0.05; Facet(p, new[] { x + Math.Cos(a) * r, w - 0.02, h + Math.Sin(a) * r }, new[] { x + Math.Cos(b) * r, w - 0.02, h + Math.Sin(b) * r }, new[] { x + Math.Cos(b) * r, w - 0.02, z + 3.62 }, new[] { x + Math.Cos(a) * r, w - 0.02, z + 3.62 }, trim); } }
                p.Slab(w - 0.1, x, 0.12, bay * 0.22, 9.0, 9.45, trim); // the notched edge of the flat roof
            }
            foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 4; i++) foreach (double z in new[] { 1.2, 5.2 }) Lancet(p, true, e * (d - 0.17), -w + 1.8 + i * (f + w - 2.6) / 3, z, z + 2.2, 0.5, Pane); p.Box(-w + 0.3, w, 0.12, 8.4, 9.0, trim, x: e * (d - 0.1)); }
            for (int i = 0; i < n; i++) foreach (double z in new[] { 1.2, 5.2 }) Lancet(p, false, -w + 0.27, -d + 0.2 + (i + 0.5) * bay, z, z + 2.2, 0.45, Pane); on("concrete", 0.3).Box(-w + 0.4, w - 0.2, d - 0.3, 8.4, 8.5, Grey);
            foreach (int e in new[] { -1, 1 })
            {
                double x = e * tower, y = f - 0.4; p.Slab(y, x, side, side, 0.4, 13.6, wall); foreach (double z in new[] { 9.2, 13.4 }) p.Slab(y, x, side + 0.16, side + 0.16, z, z + 0.3, trim); for (int k = 0; k < 4; k++) { double a = k * Math.PI / 2; if (k % 2 == 0) Lancet(p, false, y + (k == 0 ? 1 : -1) * (side + 0.03), x, 10.2, 12.9, 0.62, shade); else Lancet(p, true, x + (k == 1 ? 1 : -1) * (side + 0.03), y, 10.2, 12.9, 0.62, shade); }
                p.Rod(x, y, 13.7, x, y, 14.9, side * 0.98, side * 0.98, wall, 8); double r = side * 1.06, last = 14.9; for (int k = 1; k <= 5; k++) { double a = k * Math.PI / 10, now = 14.9 + Math.Sin(a) * 2.3, next = side * 1.06 * Math.Cos(a); p.Rod(x, y, last, x, y, now, r, Math.Max(0.05, next), dome, 8); r = next; last = now; }
                p.Rod(x, y, 17.1, x, y, 18.3, 0.05, 0.05, Gold, 5); for (int k = 0; k < 5; k++) { double a = k * 2 * Math.PI / 5, b = a + 4 * Math.PI / 5; p.Bar(y, x + Math.Sin(a) * 0.42, 18.6 + Math.Cos(a) * 0.42, y, x + Math.Sin(b) * 0.42, 18.6 + Math.Cos(b) * 0.42, 0.06, Gold); }
            }
        }
        /// <summary>The Aga Khan Hospital at the foot of the bridge: a tall pale block with bands of dark glass and a lower wing in front. A guess at its details.</summary>
        static void AgaKhan(Func<string, double, ModelMaker> on, double w, double d)
        {
            const uint sand = 0xE9DFC9E0, white = 0xF6F3EAE0, green = 0x2B6B4FE0; const double top = 25.6; double f = w - 3, back = -w + 0.3; var p = on("paint", 0); on("concrete", 0.3).Box(-w, w + 0.2, d + 0.2, 0, 0.3, Stone); p.Box(back, f, d - 0.4, 0.3, top - 0.9, sand); p.Box(back - 0.15, f + 0.35, d - 0.2, top - 0.9, top, white);
            for (int i = 0; i < 7; i++)
            {
                double z = 1.2 + i * 3.38; p.Box(f, f + 0.04, d - 1, z, z + 1.75, Pane); p.Box(back - 0.04, back, d - 1, z, z + 1.75, Pane); p.Box(f, f + 0.42, d - 0.7, z + 1.9, z + 2.05, white); foreach (int e in new[] { -1, 1 }) p.Box(back + 1, f - 1, 0.02, z, z + 1.75, Pane, x: e * (d - 0.38));
                int n = (int)(d / 0.95); for (int k = 0; k <= n; k++) p.Slab(f + 0.06, -d + 1 + k * (2 * d - 2) / n, 0.06, 0.1, z, z + 1.75, white);
            }
            p.Box(f - 0.2, w - 0.6, 1.9, 0.3, top + 1.6, green, x: d * 0.55); p.Box(w - 0.6, w - 0.56, 1.2, 4.8, top + 0.6, Pane, x: d * 0.55);
            p.Box(f, w, d - 0.3, 0.3, 4.4, sand); p.Box(w, w + 0.06, d - 1, 0.9, 3.5, Pane); for (int i = 0; i < 9; i++) p.Slab(w + 0.05, -d + 1 + i * (d - 1) / 4, 0.09, 0.16, 0.3, 4.4, sand); p.Box(w - 0.1, w + 2.2, 3, 3.6, 4.0, green, x: -d * 0.3); foreach (int e in new[] { -1, 1 }) p.Slab(w + 1.9, -d * 0.3 + e * 2.6, 0.16, 0.16, 0, 3.6, 0xF6F6F2E0);
        }
        /// <summary>A roof of palm leaves: four steep sides up to a short ridge.</summary>
        static void Makuti(Func<string, double, ModelMaker> on, double x, double y, double hx, double hy, double z0, double z1)
        {
            const uint straw = 0xE6CFA4FF, dark = 0x7E6848FF; var t = on("bark", 0.5); var p = on("paint", 0); double r = Math.Max(0, hx - hy) + 0.25;
            Facet(t, new[] { x - hx, y + hy, z0 }, new[] { x + hx, y + hy, z0 }, new[] { x + r, y, z1 }, new[] { x - r, y, z1 }, straw); Facet(t, new[] { x + hx, y - hy, z0 }, new[] { x - hx, y - hy, z0 }, new[] { x - r, y, z1 }, new[] { x + r, y, z1 }, straw);
            foreach (int e in new[] { -1, 1 }) Facet(t, new[] { x + e * hx, y + e * hy, z0 }, new[] { x + e * hx, y - e * hy, z0 }, new[] { x + e * r, y, z1 }, new[] { x + e * r, y, z1 }, straw);
            p.Box(y - hy + 0.05, y + hy - 0.05, hx - 0.05, z0 - 0.22, z0 + 0.02, dark, x: x); p.Bar(y, x - r, z1, y, x + r, z1, 0.14, dark);
        }
        /// <summary>The hotel at the tip of the peninsula: long white wings of three floors with balconies, under high roofs of palm leaves.</summary>
        static void SeaCliff(Func<string, double, ModelMaker> on, double w, double d)
        {
            const uint white = 0xF4EEDFE0, wood = 0x6A4A30E0; var p = on("paint", 0); on("concrete", 0.3).Box(-w, w + 0.3, d + 0.3, 0, 0.3, Stone); double f = w - 3.4, mid = d * 0.26, wing = (d - mid) / 2;
            foreach (int e in new[] { -1, 1 })
            {
                double x = e * (mid + wing); p.Box(-w + 0.4, f, wing, 0.3, 10.2, white, x: x); Makuti(on, x, (f - w) / 2, wing + 0.8, (f + w) / 2 + 0.8, 10.2, 14.6); int n = Math.Max(3, (int)(wing / 1.6)); double bay = 2 * wing / n;
                for (int i = 0; i < n; i++) for (int k = 0; k < 3; k++) { double at = x - wing + (i + 0.5) * bay, z = 0.5 + k * 3.25; p.Slab(f + 0.02, at, 0.04, bay * 0.34, z, z + 2.3, Pane); p.Slab(-w + 0.38, at, 0.04, bay * 0.3, z + 0.7, z + 2.2, Pane); if (k == 0) continue; p.Slab(f + 0.6, at, 0.6, bay * 0.44, z - 0.2, z, white); p.Slab(f + 1.17, at, 0.03, bay * 0.44, z + 0.75, z + 0.85, wood); for (int q = -2; q <= 2; q++) p.Slab(f + 1.17, at + q * bay * 0.21, 0.025, 0.03, z, z + 0.8, wood); }
                for (int k = 0; k < 3; k++) for (int i = 0; i < 3; i++) p.Slab(-w + 3 + i * (f + w - 5) / 2, e * (d + 0.01), 0.7, 0.03, 1.2 + k * 3.25, 2.8 + k * 3.25, Pane);
            }
            p.Box(-w + 0.4, w - 1.6, mid, 0.3, 11.6, white); Makuti(on, 0, (w - 2) / 2 - w / 2, mid + 1, w - 0.4, 11.6, 18.4); Arch(p, 0, w - 1.57, 5.6, 10.6, mid * 0.5, Pane); foreach (int e in new[] { -1, 1 }) p.Slab(w - 1.57, e * mid * 0.74, 0.03, 0.5, 6, 9.6, Pane);
            p.Box(w - 1.7, w, mid + 1, 4.1, 5.2, white); foreach (int e in new[] { -1, 1 }) foreach (double x in new[] { 0.45, 1.0 }) p.Slab(w - 0.35, e * mid * x, 0.24, 0.24, 0.3, 4.1, white); p.Slab(w - 1.57, 0, 0.03, mid * 0.6, 0.4, 3.6, Pane);
        }
        /// <summary>The Slipway on Msasani Bay: an old boatyard made into shops, white walls with round arches and a notched top, and a hotel of five floors behind.</summary>
        static void Slipway(Func<string, double, ModelMaker> on, double w, double d)
        {
            const uint white = 0xF6F1E6E0, wood = 0x5A3A24E0, blue = 0x2C7C92E0; var p = on("paint", 0); on("concrete", 0.3).Box(-w, w + 0.3, d + 0.3, 0, 0.25, Stone); double f = w - 0.6; Block(on, "flats_white", -d * 0.62, d * 0.62, -w + 0.3, -w * 0.05, 0.25, 17, 0xFFFFFFFF); p.Box(-w + 0.2, -w * 0.05 + 0.1, d * 0.62 + 0.1, 17, 17.9, white);
            p.Box(-w + 0.3, f, d - 0.2, 0.25, 7.2, white); int n = Math.Max(5, (int)(d / 1.6)); double bay = (d - 0.2) * 2 / n; for (int i = 0; i < n; i++) { double x = -d + 0.2 + (i + 0.5) * bay; Arch(p, x, f + 0.03, 0.3, 3.7, bay * 0.33, i % 3 == 1 ? wood : Pane); if (Math.Abs(x) > d * 0.56) { Arch(p, x, f + 0.03, 4.5, 6.5, bay * 0.2, Pane); p.Slab(f + 0.04, x, 0.05, bay * 0.24, 4.35, 4.5, blue); } p.Slab(f - 0.1, x - bay * 0.25, 0.14, bay * 0.13, 7.2, 7.75, white); p.Slab(f - 0.1, x + bay * 0.25, 0.14, bay * 0.13, 7.2, 7.75, white); if (i % 2 == 0) p.Sheet(f, f + 1.3, x - bay * 0.45, 3.9, x + bay * 0.45, 3.9, 0.06, blue); }
            p.Box(f - 0.1, w, d * 0.5, 4.3, 9.6, white); foreach (int e in new[] { -1, 1 }) { p.Slab(w - 0.35, e * d * 0.5, 0.42, 0.42, 0.25, 10.2, white); for (int i = 0; i < 4; i++) Arch2(p, e * (d - 0.17), -w + 2.2 + i * (f + w - 3.4) / 3, 0.4, 3.5, 0.8, Pane); }
        }
        static void Arch2(ModelMaker p, double wall, double y, double z0, double z1, double half, uint col) => Lancet(p, true, wall, y, z0, z1, half, col);
        /// <summary>Coco Beach: open huts under palm leaves with tables and benches, coolers, and the name on a board over the way down to the sand.</summary>
        static void CocoBeach(Func<string, double, ModelMaker> on, double w, double d)
        {
            const uint wood = 0x7A5636E0; var p = on("paint", 0); foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 2; i++)
            {
                double x = e * (d * (0.42 + 0.4 * i)), y = -w * 0.25, h = d * 0.17; foreach (int a in new[] { -1, 1 }) foreach (int b in new[] { -1, 1 }) p.Rod(x + a * h * 0.85, y + b * w * 0.5, 0, x + a * h * 0.85, y + b * w * 0.5, 2.5, 0.09, 0.08, wood, 6); Makuti(on, x, y, h + 0.3, w * 0.66, 2.45, 4.4);
                p.Slab(y, x, 1.1, 0.42, 0.7, 0.78, wood); foreach (int a in new[] { -1, 1 }) { p.Slab(y, x + a * 0.75, 1.1, 0.16, 0.38, 0.45, wood); p.Slab(y + a * 0.9, x, 0.06, 0.3, 0, 0.7, wood); p.Slab(y + a * 0.9, x + 0.75, 0.05, 0.1, 0, 0.38, wood); p.Slab(y + a * 0.9, x - 0.75, 0.05, 0.1, 0, 0.38, wood); }
                uint box = i == 0 ? 0xC8262CE0u : 0x2467B0E0u; p.Slab(y - 1.9, x, 0.35, 0.6, 0, 0.8, box); p.Slab(y - 1.9, x, 0.37, 0.62, 0.8, 0.88, 0xF2F0EAE0);
            }
            foreach (int e in new[] { -1, 1 }) p.Rod(e * d * 0.27, w - 0.3, 0, e * d * 0.27, w - 0.3, 4.6, 0.13, 0.11, wood, 7); p.Box(w - 0.4, w, d * 0.3, 3.3, 4.6, 0x1E7FA0E0); p.Box(w - 0.42, w + 0.02, d * 0.3 + 0.05, 4.6, 4.72, 0xF2C230E0);
        }
        static void Toll(Func<string, double, ModelMaker> on, double d, Func<double, double, double> gap)
        {
            var p = on("paint", 0); for (double x = -d; x <= d + 0.1; x += 1.5) { if (gap(0, x) < 0.75 || Math.Abs(x) < d - 1 && gap(0, x) > 3 && (int)(x / 1.5) % 3 != 0) continue; p.Slab(0, x, 0.6, 0.45, 0, 6, 0xF2DC9AE0); p.Slab(0, x, 0.7, 0.55, 0, 0.8, 0x1D1D20E0); }
            const uint red = 0x8E1F22C0; p.Box(-1.5, 1.5, d + 1, 6, 6.5, 0xF2DC9AE0); p.Box(-1.6, 1.6, d + 1.1, 7.2, 9.2, red); p.Box(-2.4, 2.4, d + 1.4, 9.2, 9.5, 0xF4F2EAE0); int n = Math.Max(3, (int)(d / 4)); for (int i = 0; i < n; i++) { double a = 2 * (d + 1) / n, x = -d - 1 + (i + 0.5) * a; for (int k = 0; k < 8; k++) { double u = Math.PI * k / 8, v = Math.PI * (k + 1) / 8; p.Bar(0, x + Math.Cos(u) * a / 2, 9.4 + Math.Sin(u) * 1.9, 0, x + Math.Cos(v) * a / 2, 9.4 + Math.Sin(v) * 1.9, 0.22, red); } }
            p.Box(-1.45, 1.45, d, 6.5, 7.2, 0x1D5FA8C0);
        }
        /// <summary>A tall crane on the quay, with its arm out over the water.</summary>
        static void Crane(Func<string, double, ModelMaker> on)
        {
            var p = on("paint", 0); const uint c = 0x2D62A8D0, r = 0xD8482ED0; foreach (int e in new[] { -1, 1 }) { foreach (double y in new[] { -5.0, 5.0 }) p.Slab(y, e * 5, 0.45, 0.45, 0, 26, c); p.Box(-5, 5, 0.35, 9, 9.9, c, x: e * 5); p.Bar(-5, e * 5, 9.5, 5, e * 5, 25.5, 0.25, c); p.Box(-14, 30, 0.4, 25.5, 26.8, r, x: e * 1.6); p.Bar(0, e * 1.6, 41, 22, e * 1.6, 27, 0.14, r); p.Bar(0, e * 1.6, 41, -12, e * 1.6, 27, 0.14, r); p.Bar(5, e * 5, 26, 0, e * 1.6, 41, 0.35, c); p.Bar(-5, e * 5, 26, 0, e * 1.6, 41, 0.35, c); }
            foreach (double y in new[] { -5.0, 5.0 }) p.Box(y - 0.4, y + 0.4, 5, 24.6, 25.8, c); for (int i = 0; i < 9; i++) p.Slab(-13 + i * 5.2, 0, 0.12, 1.6, 25.9, 26.3, r); p.Box(-12, -6, 2.4, 26.8, 30, 0xE8E6DED0); p.Box(8, 10.5, 1.2, 23, 25.4, 0xE8E6DED0);
        }

        /// <summary>The old Central Line station: a long cream house of two floors with an arcade below, a tiled roof and a taller middle. A guess at its shape, not a copy.</summary>
        static void OldStation(Func<string, double, ModelMaker> on, double w, double d)
        {
            const uint wall = 0xEFE2C4E0, trim = 0xF6F1E4E0, shade = 0x3A2E26FF, wood = 0x5B3A24FF; var p = on("paint", 0); double f = w - 2.2, mid = d * 0.24;
            on("concrete", 0.3).Box(-w, w + 0.4, d + 0.4, 0, 0.35, Stone); p.Box(-w + 0.4, f, d - 0.3, 0.35, 7.4, wall); p.Box(f, w, d - 0.3, 3.9, 4.25, trim); p.Box(w - 0.14, w, d - 0.3, 4.25, 5.0, trim);
            int n = Math.Max(4, (int)(d / 1.7)); double bay = (d - 0.3) * 2 / n; for (int i = 0; i <= n; i++) p.Slab(w - 0.22, -d + 0.3 + i * bay, 0.2, 0.24, 0.35, 3.9, trim);
            for (int i = 0; i < n; i++) { double x = -d + 0.3 + (i + 0.5) * bay; Arch(p, x, f + 0.03, 0.4, 3.2, bay * 0.27, i % 3 == 1 ? wood : shade); p.Slab(f + 0.03, x, 0.05, bay * 0.3, 4.9, 6.7, trim); p.Slab(f + 0.06, x, 0.05, bay * 0.23, 5.0, 6.6, Pane); }
            foreach (int e in new[] { -1, 1 }) for (int i = 0; i < 4; i++) foreach (double z in new[] { 1.5, 4.9 }) { double y = -w + 1.6 + i * (f + w - 2.4) / 3; p.Slab(y, e * (d - 0.29), 0.55, 0.04, z, z + 1.8, trim); p.Slab(y, e * (d - 0.26), 0.43, 0.04, z + 0.1, z + 1.7, Pane); }
            var t = on("tiles", 0.25); p.Box(-w + 0.1, f + 0.5, d + 0.1, 7.4, 7.6, trim);
            // the roof slopes to the front and the back
            Facet(t, new[] { -d - 0.4, f + 0.9, 7.55 }, new[] { d + 0.4, f + 0.9, 7.55 }, new[] { d - 1.8, (f - w) / 2, 10.2 }, new[] { -d + 1.8, (f - w) / 2, 10.2 }, Clay); Facet(t, new[] { d + 0.4, -w - 0.2, 7.55 }, new[] { -d - 0.4, -w - 0.2, 7.55 }, new[] { -d + 1.8, (f - w) / 2, 10.2 }, new[] { d - 1.8, (f - w) / 2, 10.2 }, Clay);
            foreach (int e in new[] { -1, 1 }) Facet(t, new[] { e * (d + 0.4), e > 0 ? f + 0.9 : -w - 0.2, 7.55 }, new[] { e * (d + 0.4), e > 0 ? -w - 0.2 : f + 0.9, 7.55 }, new[] { e * (d - 1.8), (f - w) / 2, 10.2 }, new[] { e * (d - 1.8), (f - w) / 2, 10.2 }, Clay);
            p.Box(f - 1.6, f + 0.35, mid, 0.35, 9.6, wall); p.Box(f - 1.7, f + 0.5, mid + 0.15, 9.6, 9.95, trim); p.Rod(0, f + 0.36, 8.5, 0, f + 0.42, 8.5, 0.72, 0.72, trim, 20, true); p.Bar(f + 0.45, 0, 8.5, f + 0.45, 0, 9.05, 0.04, Dark); p.Bar(f + 0.45, 0, 8.5, f + 0.45, 0.32, 8.35, 0.04, Dark);
        }

        // ---- building sites: the new bridge at Jangwani, the road works at Kimara ----
        static void Site(Func<string, double, ModelMaker> on, string kind, double w, double d)
        {
            const uint yellow = 0xF0AE1CE0, black = 0x23221FFF, raw = 0xBDB7ABFF, rust = 0x7A4A32FF, orange = 0xE8622AE0, earth = 0xFFF0E0FF; var p = on("paint", 0);
            void Heap(double y, double x, double r, double h) => on("soil", 0.25).Rod(x, y, -0.1, x, y, h, r, r * 0.16, earth, 11, true);
            switch (kind)
            {
                case "pier": { var c = on("concrete", 0.3); foreach (int e in new[] { -1, 1 }) c.Rod(e * 2.7, 0, -0.5, e * 2.7, 0, 6.2, 0.75, 0.75, raw, 14); c.Box(-1.1, 1.1, d, 6.1, 7.5, raw); c.Box(-1.8, 1.8, 4.2, -0.4, 0.5, raw); for (int i = -4; i <= 4; i++) foreach (int e in new[] { -1, 1 }) p.Bar(e * 0.7, i * 1.05, 7.4, e * 0.7, i * 1.05, 8.6, 0.05, rust); break; }
                case "deck": { var c = on("concrete", 0.3); c.Box(-0.4, w, d * 0.55, 7.5, 8.6, raw); c.Box(-0.4, w, d, 8.6, 9.0, raw); for (int i = -5; i <= 5; i++) p.Bar(w, i * d / 5.6, 8.8, w + 1.3, i * d / 5.6, 8.8, 0.05, rust); foreach (int e in new[] { -1, 1 }) { for (double y = 0; y <= w; y += 2.4) p.Slab(y, e * (d - 0.15), 0.05, 0.05, 9, 10.1, orange); p.Box(0, w, 0.04, 10.0, 10.1, orange, x: e * (d - 0.15)); } break; }
                case "crane":
                {
                    foreach (int a in new[] { -1, 1 }) foreach (int e in new[] { -1, 1 }) p.Slab(a * 0.7, e * 0.7, 0.1, 0.1, 0, 25, yellow); for (int i = 0; i < 12; i++) foreach (int e in new[] { -1, 1 }) { double z = i * 2.05; p.Bar(-0.7, e * 0.7, z, 0.7, e * 0.7, z + 2.05, 0.06, yellow); p.Bar(e * 0.7, 0.7, z, e * 0.7, -0.7, z + 2.05, 0.06, yellow); }
                    on("concrete", 0.3).Box(-1.6, 1.6, 1.6, -0.3, 0.7, raw); p.Box(-1, 1.1, 0.9, 24.6, 26.6, yellow); p.Box(0.2, 1.2, 0.95, 24.9, 26.3, Pane); p.Slab(0, 0, 0.12, 0.12, 26.6, 30, yellow); foreach (int e in new[] { -1, 1 }) p.Box(-8, 21, 0.09, 26.6, 26.8, yellow, x: e * 0.55); p.Box(-8, 21, 0.08, 27.7, 27.85, yellow);
                    for (int i = 0; i < 14; i++) foreach (int e in new[] { -1, 1 }) p.Bar(-8 + i * 2.07, e * 0.55, 26.7, -7 + i * 2.07, 0, 27.8, 0.05, yellow); p.Bar(0, 0, 30, 16, 0, 27.8, 0.05, black); p.Bar(0, 0, 30, -7.5, 0, 27.8, 0.05, black); p.Box(-8, -5.8, 0.8, 24.6, 26.6, raw); p.Bar(13, 0, 26.6, 13, 0, 13, 0.03, black); p.Slab(13, 0, 0.25, 0.25, 12.4, 13, yellow); break;
                }
                case "digger":
                    foreach (int e in new[] { -1, 1 }) p.Box(-1.7, 1.7, 0.32, 0.05, 0.85, black, x: e * 1.05); p.Box(-1.8, 1.3, 1.25, 0.95, 2.0, yellow); p.Box(-1.8, -0.5, 1.2, 2.0, 2.5, yellow); p.Box(0, 1.35, 0.5, 2.0, 3.25, Pane, x: 0.65); p.Box(-0.05, 1.4, 0.55, 3.25, 3.4, yellow, x: 0.65);
                    p.Bar(1.1, -0.35, 1.8, 3.4, -0.35, 4.3, 0.24, yellow); p.Bar(3.4, -0.35, 4.3, 4.9, -0.35, 1.9, 0.18, yellow); p.Box(4.3, 5.2, 0.6, 0.9, 1.9, black, x: -0.35); Heap(6.4, -0.3, 1.5, 0.9); break;
                case "roller": p.Rod(-1, 1.5, 0.75, 1, 1.5, 0.75, 0.75, 0.75, 0x6E6E6AFF, 18, true); p.Box(-1.9, 0.6, 0.95, 0.6, 1.6, yellow); foreach (int e in new[] { -1, 1 }) { p.Rod(e * 0.75, -1.2, 0.65, e * 1.1, -1.2, 0.65, 0.65, 0.65, black, 14, true); p.Box(0.5, 1.7, 0.06, 0.7, 0.95, yellow, x: e * 1.06); p.Slab(-0.9, e * 0.8, 0.05, 0.05, 1.6, 2.9, black); p.Slab(0.4, e * 0.8, 0.05, 0.05, 1.6, 2.9, black); } p.Box(-1.1, 0.6, 1, 2.9, 3.0, yellow); break;
                case "heap": Heap(-0.8, -0.3, 2.3, 1.6); Heap(1.6, 0.6, 1.7, 1.1); Heap(2.8, -0.7, 1.2, 0.7); break;
                case "pipes": { var c = on("concrete", 0.3); for (int i = 0; i < 3; i++) c.Rod(-1.1 + i * 1.1, -1.8, 0.5, -1.1 + i * 1.1, 1.8, 0.5, 0.5, 0.5, raw, 14, true); for (int i = 0; i < 2; i++) c.Rod(-0.55 + i * 1.1, -1.8, 1.4, -0.55 + i * 1.1, 1.8, 1.4, 0.5, 0.5, raw, 14, true); foreach (int e in new[] { -1, 1 }) for (int k = 0; k < 2; k++) { p.Rod(e * 1.5, 2.6 + k, 0, e * 1.5, 2.6 + k, 0.75, 0.22, 0.04, orange, 9); } break; }
                default: p.Box(-2.8, 2.8, 1.2, 0.2, 2.7, 0x2F6FA8E0); p.Box(-2.85, 2.85, 1.25, 2.7, 2.82, trimmed); p.Box(1.0, 1.9, 1.22, 0.3, 2.2, 0xE8E4DAE0); p.Box(-2.0, -0.6, 1.22, 1.2, 2.1, Pane); break;
            }
        }
        const uint trimmed = 0xDAD6CCE0;

        // ---- petrol stations ----
        static void Fuel(Func<string, double, ModelMaker> on, string kind, double w, double d)
        {
            uint band = 0x2F7D4CE0, line = 0xF2C230E0; switch (kind) { case "total": band = 0xD8262CE0; line = 0x2B4EA0E0; break; case "puma": band = 0xC4161CE0; line = 0x1E7A46E0; break; case "engen": band = 0x1C3F94E0; line = 0xD8262CE0; break; case "gbp": band = 0x1F7A3AE0; line = 0xF2C230E0; break; case "lake": band = 0x1B62B0E0; line = 0xF07A22E0; break; case "camel": band = 0xE8A81EE0; line = 0x1D1D20E0; break; case "oilcom": band = 0xE86A1EE0; line = 0x1F4E9AE0; break; case "meru": band = 0x1F6A40E0; line = 0xE84A22E0; break; }
            var p = on("paint", 0); var m = on("concrete", 0.3); double back = -w + 3.2, s = d - 0.6; m.Box(-w, w, d, 0, 0.08, 0xC9C5BCFF); m.Box(-w + 0.2, back, d * 0.72, 0, 3.4, White); p.Box(back, back + 0.03, d * 0.62, 0.35, 2.5, Pane); p.Box(-w + 0.1, back + 0.15, d * 0.74, 2.7, 3.55, band); for (int i = 0; i < 6; i++) p.Box(back, back + 0.06, 0.04, 0.2, 2.6, White, x: -d * 0.62 + i * d * 0.248);
            p.Box(back + 0.8, w, s, 4.0, 5.0, band); p.Box(back + 0.76, w + 0.04, s + 0.04, 4.05, 4.2, line); p.Box(back + 0.85, w - 0.05, s - 0.05, 3.96, 4.0, 0xF6F6F2E0); foreach (int e in new[] { -1, 1 }) foreach (double y in new[] { back + 2.0, w - 1.0 }) p.Slab(y, e * d * 0.52, 0.2, 0.2, 0, 4, White);
            foreach (int e in new[] { -1, 1 }) { double y = (back + 1 + w) / 2; m.Slab(y, e * d * 0.52, 2.2, 0.55, 0.08, 0.28, Stone); foreach (int f in new[] { -1, 1 }) { p.Slab(y + f * 1.1, e * d * 0.52, 0.42, 0.28, 0.28, 1.75, band); p.Slab(y + f * 1.1, e * d * 0.52, 0.3, 0.3, 1.0, 1.55, Dark); p.Slab(y + f * 1.1, e * d * 0.52, 0.43, 0.29, 1.75, 1.85, line); } }
            p.Slab(w - 0.4, d - 0.15, 0.18, 0.75, 0, 6.4, White); p.Slab(w - 0.4, d - 0.15, 0.22, 0.79, 4.6, 6.5, band); for (int i = 0; i < 3; i++) p.Slab(w - 0.4, d - 0.15, 0.21, 0.6, 1.7 + i * 0.9, 2.3 + i * 0.9, Dark);
        }

        // ---- where people pray, all over town ----
        /// <summary>A mosque: white and green, a dome, and a thin tower at the corner by the road (cx, cy are -1 or 1).</summary>
        public static void Mosque(ModelMaker m, ModelMaker p, Building b, int cx, int cy, int seed)
        {
            uint dome = seed % 3 == 0 ? 0xD9A02C50u : seed % 3 == 1 ? 0x2F8A5AA0u : 0xEEF0EAC0u, trim = seed % 2 == 0 ? 0x2F8A5AFFu : 0x3C8FA0FFu; double w = b.W, d = b.D, h = b.H, r = Math.Min(4.5, Math.Min(w, d) * 0.55); foreach (int e in new[] { -1, 1 }) { m.Box(-w - 0.15, w + 0.15, 0.15, h - 0.2, h + 0.7, White, x: e * d); m.Slab(e * w, 0, 0.15, d, h - 0.2, h + 0.7, White); p.Box(-w - 0.17, w + 0.17, 0.17, h + 0.1, h + 0.3, trim, x: e * d); p.Slab(e * w, 0, 0.17, d + 0.01, h + 0.1, h + 0.3, trim); }
            for (double y = -w; y <= w; y += Math.Max(1.2, w / 4)) foreach (int e in new[] { -1, 1 }) m.Box(y - 0.25, y + 0.25, 0.14, h + 0.7, h + 1.2, White, y - 0.02, y + 0.02, 0.05, e * d);
            m.Rod(0, 0, h, 0, 0, h + r * 0.4, r, r, White, 16); p.Ball(0, 0, h + r * 0.4, r, r, r * 1.05, dome, 16, 9); p.Rod(0, 0, h + r * 1.4, 0, 0, h + r * 1.4 + 1.4, 0.07, 0.04, Gold, 6); p.Ball(0, 0, h + r * 1.4 + 1.5, 0.2, 0.06, 0.2, Gold, 8, 6);
            double x = cx * (d + 0.1), at = cy * (w + 0.1), top = h + Math.Max(9, r * 2.6); m.Slab(at, x, 0.9, 0.9, 0, h + 1.5, White); m.Rod(x, at, h + 1.5, x, at, top, 0.72, 0.62, White, 10); m.Rod(x, at, top - 3.2, x, at, top - 2.9, 1.15, 1.15, White, 10, true); p.Rod(x, at, top - 2.9, x, at, top - 2.75, 1.17, 1.17, trim, 10); m.Rod(x, at, top, x, at, top + 0.2, 0.85, 0.85, White, 10, true); p.Rod(x, at, top + 0.2, x, at, top + 2.8, 0.7, 0.05, dome, 10); p.Rod(x, at, top + 2.6, x, at, top + 3.6, 0.05, 0.03, Gold, 6);
        }
        /// <summary>The bell tower and the cross of a church; its walls and roof are drawn like other houses.</summary>
        public static void Church(ModelMaker m, ModelMaker p, ModelMaker t, Building b, int end, double rise, int seed)
        {   // end: which end looks at the road
            double w = Math.Max(b.W, b.D), d = Math.Min(b.W, b.D), h = b.H + rise + 2.5, side = Math.Min(d - 0.6, 1.1), at = end * (w - side + 0.15); uint roof = seed % 2 == 0 ? Clay : 0x8C3A30FF; m.Slab(at, 0, side, side, 0, h, White); m.Slab(at, 0, side + 0.15, side + 0.15, h, h + 0.25, Stone);
            t.Box(at - side - 0.2, at + side + 0.2, side + 0.2, h + 0.25, h + 3.4, roof, at - 0.03, at + 0.03, 0.03); p.Slab(at, 0, 0.06, 0.06, h + 3.2, h + 5, Gold); p.Slab(at, 0, 0.06, 0.5, h + 4.2, h + 4.35, Gold);
            foreach (int e in new[] { -1, 1 }) p.Slab(at, e * (side + 0.02), 0.4, 0.03, h - 2, h - 0.5, Dark); p.Slab(at + end * (0.02 + side), 0, 0.03, 0.4, h - 2, h - 0.5, Dark); p.Slab(at + end * (0.02 + side), 0, 0.03, 0.6, 0, 2.4, 0x4A2F1EFF);
            int n = Math.Max(1, (int)(2 * w / 3)); for (int i = 0; i < n; i++) foreach (int e in new[] { -1, 1 }) Lancet(p, true, e * (d + 0.03), -w + (i + 0.5) * 2 * w / n, 0.9, Math.Min(b.H - 0.4, 3.4), 0.42, Pane);
        }
    }
}
