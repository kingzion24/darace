using System;

namespace Darace.Sim
{
    /// <summary>
    /// People, built from smooth tubes: a body, limbs that bend at knee and elbow, hair or a headscarf, and Dar clothing.
    /// A person is about 1.72 m tall and faces +y of the model maker.
    /// </summary>
    public static class People
    {
        static readonly uint[] Skins = { 0x5A3A2AC0, 0x6C4834C0, 0x4A3024C0, 0x7E563EC0 };
        static readonly uint[] Shirts = { 0xD8D4C8F0, 0x7C2F2AF0, 0x2F4F74F0, 0xB98A35F0, 0x4E6B4AF0, 0x8FA6B4F0, 0x2B2D33F0, 0xA85A34F0, 0x5B4668F0 };
        static readonly uint[] Trousers = { 0x23283AF0, 0x35302AF0, 0x4A4438F0, 0x1C1C20F0, 0x6A614EF0, 0x2F3B52F0 };
        // kanga and kitenge: main colour, pattern, border
        static readonly uint[][] Cloth = { new[] { 0xB03A24F0u, 0xE2B23CF0u, 0x20242EF0u }, new[] { 0x1F5F78F0u, 0xE0D8C4F0u, 0xB5482AF0u }, new[] { 0xC98A1EF0u, 0x3A2A5AF0u, 0x7A1F2AF0u }, new[] { 0x5A2A5EF0u, 0xD89A3AF0u, 0xE4DCC8F0u }, new[] { 0x2E6644F0u, 0xE6C24AF0u, 0x9A2A22F0u } };
        const uint Shoe = 0x1E1A18B0, Hair = 0x1C1714F0, Sole = 0x8A6A4AF0;
        static double Rnd(int s) { unchecked { uint h = (uint)s * 2654435761u; h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; h ^= h >> 16; return h / 4294967296.0; } }
        static T Pick<T>(T[] of, int s) => of[(int)(Rnd(s) * of.Length) % of.Length];

