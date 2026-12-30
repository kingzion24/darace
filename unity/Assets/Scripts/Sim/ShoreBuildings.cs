using System;

namespace Darace.Sim
{
    /// <summary>Kivukoni, the ferry to Kigamboni, the harbour quays and the bars on Coco Beach. Likenesses, not measured copies: the places and names are from the open map, the shapes are ours.
    /// In every model y is forward, towards the road (or for a boat towards its bow), and x is across.</summary>
    public static partial class Landmarks
    {
        const uint Wall = 0xF4F0E6E0, Sea = 0x1C6FA8D0, Yellow = 0xF2C230E0, Wood = 0x7A5636E0, Rail = 0xC8CCD009;

        /// <summary>Builds one of them. False when the name is not from here.</summary>
        static bool Shore(Func<string, double, ModelMaker> on, SpotData q, double w, double d)
        {
            double z = q.z / 10.0; uint own = (uint)q.c << 8 | 0xE0;
            switch (q.n)
            {
                case "landmark_ferry": Ferry(on, w, d); return true;
                case "harbour_ferry": FerryBoat(on, w, d); return true;
                case "landmark_fishmarket": FishMarket(on, w, d); return true;
                case "landmark_ikulu": StateHouse(on, w, d); return true;
                case "landmark_jnicc": Convention(on, w, d); return true;
                case "landmark_hyatt": Kilimanjaro(on, w, d); return true;
                case "landmark_harbourtower": HarbourTower(on, w); return true;
                case "harbour_shed": Shed(on, w, d, own); return true;
                case "harbour_ship": Ship(on, w, d); return true;
                case "harbour_boxes": Containers(on, w, d, q.x); return true;
                case "beach_bar": BeachBar(on, w, d, own, q.x); return true;
                case "big_hospital": case "big_hotel": case "big_office": case "big_flats": case "big_shops": Big(on, q.n.Substring(4), w, d, z, own); return true;
            }
            return false;
        }

        /// <summary>Railings round a deck: two bars and thin posts.</summary>
        static void Railing(ModelMaker p, double y0, double y1, double x, double z)
        { foreach (int e in new[] { -1, 1 }) { foreach (double h in new[] { 0.55, 1.05 }) p.Bar(y0, e * x, z + h, y1, e * x, z + h, 0.035, Rail); int n = Math.Max(2, (int)((y1 - y0) / 1.6)); for (int i = 0; i <= n; i++) p.Slab(y0 + (y1 - y0) * i / n, e * x, 0.03, 0.03, z, z + 1.05, Rail); } }