        /// <summary>A soft tube through points given as x, y, z, half width, half depth. Bands may change the colour ring by ring.</summary>
        static void Tube(ModelMaker m, uint col, int seg, double[] p, Func<int, int, uint> pattern = null)
        {
            if (m.Coarse) seg = Math.Max(5, seg * 2 / 3); int n = p.Length / 5, o = m.Mesh.Count; double cx = 1, cy = 0, cz = 0;
            for (int i = 0; i < n; i++)
            {
                int a = Math.Max(0, i - 1) * 5, b = Math.Min(n - 1, i + 1) * 5, c = i * 5; double tx = p[b] - p[a], ty = p[b + 1] - p[a + 1], tz = p[b + 2] - p[a + 2], l = Math.Sqrt(tx * tx + ty * ty + tz * tz); if (l < 1e-6) { tz = 1; l = 1; } tx /= l; ty /= l; tz /= l;
                double d = cx * tx + cy * ty + cz * tz; cx -= d * tx; cy -= d * ty; cz -= d * tz; l = Math.Sqrt(cx * cx + cy * cy + cz * cz); cx /= l; cy /= l; cz /= l; double ex = ty * cz - tz * cy, ey = tz * cx - tx * cz, ez = tx * cy - ty * cx; // across, and front to back
                for (int k = 0; k <= seg; k++) { double t = k * 2 * Math.PI / seg, u = Math.Cos(t) * p[c + 3], v = Math.Sin(t) * p[c + 4]; m.V(p[c] + cx * u + ex * v, p[c + 1] + cy * u + ey * v, p[c + 2] + cz * u + ez * v, pattern == null ? col : pattern(i, k % seg)); }
            }
            for (int i = 0; i + 1 < n; i++) for (int k = 0; k < seg; k++) { int a = o + i * (seg + 1) + k; m.Mesh.Quad(a, a + 1, a + seg + 2, a + seg + 1); }
        }
        static void Arm(ModelMaker m, uint sleeve, uint skin, double[] s, double[] e, double[] h, bool longSleeve)
        {
            double mx = s[0] + (e[0] - s[0]) * 0.62, my = s[1] + (e[1] - s[1]) * 0.62, mz = s[2] + (e[2] - s[2]) * 0.62; uint low = longSleeve ? sleeve : skin;
            if (longSleeve) Tube(m, sleeve, 7, new[] { s[0], s[1], s[2] + 0.045, 0.03, 0.035, s[0], s[1], s[2], 0.062, 0.066, mx, my, mz, 0.052, 0.054, e[0], e[1], e[2], 0.045, 0.047, h[0], h[1], h[2], 0.036, 0.036 });
            else { Tube(m, sleeve, 7, new[] { s[0], s[1], s[2] + 0.045, 0.03, 0.035, s[0], s[1], s[2], 0.064, 0.068, mx, my, mz, 0.064, 0.066 }); Tube(m, skin, 7, new[] { mx, my, mz, 0.044, 0.046, e[0], e[1], e[2], 0.037, 0.039, (e[0] + h[0]) / 2, (e[1] + h[1]) / 2, (e[2] + h[2]) / 2, 0.036, 0.036, h[0], h[1], h[2], 0.025, 0.027 }); }
            double dx = h[0] - e[0], dy = h[1] - e[1], dz = h[2] - e[2], l = Math.Sqrt(dx * dx + dy * dy + dz * dz); m.Ball(h[0] + dx / l * 0.045, h[1] + dy / l * 0.045, h[2] + dz / l * 0.045, 0.034, 0.042, 0.05, skin, 7, 5);
        }
        static void Leg(ModelMaker m, uint cloth, double[] hip, double[] knee, double[] foot, uint skin, bool shorts)
        {
            double[] top = { hip[0], hip[1], hip[2], 0.088, 0.095, (hip[0] + knee[0]) / 2, (hip[1] + knee[1]) / 2, (hip[2] + knee[2]) / 2, 0.082, 0.088, knee[0], knee[1], knee[2], 0.066, 0.07 }; double[] low = { knee[0], knee[1], knee[2], 0.05, 0.055, (knee[0] * 2 + foot[0]) / 3, (knee[1] * 2 + foot[1]) / 3 - 0.012, (knee[2] * 2 + foot[2]) / 3, 0.05, 0.058, foot[0], foot[1], foot[2] + 0.09, 0.034, 0.038 };
            if (shorts) { Tube(m, cloth, 8, top); Tube(m, skin, 7, low); } else { var all = new double[25]; Array.Copy(top, all, 15); low[5] += 0; for (int i = 0; i < 10; i++) all[15 + i] = low[5 + i]; all[18] = 0.06; all[19] = 0.066; all[23] = 0.054; all[24] = 0.06; Tube(m, cloth, 8, all); }
            m.Sack(foot[0], foot[1] + 0.055, foot[2] + 0.045, 0.046, 0.13, 0.045, Shoe);
        }
        static void Torso(ModelMaker m, uint shirt, uint skin, double y, double z, double lean, double slim)
        {   // z is the hip; lean is how far the shoulders are in front of it
            double At(double h) => y + lean * h / 0.55; Tube(m, shirt, 12, new[] { 0, At(0), z - 0.06, 0.15 * slim, 0.115, 0, At(0.04), z + 0.02, 0.165 * slim, 0.122, 0, At(0.18), z + 0.17, 0.146 * slim, 0.108, 0, At(0.36), z + 0.35, 0.176 * slim, 0.122, 0, At(0.47), z + 0.46, 0.186 * slim, 0.112, 0, At(0.53), z + 0.53, 0.15 * slim, 0.09, 0, At(0.56), z + 0.565, 0.075, 0.068 });
            Tube(m, skin, 8, new[] { 0, At(0.54), z + 0.54, 0.06, 0.062, 0, At(0.6), z + 0.6, 0.053, 0.057, 0, At(0.63) + 0.01, z + 0.66, 0.053, 0.057 });
        }
        /// <summary>Head with a face that sticks out a little: brow, nose, chin.</summary>
        static void Head(ModelMaker m, double y, double z, uint skin, uint? helmet, uint? scarf, bool cap)
        {
            Tube(m, skin, 10, new[] { 0, y + 0.02, z - 0.115, 0.03, 0.035, 0, y + 0.018, z - 0.095, 0.052, 0.064, 0, y + 0.008, z - 0.04, 0.069, 0.086, 0, y, z + 0.02, 0.075, 0.096, 0, y - 0.005, z + 0.07, 0.069, 0.09, 0, y - 0.005, z + 0.105, 0.045, 0.06, 0, y - 0.005, z + 0.118, 0.002, 0.003 });
            m.Ball(0, y + 0.098, z - 0.018, 0.014, 0.016, 0.022, skin, 6, 4); if (!m.Coarse) foreach (int s in new[] { -1, 1 }) { m.Ball(s * 0.076, y - 0.002, z - 0.005, 0.012, 0.022, 0.03, skin, 6, 4); m.Ball(s * 0.03, y + 0.083, z + 0.013, 0.013, 0.008, 0.007, 0xE6DED2A0, 6, 4); m.Ball(s * 0.03, y + 0.089, z + 0.013, 0.006, 0.005, 0.006, 0x100C0A60, 5, 4); } if (!m.Coarse) m.Ball(0, y + 0.082, z - 0.06, 0.024, 0.012, 0.008, 0x6A352CB0, 6, 4);
            if (helmet.HasValue)
            {   // open-face helmet with a dark visor
                Tube(m, helmet.Value, 14, new[] { 0, y - 0.03, z - 0.07, 0.112, 0.105, 0, y - 0.022, z - 0.01, 0.124, 0.13, 0, y - 0.008, z + 0.05, 0.126, 0.142, 0, y - 0.005, z + 0.11, 0.106, 0.12, 0, y - 0.005, z + 0.148, 0.06, 0.068, 0, y - 0.005, z + 0.16, 0.002, 0.002 }); m.Ball(0, y + 0.062, z + 0.015, 0.104, 0.085, 0.052, 0x10141A18, 12, 6);
                Tube(m, 0x1A1A1CA0, 14, new[] { 0, y - 0.03, z - 0.078, 0.108, 0.1, 0, y - 0.03, z - 0.062, 0.117, 0.111 });
            }
            else if (scarf.HasValue) { Tube(m, scarf.Value, 12, new[] { 0, y - 0.03, z - 0.17, 0.12, 0.1, 0, y - 0.028, z - 0.1, 0.086, 0.088, 0, y - 0.022, z - 0.02, 0.092, 0.098, 0, y - 0.016, z + 0.06, 0.09, 0.102, 0, y - 0.012, z + 0.11, 0.064, 0.076, 0, y - 0.01, z + 0.135, 0.002, 0.002 }); }
            else if (cap) { Tube(m, 0xE8E2D4F0, 12, new[] { 0, y - 0.008, z + 0.05, 0.08, 0.1, 0, y - 0.008, z + 0.125, 0.076, 0.095, 0, y - 0.008, z + 0.135, 0.002, 0.002 }); } // kofia
            else m.Ball(0, y - 0.018, z + 0.045, 0.081, 0.096, 0.086, Hair, 10, 7);
        }

        /// <summary>Someone standing. The number decides who: clothes, build, hair and how they stand.</summary>
        public static void Standing(ModelMaker m, int who)
        {
            uint skin = Pick(Skins, who * 3 + 1), shirt = Pick(Shirts, who * 5 + 2); bool woman = Rnd(who * 7 + 3) < 0.45; int pose = (int)(Rnd(who * 11 + 5) * 4); double hip = 0.9, side = Rnd(who * 13) < 0.5 ? -1 : 1;
            if (woman)
            {
                var c = Pick(Cloth, who * 17 + 4); int seg = 16; Func<int, int, uint> kanga = (i, k) => i <= 1 ? c[2] : i == 2 ? c[1] : (i + k) % 4 == 0 || (i - k + 32) % 4 == 0 && k % 2 == 0 ? c[1] : c[0]; var p = new System.Collections.Generic.List<double>();
                for (int i = 0; i <= 11; i++) { double t = i / 11.0, z = 0.1 + t * 0.88, w = 0.15 + 0.035 * Math.Sin(Math.PI * Math.Min(1, t * 1.1)); if (t > 0.9) w = 0.152; p.AddRange(new[] { side * 0.012 * (1 - t), 0.0, z, w, w * 0.8 }); } Tube(m, c[0], seg, p.ToArray(), kanga);
                foreach (int s in new[] { -1, 1 }) m.Sack(s * 0.07, 0.05, 0.04, 0.042, 0.12, 0.035, Sole);
            }
            else { uint trousers = Pick(Trousers, who * 19); bool shorts = Rnd(who * 23) < 0.15; Leg(m, trousers, new[] { 0.085, 0, hip }, new[] { 0.095, 0.02, 0.5 }, new[] { 0.1, 0, 0 }, skin, shorts); Leg(m, trousers, new[] { -0.085, 0, hip }, new[] { -0.1, 0.05, 0.5 }, new[] { -0.115, side * 0.05, 0 }, skin, shorts); }
            Torso(m, shirt, skin, 0, hip + 0.02, 0.01, woman ? 0.9 : 1); double sh = hip + 0.47; bool sleeves = Rnd(who * 29) < 0.35;
            for (int s = -1; s <= 1; s += 2)
            {
                double x = s * (woman ? 0.148 : 0.168); double[] e, h; if (pose == 1 && s == side) { e = new[] { x + s * 0.1, 0.02, sh - 0.24 }; h = new[] { x - s * 0.02, 0.12, sh - 0.42 }; } // hand on hip
                else if (pose == 2) { e = new[] { x + s * 0.05, 0.04, sh - 0.27 }; h = new[] { x - s * 0.14, 0.18, sh - 0.23 }; } // arms folded
                else if (pose == 3 && s == side) { e = new[] { x + s * 0.04, 0.08, sh - 0.25 }; h = new[] { x - s * 0.03, 0.25, sh - 0.12 }; } // looking at a phone
                else { e = new[] { x + s * 0.045, -0.01, sh - 0.28 }; h = new[] { x + s * 0.04, 0.05, sh - 0.52 }; }
                Arm(m, shirt, skin, new[] { x, 0.0, sh }, e, h, sleeves); if (pose == 3 && s == side) m.Box(h[1] + 0.03, h[1] + 0.045, 0.035, h[2], h[2] + 0.14, 0x0C0E1230, x: h[0]);
            }
            Head(m, 0.015, hip + 0.02 + 0.72, skin, null, woman && Rnd(who * 31) < 0.6 ? Pick(Cloth, who * 17 + 4)[0] : (uint?)null, !woman && Rnd(who * 37) < 0.18);
        }