        /// <summary>The passenger hall of the ferry: a long open hall under a curved blue roof, with gates in front.</summary>
        static void Ferry(Func<string, double, ModelMaker> on, double w, double d)
        {
            var p = on("paint", 0); on("concrete", 0.3).Box(-w, w, d, 0, 0.3, Stone); double f = w - 0.6, b = -w + 0.6; var r = on("iron", 0.33); const int n = 10;
            for (int i = 0; i < n; i++) { double Y(int k) => b - 0.8 + (f - b + 1.6) * k / n; double Z(int k) => 5.2 + 2.6 * Math.Sin(Math.PI * k / n); Facet(r, new[] { -d, Y(i), Z(i) }, new[] { d, Y(i), Z(i) }, new[] { d, Y(i + 1), Z(i + 1) }, new[] { -d, Y(i + 1), Z(i + 1) }, 0x3C86BEFF); foreach (int e in new[] { -1, 1 }) Facet(p, new[] { e * d, Y(i), 5.0 }, new[] { e * d, Y(i + 1), 5.0 }, new[] { e * d, Y(i + 1), Z(i + 1) }, new[] { e * d, Y(i), Z(i) }, Wall); }
            int m = Math.Max(3, (int)(d / 2)); for (int i = 0; i <= m; i++) { double x = -d + 0.4 + i * (2 * d - 0.8) / m; p.Rod(x, f, 0.3, x, f, 5.4, 0.17, 0.15, Wall, 8); p.Rod(x, b, 0.3, x, b, 5.4, 0.17, 0.15, Wall, 8); if (i < m) { double c = x + (d - 0.4) / m; p.Slab(0, c, w * 0.42, 0.14, 0.72, 0.8, Wood); p.Slab(0, c, w * 0.36, 0.05, 0.3, 0.72, Dark); p.Slab(f - 0.5, c, 0.05, (d - 0.4) / m * 0.55, 0.3, 1.3, Rail); } }
            p.Box(b, b + 0.2, d - 0.3, 0.3, 1.3, Wall); p.Box(-1.6, 1.6, 1.5, 0.3, 3.3, Wall, x: -d + 2.2); p.Box(1.6, 1.64, 1.1, 1.2, 2.3, Pane, x: -d + 2.2); p.Box(-1.7, 1.75, 1.6, 3.3, 3.5, Yellow, x: -d + 2.2);
            p.Box(f + 0.05, f + 0.35, d * 0.86, 3.9, 5.5, Sea); p.Box(f + 0.03, f + 0.37, d * 0.86 + 0.06, 5.5, 5.65, Yellow);
        }
        /// <summary>The boat to Kigamboni: open at both ends, cars in the middle, people on the upper decks at the sides.</summary>
        static void FerryBoat(Func<string, double, ModelMaker> on, double w, double d)
        {
            var p = on("paint", 0); double e0 = w - 3.2; p.Box(-e0, e0, d, 0.1, 1.7, Sea, -e0 - 0.9, e0 + 0.9, d); p.Box(-e0 - 0.9, e0 + 0.9, d + 0.12, 1.7, 1.95, Wall); on("concrete", 0.3).Box(-e0 - 0.6, e0 + 0.6, d - 0.3, 1.95, 2.0, 0x5A6066FF);
            foreach (int e in new[] { -1, 1 })
            {
                Facet(p, new[] { -d * 0.62, e * (e0 + 0.8), 1.95 }, new[] { d * 0.62, e * (e0 + 0.8), 1.95 }, new[] { d * 0.62, e * (w + 0.4), 4.4 }, new[] { -d * 0.62, e * (w + 0.4), 4.4 }, 0x8A9096FF); foreach (int s in new[] { -1, 1 }) p.Bar(e * (e0 + 0.6), s * d * 0.64, 5.6, e * (w + 0.3), s * d * 0.64, 4.3, 0.06, Dark);
                double x = e * (d - 0.9); p.Box(-e0 + 1, e0 - 1, 0.8, 2, 4.6, Wall, x: x); int n = Math.Max(4, (int)(e0 / 1.1)); for (int i = 0; i < n; i++) p.Slab(-e0 + 2 + i * (2 * e0 - 4) / (n - 1), e * (d - 0.09), 0.36, 0.02, 3.1, 3.9, Pane);
                p.Box(-e0 + 0.6, e0 - 0.6, 1.25, 4.6, 4.8, Sea, x: e * (d - 1.1)); p.Box(-e0 + 0.6, e0 - 0.6, 1.3, 7.2, 7.4, Wall, x: e * (d - 1.1)); for (int i = 0; i <= 6; i++) p.Slab(-e0 + 1 + i * (e0 - 1) / 3, e * (d - 0.2), 0.07, 0.07, 4.8, 7.2, Wall);
                foreach (double h in new[] { 5.3, 5.85 }) p.Bar(-e0 + 0.6, e * (d + 0.1), h, e0 - 0.6, e * (d + 0.1), h, 0.04, Rail); for (int i = 0; i < 5; i++) p.Rod(e * (d + 0.12), -e0 + 3 + i * (e0 - 3) / 2, 5.4, e * (d + 0.2), -e0 + 3 + i * (e0 - 3) / 2, 5.4, 0.36, 0.36, 0xE8641EE0, 10, true, Wall);
                p.Rod(e * (d - 1), -e0 + 2.4, 7.4, e * (d - 1), -e0 + 2.2, 9.2, 0.42, 0.36, Yellow, 10, true, Dark);
            }
            p.Box(-1.7, 1.7, d - 0.3, 7.4, 7.65, Wall); p.Box(-1.4, 1.4, d * 0.42, 7.65, 9.7, Wall); p.Box(-1.43, 1.43, d * 0.42 + 0.03, 8.4, 9.3, Pane); p.Box(-1.7, 1.7, d * 0.46, 9.7, 9.9, Sea); p.Rod(0, 0, 9.9, 0, 0, 13, 0.07, 0.04, Wall, 6); p.Slab(0.35, 0, 0.35, 0.02, 12.1, 12.7, 0x1EB53AE0);
            uint[] cars = { 0xD9D6CEE0, 0x2F5F9EE0, 0xB3282DE0, 0x3A3D42E0 }; for (int i = 0; i < 4; i++) { double y = -e0 * 0.6 + i * e0 * 0.4; p.Box(y - 1.9, y + 1.9, 0.8, 2.3, 3.0, cars[i], x: i % 2 == 0 ? -1 : 1); p.Box(y - 1.2, y + 0.9, 0.72, 3.0, 3.6, Pane, y - 0.9, y + 0.5, 0.6, i % 2 == 0 ? -1 : 1); }
        }
        /// <summary>The Magogoni fish market: open halls side by side under low roofs, with white tables and crates.</summary>
        static void FishMarket(Func<string, double, ModelMaker> on, double w, double d)
        {
            var p = on("paint", 0); var r = on("iron", 0.33); on("concrete", 0.3).Box(-w, w, d, 0, 0.25, Stone); int n = Math.Max(2, (int)Math.Round(d / 4.5)); double bay = 2 * d / n; uint[] crate = { 0x2C7CB4E0, 0xD8482EE0, 0xF2C230E0 };
            for (int i = 0; i < n; i++)
            {
                double x = -d + (i + 0.5) * bay; Roof(r, -w + 0.2, w - 0.2, bay * 0.5 - 0.05, 3.9, 5.8, i % 2 == 0 ? 0x4A93A8FFu : 0xD8DCDCFFu); foreach (int e in new[] { -1, 1 }) p.Gable(e * (w - 0.5), bay * 0.46, 3.9, 5.7, Wall);
                foreach (int e in new[] { -1, 1 }) for (int k = 0; k <= 3; k++) p.Slab(-w + 0.6 + k * (2 * w - 1.2) / 3, x + e * bay * 0.46, 0.16, 0.16, 0.25, 3.95, Wall);
                for (int k = 0; k < 4; k++) { double y = -w + 1.8 + k * (2 * w - 3.6) / 3; p.Slab(y, x, 0.55, bay * 0.3, 0.95, 1.07, Wall); p.Slab(y, x, 0.4, bay * 0.22, 0.25, 0.95, 0x8FB4C0E0); p.Slab(y + 0.1, x - bay * 0.14, 0.3, 0.4, 1.07, 1.32, crate[(i + k) % 3]); p.Slab(y, x + bay * 0.12, 0.35, 0.5, 1.07, 1.14, 0xB9C4CC20); }
            }
            void Roof(ModelMaker m, double y0, double y1, double half, double z0, double z1, uint col) { for (int i = 0; i < n; i++) { double x = -d + (i + 0.5) * bay; uint c = i % 2 == 0 ? 0x4A93A8FFu : 0xD8DCDCFFu; if (c != col) continue; foreach (int e in new[] { -1, 1 }) m.Sheet(y0, y1, x + e * half, z0, x, z1, 0.1, c); } }
            p.Box(w + 0.05, w + 0.3, d * 0.55, 3.5, 5.2, 0x1E7FA0E0); foreach (int e in new[] { -1, 1 }) p.Slab(w + 0.17, e * d * 0.5, 0.1, 0.1, 0, 3.5, Wall);
        }
        /// <summary>The State House: white, two floors of round arches, a notched edge and a square tower with the flag. Seen from the street, over its garden wall.</summary>
        static void StateHouse(Func<string, double, ModelMaker> on, double w, double d)
        {
            const uint trim = 0xFBF8F0E0, shade = 0x4A4038FF; var p = on("paint", 0); double f = w - 2; on("concrete", 0.3).Box(-w, w, d, 0, 0.5, Stone); p.Box(-w + 0.4, f, d - 0.2, 0.5, 9.4, Wall); foreach (double z in new[] { 4.6, 9.0 }) p.Box(f, w, d - 0.2, z, z + 0.4, trim); int n = Math.Max(7, (int)(d / 1.4)); double bay = (2 * d - 0.4) / n;
            for (int i = 0; i <= n; i++) { p.Slab(w - 0.2, -d + 0.2 + i * bay, 0.18, 0.2, 0.5, 9, trim); if (i == n) break; double x = -d + 0.2 + (i + 0.5) * bay; foreach (double z in new[] { 0.5, 5.0 }) { Arch(p, x, f + 0.03, z, z + 3.2, bay * 0.3, shade); p.Slab(w - 0.12, x, 0.08, bay * 0.5, z + 3.5, z + 4.1, trim); } p.Slab(w - 0.2, x, 0.16, bay * 0.24, 9.4, 10.2, trim); Arch(p, x, -w + 0.4, 1.4, 3.6, 0.45, Pane); }
            foreach (int e in new[] { -1, 1 }) { for (int i = 0; i < 4; i++) foreach (double z in new[] { 1.3, 5.7 }) Lancet(p, true, e * (d - 0.17), -w + 1.8 + i * (f + w - 3) / 3, z, z + 2.4, 0.5, Pane); p.Slab(f - 1, e * (d - 1.6), 1.7, 1.6, 0.5, 12, Wall); p.Slab(f - 1, e * (d - 1.6), 1.85, 1.75, 11.6, 12, trim); Arch(p, e * (d - 1.6), f + 0.74, 9.8, 11.4, 0.6, shade); }
            p.Slab(f - 1.6, 0, 2.4, 2.4, 0.5, 15, Wall); p.Slab(f - 1.6, 0, 2.6, 2.6, 14.6, 15, trim); for (int k = -2; k <= 2; k++) foreach (int e in new[] { -1, 1 }) { p.Slab(f - 1.6 + e * 2.4, k * 1.1, 0.16, 0.3, 15, 15.7, trim); p.Slab(f - 1.6 + k * 1.1, e * 2.4, 0.3, 0.16, 15, 15.7, trim); } foreach (int e in new[] { -1, 1 }) Arch(p, e * 0.95, f + 0.84, 10.8, 13.8, 0.62, shade);
            p.Box(w - 0.4, w + 2.2, 3, 4.5, 5.0, trim); foreach (int e in new[] { -1, 1 }) p.Slab(w + 1.8, e * 2.6, 0.26, 0.26, 0, 4.5, trim); Flag(p, f - 1.6, 0, 15, 5);
        }
        /// <summary>The flag of Tanzania on a pole.</summary>
        static void Flag(ModelMaker p, double y, double x, double z, double tall)
        {
            p.Rod(x, y, z, x, y, z + tall, 0.07, 0.05, Rail, 6); double b = z + tall - 1.5, t = z + tall - 0.1, l = 2.2; const double g = 0.02; p.Box(y - g, y + g, l / 2, b, t, 0x1D1D20E0, x: x + l / 2 + 0.05);
            foreach (int e in new[] { -1, 1 }) { double s = y + e * (g + 0.01), x0 = x + 0.05, x1 = x0 + l; void Tri3(double ax, double az, double bx, double bz, double cx, double cz, uint c) { int o = p.V(ax, s, az, c); p.V(bx, s, bz, c); p.V(cx, s, cz, c); p.Mesh.Tri.Add(o); p.Mesh.Tri.Add(o + 1); p.Mesh.Tri.Add(o + 2); } Tri3(x0, b + 0.55, x0, t, x1 - 0.8, t, 0x1EB53AE0); Tri3(x0 + 0.8, b, x1, b, x1, t - 0.55, 0x00A3DDE0); Facet(p, new[] { x0, s, b + 0.42 }, new[] { x0, s, b + 0.55 }, new[] { x1 - 0.8, s, t }, new[] { x1 - 0.62, s, t }, 0xFCD116E0); Facet(p, new[] { x0 + 0.62, s, b }, new[] { x0 + 0.8, s, b }, new[] { x1, s, t - 0.55 }, new[] { x1, s, t - 0.42 }, 0xFCD116E0); }
        }
        /// <summary>The Julius Nyerere convention centre: a wide glass hall under a white roof that sweeps up to the front.</summary>
        static void Convention(Func<string, double, ModelMaker> on, double w, double d)
        {
            var p = on("paint", 0); double f = w - 3; on("concrete", 0.3).Box(-w, w, d, 0, 0.4, Stone); Block(on, "glass", -d + 1.4, d - 1.4, -w + 1, f, 0.4, 10.5, 0xCFE4E6FF); p.Box(-w + 0.6, -w * 0.1, d - 0.6, 0.4, 12, Wall); const int n = 12; double Y(int i) => -w + (2 * w + 0.6) * i / n; double Z(int i) => 11.8 + 4.2 * Math.Pow((double)i / n, 2) + 1.1 * Math.Sin(Math.PI * i / n);
            for (int i = 0; i < n; i++) foreach (double t in new[] { 0, 0.7 }) Facet(p, new[] { -d, Y(i), Z(i) - t }, new[] { d, Y(i), Z(i) - t }, new[] { d, Y(i + 1), Z(i + 1) - t }, new[] { -d, Y(i + 1), Z(i + 1) - t }, t > 0 ? 0xD9D6CEE0 : Wall); for (int i = 0; i < n; i++) foreach (int e in new[] { -1, 1 }) Facet(p, new[] { e * d, Y(i), Z(i) - 0.7 }, new[] { e * d, Y(i + 1), Z(i + 1) - 0.7 }, new[] { e * d, Y(i + 1), Z(i + 1) }, new[] { e * d, Y(i), Z(i) }, Wall); Facet(p, new[] { -d, Y(n), Z(n) - 0.7 }, new[] { d, Y(n), Z(n) - 0.7 }, new[] { d, Y(n), Z(n) }, new[] { -d, Y(n), Z(n) }, Wall);
            int m = Math.Max(4, (int)(d / 3)); for (int i = 0; i <= m; i++) p.Rod(-d + 1 + i * (2 * d - 2) / m, w - 0.8, 0.4, -d + 1 + i * (2 * d - 2) / m, w - 0.8, Z(n) - 1, 0.24, 0.2, Wall, 10); p.Box(f, w - 1.6, d * 0.3, 4, 4.4, 0x2F6E8AE0); foreach (int e in new[] { -1, 1 }) Flag(p, w + 0.6, e * d * 0.7, 0, 9);
        }
        /// <summary>The Hyatt Regency, the old Kilimanjaro hotel: a long white block of eight floors with deep bands, facing the harbour.</summary>
        static void Kilimanjaro(Func<string, double, ModelMaker> on, double w, double d)
        {
            const double top = 31; var p = on("paint", 0); double f = w - 2.6, b = -w + 0.6; on("concrete", 0.3).Box(-w, w, d, 0, 0.35, Stone); p.Box(b, f, d - 0.6, 5, top, 0x6E5F50E0); p.Box(b - 0.1, f + 0.1, d - 0.4, 0.35, 5, 0xCDB99AE0); p.Box(f + 0.1, f + 0.14, d - 1.4, 0.8, 4.3, Pane); int n = Math.Max(6, (int)(d / 1.6));
            for (int k = 0; k <= 8; k++) { double z = 5 + k * 3.2; p.Box(b - 0.5, f + 0.7, d - 0.3, z, z + 0.45, Wall); if (k == 8) break; p.Box(f, f + 0.03, d - 0.8, z + 0.5, z + 2.9, Pane); p.Box(b - 0.03, b, d - 0.8, z + 0.5, z + 2.9, Pane); p.Box(f + 0.62, f + 0.68, d - 0.4, z + 0.45, z + 1.3, 0xDCE6E8C0); }
            for (int i = 0; i <= n; i++) foreach (double y in new[] { f + 0.3, b - 0.2 }) p.Slab(y, -d + 0.5 + i * (2 * d - 1) / n, 0.34, 0.1, 5, top, Wall); foreach (int e in new[] { -1, 1 }) p.Slab((f + b) / 2, e * (d - 0.45), (f - b) / 2 + 0.4, 0.2, 5, top + 0.4, Wall);
            p.Slab((f + b) / 2, 0, (f - b) / 2 - 0.8, d * 0.45, top, top + 3, Wall); p.Slab((f + b) / 2, 0, (f - b) / 2 - 0.4, d * 0.5, top + 3, top + 3.4, 0x8A6A48E0); p.Box(f, w + 1.4, d * 0.26, 4.2, 4.8, 0x8A6A48E0); foreach (int e in new[] { -1, 1 }) p.Slab(w + 0.9, e * d * 0.22, 0.24, 0.24, 0, 4.2, Wall);
        }
        /// <summary>The tower at Kivukoni from which the port watches the ships.</summary>
        static void HarbourTower(Func<string, double, ModelMaker> on, double w)
        {
            var p = on("paint", 0); double r = w * 0.42; on("concrete", 0.3).Box(-w, w, w, 0, 0.3, Stone); p.Box(-w + 0.4, w - 0.4, w - 0.4, 0.3, 4, Wall); p.Box(-w + 0.37, w - 0.37, w - 0.37, 1.4, 2.8, Pane); p.Rod(0, 0, 4, 0, 0, 33, r, r * 0.86, Wall, 18); for (int i = 0; i < 7; i++) p.Slab(r * 0.95, 0, 0.12, 0.4, 7 + i * 3.6, 8.8 + i * 3.6, Pane);
            p.Rod(0, 0, 33, 0, 0, 34.6, r * 0.86, r * 1.7, Sea, 18); p.Rod(0, 0, 34.6, 0, 0, 37.6, r * 1.6, r * 1.85, 0x1C2A3418, 18); p.Rod(0, 0, 37.6, 0, 0, 38.2, r * 1.95, r * 1.95, Wall, 18, true); p.Rod(0, 0, 38.2, 0, 0, 44, 0.12, 0.05, 0xD8482EE0, 6); p.Rod(-0.9, 0, 39.4, 0.9, 0, 39.4, 0.12, 0.12, Rail, 6); p.Rod(0, 0, 38.2, 0, 0, 39.4, 0.2, 0.2, Dark, 8);
        }
        /// <summary>A shed on the quay: long, low, ribbed walls, big sliding doors and a shallow roof.</summary>
        static void Shed(Func<string, double, ModelMaker> on, double w, double d, uint col)
        {
            var m = on("iron", 0.33); var p = on("paint", 0); m.Box(-w, w, d, 0, 8.6, col | 0xFF); int n = Math.Max(1, (int)Math.Round(d / 14)); double bay = 2 * d / n; for (int i = 0; i < n; i++) { double x = -d + (i + 0.5) * bay; foreach (int e in new[] { -1, 1 }) { m.Sheet(-w - 0.4, w + 0.4, x + e * bay / 2, 8.6, x, 11.4, 0.14, 0xC6CBCDFF); m.Gable(e * w, bay / 2, 8.6, 11.3, col | 0xFF); } p.Box(w, w + 0.06, bay * 0.22, 0, 6.2, i % 2 == 0 ? 0x3C5C74E0u : 0x2A2E33E0u, x: x); p.Box(w, w + 0.09, bay * 0.24, 6.2, 6.5, Yellow, x: x); }
            for (int i = 0; i < (int)(w / 5); i++) foreach (int e in new[] { -1, 1 }) p.Box(-w + 3 + i * 10, -w + 7 + i * 10, 0.05, 6.6, 7.8, Pane, x: e * d);
        }
        /// <summary>A cargo ship alongside: a red and blue hull, boxes on deck, the white house at the stern.</summary>
        static void Ship(Func<string, double, ModelMaker> on, double w, double d)
        {
            var p = on("paint", 0); double n = w * 0.72; p.Box(-w, n, d, 0, 2, 0x8E2F28E0); p.Box(-w, n, d, 2, 9, 0x23466EE0); foreach (int e in new[] { -1, 1 }) foreach (int k in new[] { 0, 1 }) Facet(p, new[] { e * d, n, k * 2.0 }, new[] { 0, w - (1 - k) * 1.5, k * 2.0 }, new[] { 0, w + k * 1.5, k == 0 ? 2 : 10.6 }, new[] { e * d, n, k == 0 ? 2.0 : 9.0 }, k == 0 ? 0x8E2F28E0u : 0x23466EE0u);
            p.Box(-w + 0.4, n, d - 0.3, 9, 9.1, 0x7A4A3AE0); int o = p.V(-d, n, 9, 0x7A4A3AE0); p.V(d, n, 9, 0x7A4A3AE0); p.V(0, w + 1.4, 10.5, 0x7A4A3AE0); p.Mesh.Tri.Add(o); p.Mesh.Tri.Add(o + 1); p.Mesh.Tri.Add(o + 2); double s = -w + 2;
            p.Box(s, s + 8, d - 1, 9, 24, Wall); for (int i = 0; i < 4; i++) { p.Box(s - 0.03, s + 8.03, d - 1.6, 10.6 + i * 3, 11.8 + i * 3, Pane); } p.Box(s + 5, s + 8.6, d + 0.6, 21, 23.6, Wall); p.Box(s + 8.6, s + 8.64, d, 21.8, 23, Pane); p.Box(s + 0.5, s + 3.5, 1.5, 24, 28.5, 0xE8641EE0); p.Rod(0, s + 6.5, 24, 0, s + 6.5, 31, 0.15, 0.08, Wall, 6);
            uint[] c = { 0xB3392EE0, 0x2F6EA8E0, 0xD9872AE0, 0x3E7F56E0, 0xC9CDD0E0 }; for (double y = s + 13; y + 6 < n; y += 6.8) for (int x = -1; x <= 1; x++) for (int k = 0; k < 3 - Math.Abs(x) * ((int)y & 1); k++) p.Slab(y, x * d * 0.6, 3.1, d * 0.28, 9.1 + k * 2.6, 11.6 + k * 2.6, c[Math.Abs((int)(y * 3) + x * 2 + k * 7) % 5]);
        }
        /// <summary>Stacks of steel boxes on the quay.</summary>
        static void Containers(Func<string, double, ModelMaker> on, double w, double d, int seed)
        {
            var m = on("iron", 0.5); uint[] c = { 0xB3392EFF, 0x2F6EA8FF, 0xD9872AFF, 0x3E7F56FF, 0xC9CDD0FF, 0x7A3A5AFF }; int rows = Math.Max(1, (int)(d / 1.4)), n = Math.Max(1, (int)(w / 3.3)); for (int i = 0; i < n; i++) for (int k = 0; k < rows; k++) { int h = 1 + Math.Abs(seed + i * 7 + k / 2 * 5) % 4; for (int z = 0; z < h; z++) m.Slab(-w + 3.3 + i * 6.6, -d + 1.4 + k * 2.8, 3.05, 1.22, z * 2.6, z * 2.6 + 2.56, c[Math.Abs(seed + i * 5 + k * 3 + z * 4) % 6]); }
        }
        /// <summary>A bar on the beach: a wide roof of palm leaves on posts, a counter with bottles, tables under umbrellas in front, strings of lamps, and a board for the name.</summary>
        static void BeachBar(Func<string, double, ModelMaker> on, double w, double d, uint col, int seed)
        {
            var p = on("paint", 0); double y0 = -w + w * 0.62, hy = w * 0.55, hx = d * 0.74; on("bark", 0.4).Box(-w, w * 0.25, d * 0.86, 0, 0.22, 0xB89468FF); foreach (int e in new[] { -1, 1 }) foreach (int a in new[] { -1, 1 }) p.Rod(e * hx * 0.88, y0 + a * hy * 0.8, 0.2, e * hx * 0.88, y0 + a * hy * 0.8, 3.0, 0.13, 0.11, Wood, 7); foreach (int a in new[] { -1, 1 }) p.Rod(0, y0 + a * hy * 0.8, 0.2, 0, y0 + a * hy * 0.8, 3.0, 0.13, 0.11, Wood, 7);
            Makuti(on, 0, y0, hx, hy, 2.9, 2.9 + Math.Min(3.4, hy * 0.95)); p.Box(-w + 0.35, -w + 0.55, hx * 0.8, 0.2, 2.8, col); p.Slab(-w + 1.9, 0, 0.32, hx * 0.62, 0.2, 1.2, Wood); p.Slab(-w + 1.9, 0, 0.42, hx * 0.65, 1.2, 1.3, 0xE8DCC4E0); uint[] glass = { 0x2F7D4CD0, 0x8A4A1ED0, 0xE8D9A0D0, 0xB3282DD0 };
            for (int i = 0; i < 12; i++) p.Rod(-hx * 0.55 + i * hx * 0.1, -w + 0.75, 1.75, -hx * 0.55 + i * hx * 0.1, -w + 0.75, 2.1, 0.06, 0.04, glass[(i + seed) % 4], 6); p.Slab(-w + 0.75, 0, 0.14, hx * 0.62, 1.68, 1.75, Wood); int t = Math.Max(2, (int)(d / 2.4));
            uint[] shade = { col, 0xF4EEDFE0, 0xD8482EE0, 0xF2C230E0 }; for (int i = 0; i < t; i++)
            {
                double x = -d + 1.2 + i * (2 * d - 2.4) / Math.Max(1, t - 1), y = w * 0.55 + (i % 2) * w * 0.2; if (Math.Abs(x) < 1.2) continue; p.Rod(x, y, 0, x, y, 2.5, 0.045, 0.04, Rail, 6); p.Rod(x, y, 2.1, x, y, 2.75, 1.25, 0.05, shade[(i + seed) % 4], 8); p.Rod(x, y, 0.7, x, y, 0.76, 0.5, 0.5, Wall, 10, true);
                for (int k = 0; k < 3; k++) { double a = k * 2.1 + i, cx = x + Math.Cos(a) * 0.85, cy = y + Math.Sin(a) * 0.85; p.Slab(cy, cx, 0.2, 0.2, 0.38, 0.44, shade[(seed + 2) % 4]); foreach (int e in new[] { -1, 1 }) p.Slab(cy + e * 0.15, cx, 0.03, 0.18, 0, 0.38, shade[(seed + 2) % 4]); p.Slab(cy + Math.Sin(a) * 0.2, cx + Math.Cos(a) * 0.2, 0.05 + 0.13 * Math.Abs(Math.Cos(a)), 0.05 + 0.13 * Math.Abs(Math.Sin(a)), 0.44, 0.9, shade[(seed + 2) % 4]); }
            }
            foreach (int e in new[] { -1, 1 }) { p.Rod(e * (d - 0.3), w - 0.4, 0, e * (d - 0.3), w - 0.4, 3.4, 0.08, 0.07, Wood, 6); double bx = e * hx * 0.88, by = y0 + hy * 0.8; for (int i = 0; i < 7; i++) { double u = (i + 0.5) / 7, z = 3.2 - 0.6 * Math.Sin(Math.PI * u); p.Ball(bx + (e * (d - 0.3) - bx) * u, by + (w - 0.4 - by) * u, z, 0.08, 0.08, 0.1, 0xFFE9A8E0, 6, 4); } }
            double s = Math.Min(d * 0.62, 3.6); foreach (int e in new[] { -1, 1 }) p.Rod(e * s * 0.85, w - 0.2, 0, e * s * 0.85, w - 0.2, 3.7, 0.1, 0.09, Wood, 6); p.Box(w - 0.28, w - 0.12, s, 2.75, 3.75, col); p.Box(w - 0.3, w - 0.1, s + 0.05, 3.75, 3.85, 0xF2C230E0);
        }
        /// <summary>A big building that the open map knows by name: hospital, hotel, office, flats or shops. Its height and colour come from the map file.</summary>
        static void Big(Func<string, double, ModelMaker> on, string kind, double w, double d, double top, uint col)
        {
            var p = on("paint", 0); top = Math.Max(4, top); on("concrete", 0.3).Box(-w, w, d, 0, 0.3, Stone); double f = w - 1.2, low = Math.Min(4.2, top); bool office = kind == "office"; uint tint = office ? 0xBFD8E2FFu : col | 0xFF; if (top > 5) Block(on, office ? "glass" : "flats_white", -d + 0.3, d - 0.3, -w + 0.3, f, low, top, tint);
            p.Box(-w + 0.2, f + 0.1, d - 0.2, 0.3, low, office ? 0xD9D6CEE0 : col); p.Box(f + 0.1, f + 0.14, d - 0.9, 0.7, low - 0.7, Pane); int n = Math.Max(2, (int)(d / 1.8)); for (int i = 0; i <= n; i++) p.Slab(f + 0.14, -d + 0.5 + i * (2 * d - 1) / n, 0.1, 0.13, 0.3, low, Wall); p.Box(-w + 0.1, f + 0.25, d - 0.1, top, top + 0.7, office ? 0x9AA6ACE0 : Wall); p.Slab(-w * 0.2, d * 0.3, w * 0.3, d * 0.25, top + 0.7, top + 2.8, Wall);
            if (kind == "hotel" || kind == "flats") for (int k = 0; low + 3.2 * (k + 1) <= top + 0.1; k++) for (int i = 0; i < n; i++) { double x = -d + 0.5 + (i + 0.5) * (2 * d - 1) / n, z = low + 3.2 * k; if ((i + k * 0) % 2 == 1) continue; p.Slab(f + 0.5, x, 0.5, (d - 0.5) / n * 0.86, z, z + 0.16, Wall); p.Slab(f + 0.96, x, 0.04, (d - 0.5) / n * 0.86, z + 0.16, z + 1.0, kind == "hotel" ? 0xDCE6E8C0u : Wall); }
            uint porch = kind == "hospital" ? 0xF6F6F2E0u : kind == "hotel" ? 0x6A4A30E0u : 0x3C5C74E0u; p.Box(f, w + 1.2, Math.Min(3.4, d * 0.4), 3.1, 3.5, porch); foreach (int e in new[] { -1, 1 }) p.Slab(w + 0.8, e * Math.Min(3, d * 0.36), 0.15, 0.15, 0, 3.1, Wall);
            if (kind == "hospital") { double z = Math.Max(low, top) - 1.9, x = d - 1.9; p.Slab(f + 0.16, x, 0.06, 1.15, z - 1.15, z + 1.15, 0xF6F6F2E0); p.Slab(f + 0.24, x, 0.05, 0.25, z - 0.85, z + 0.85, 0xC8202CE0); p.Slab(f + 0.24, x, 0.05, 0.85, z - 0.25, z + 0.25, 0xC8202CE0); }
        }
    }
}