        /// <summary>A person with chosen clothes, standing or sitting. For sitting, z is the seat. Hands are where the hands rest, or null.</summary>
        public static void Dressed(ModelMaker m, double x, double y, double z, uint shirt, uint legs, uint skin, bool sitting, uint? helmet, double[] hands = null, double lean = 0.05, double spread = 0.1)
        {
            // built round x = 0, then moved
            int from = m.Mesh.Count; double hip = sitting ? z + 0.1 : z + 0.9; shirt = Cloths(shirt); legs = Cloths(legs); skin = skin & 0xFFFFFF00 | 0xC0;
            foreach (int s in new[] { -1, 1 })
                if (sitting) Leg(m, legs, new[] { s * 0.085, 0.0, hip }, new[] { s * (0.09 + spread), 0.42, hip + 0.02 }, new[] { s * (0.08 + spread), 0.32, hip - 0.5 }, skin, false); else Leg(m, legs, new[] { s * 0.085, 0.0, hip }, new[] { s * 0.095, 0.02, hip - 0.4 }, new[] { s * 0.1, 0.0, hip - 0.9 }, skin, false);
            Torso(m, shirt, skin, 0, hip + 0.02, lean, 1); double sh = hip + 0.47, fy = lean * 0.85;
            foreach (int s in new[] { -1, 1 })
            {
                double[] a = { s * 0.17, fy, sh }, h = hands != null ? new[] { s * hands[0], hands[1], hands[2] - z } : sitting ? new[] { s * 0.13, 0.32, hip + 0.12 } : new[] { s * 0.24, 0.05, sh - 0.52 }; if (hands != null) h[2] += z; double ex = (a[0] + h[0]) / 2 + s * 0.07, ey = (a[1] + h[1]) / 2 - 0.03, ez = (a[2] + h[2]) / 2 - 0.07; Arm(m, shirt, skin, a, new[] { ex, ey, ez }, h, true);
            }
            Head(m, lean * 1.25 + 0.015, hip + 0.02 + 0.72, skin, helmet, null, false); m.Shift(from, x, y);
        }
        /// <summary>Traffic police in white. Watching, he keeps his hands behind his back; stopping you, he holds up a flat hand and blows his whistle.</summary>
        public static void Police(ModelMaker m, bool stop)
        {
            const uint white = 0xE2DFD6F0, black = 0x1A1A1E90, gold = 0xC79A3A60, skin = 0x5A3A2AC0; double hip = 0.92, sh = hip + 0.47, z = hip + 0.74;
            foreach (int s in new[] { -1, 1 }) Leg(m, white, new[] { s * 0.085, 0, hip }, new[] { s * 0.1, 0.02, 0.5 }, new[] { s * 0.12, 0, 0 }, skin, false); Torso(m, white, skin, 0, hip + 0.02, 0.01, 1);
            Tube(m, black, 14, new[] { 0, 0, hip + 0.03, 0.17, 0.127, 0, 0, hip + 0.085, 0.165, 0.123 }); m.Box(0.12, 0.135, 0.03, hip + 0.035, hip + 0.08, gold); foreach (int s in new[] { -1, 1 }) m.Box(-0.03, 0.03, 0.05, sh + 0.062, sh + 0.075, black, x: s * 0.13);
            foreach (int s in new[] { -1, 1 })
            {
                double[] a = { s * 0.17, 0.01, sh }; if (!stop) { Arm(m, white, skin, a, new[] { s * 0.25, -0.1, sh - 0.27 }, new[] { s * 0.05, -0.19, sh - 0.42 }, true); continue; }
                if (s < 0) Arm(m, white, skin, a, new[] { s * 0.27, 0.16, sh - 0.12 }, new[] { s * 0.05, 0.2, z - 0.1 }, true); else Arm(m, white, 0xE8E6DEF0, a, new[] { 0.37, 0.14, sh + 0.02 }, new[] { 0.4, 0.27, sh + 0.27 }, true);
            }
            Head(m, 0.02, z, skin, null, null, false); if (stop) m.Rod(0, 0.1, z - 0.062, 0, 0.15, z - 0.066, 0.009, 0.013, gold, 6);
            Tube(m, black, 16, new[] { 0, 0.012, z + 0.045, 0.089, 0.108, 0, 0.012, z + 0.085, 0.091, 0.11 }); Tube(m, white, 16, new[] { 0, 0.012, z + 0.085, 0.092, 0.111, 0, 0.018, z + 0.125, 0.128, 0.145, 0, 0.018, z + 0.14, 0.122, 0.138, 0, 0.012, z + 0.155, 0.002, 0.002 }); m.Ball(0, 0.125, z + 0.05, 0.075, 0.05, 0.012, black, 10, 4); m.Ball(0, 0.128, z + 0.1, 0.017, 0.008, 0.02, gold, 6, 4);
        }
        static uint Cloths(uint c) => c & 0xFFFFFF00 | 0xF0;
    }
}
