using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>
    /// The people who walk in the street: men in shirts and trousers or a kanzu, women in kanga, kitenge or a hijab, some with a load on the head. All grown up, about 1.72 m tall, facing +y.
    /// They are drawn standing straight; the shader People swings the limbs. So every point says which limb it is on, and which cloth it is made of (Surfaces/people.jpg, made by tools/textures/people.py):
    /// uv.x = limb * 16 + how far across the cloth, uv.y = cloth * 16 + how far up it. One look always wears the same.
    /// </summary>
    public static class Passers
    {
        /// <summary>How many different people there are. Whoever walks past is look number Id % Looks.</summary>
        public const int Looks = 24;
        /// <summary>The limbs, for the shader: what does not swing, the legs (left, right), the arms (left, right), a skirt, an arm that is holding something, and the legs under a skirt, which take smaller steps.</summary>
        const int Body = 0, LegL = 1, ArmL = 3, Skirt = 5, Holding = 6, UnderL = 7;
        /// <summary>The squares of the cloth picture, from the top left.</summary>
        const int Plain = 0, Denim = 1, Check = 2, Stripe = 3, Kanga = 4, Kitenge = 7, Basket = 11, Curls = 12, None = 15;

        static readonly uint[] Skins = { 0x5C3B2AA8u, 0x6E4935A8u, 0x4A3024A8u, 0x80573FA8u, 0x3E281FA8u };
        const uint HairBlack = 0x2A2422F0u, White = 0xE9E5DAF0u, Leather = 0x2A1C1590u, BlackShoe = 0x17161770u;

        /// <summary>One slice through a body part: height, middle, half width, how far it reaches to the front and to the back. Rank says who keeps it: 0 always, 1 not far away, 2 only close by.</summary>
        struct Ring { public double Z, X, Y, W, F, B; public int Rank; }
        static Ring R(double z, double x, double y, double w, double f, double b, int rank = 1) => new Ring { Z = z, X = x, Y = y, W = w, F = f, B = b, Rank = rank };

        /// <summary>Who somebody is: their clothes, build and what they carry.</summary>
        struct Who { public bool Woman, Tucked, Long, Beard, Bald, Sandals; public int Wear, Head, Load, Cloth, Cloth2; public uint Skin, Top, Legs, Shoe; }
        // what they wear: 0 shirt with a collar, 1 T-shirt, 2 polo shirt, 3 kanzu, 4 kanga round waist and head, 5 kitenge dress, 6 blouse and skirt, 7 long dress with hijab, 8 top and trousers
        // on the head: 0 short hair, 1 kofia, 2 cap, 3 scarf or hijab, 4 plaits in a knot, 5 round hair, 6 tied head wrap
        // carrying: 0 nothing, 1 basket of fruit on the head, 2 bucket on the head, 3 sack on the head, 4 rucksack, 5 handbag, 6 phone
        static Who Look(int n)
        {
            Who M(int wear, uint top, uint legs, int skin, int head = 0, int load = 0, int cloth = Plain, bool tucked = false, bool longs = false, uint shoe = BlackShoe, bool sandals = false, bool beard = false, bool bald = false) => new Who { Wear = wear, Top = top, Legs = legs, Skin = Skins[skin], Head = head, Load = load, Cloth = cloth, Tucked = tucked, Long = longs, Shoe = shoe, Sandals = sandals, Beard = beard, Bald = bald };
            Who W(int wear, uint top, int cloth, int skin, int head, int load = 0, int cloth2 = Plain, uint legs = White, uint shoe = 0x6B4A33C0u) => new Who { Woman = true, Wear = wear, Top = top, Legs = legs, Cloth = cloth, Cloth2 = cloth2, Skin = Skins[skin], Head = head, Load = load, Shoe = shoe, Sandals = true, Long = wear == 7 };
            switch (n % Looks)
            {
                case 0: return M(0, 0x9FC0DEF0u, 0x2A2E3BF0u, 0, tucked: true, longs: true, shoe: Leather);
                case 1: return W(4, 0xE4DECFF0u, Kanga, 1, 3);
                case 2: return M(1, 0xC8372DF0u, 0x3C5679F0u, 2, cloth: Plain, shoe: 0xD8D8D4B0u);
                case 3: return M(3, 0xEFEBE0F0u, 0xEFEBE0F0u, 1, head: 1, beard: true, sandals: true, shoe: Leather);
                case 4: return W(5, White, Kitenge, 0, 6);
                case 5: return M(0, 0xE8C36AF0u, 0x6B5C45F0u, 3, cloth: Check, load: 4, shoe: 0x4A3322A0u);
                case 6: return W(4, 0xD9A441F0u, Kanga + 1, 2, 6, 1, Kanga + 1);
                case 7: return M(2, 0x2F6B4BF0u, 0x23262EF0u, 4, head: 2);
                case 8: return W(6, 0xF0E9DCF0u, Plain, 1, 4, 5, legs: 0x7B2D3EF0u);
                case 9: return M(0, 0xF1EEE6F0u, 0x4A4F5AF0u, 2, tucked: true, longs: true, cloth: Stripe, load: 6, shoe: BlackShoe);
                case 10: return W(7, 0x25303FF0u, Plain, 3, 3, legs: 0x25303FF0u);
                case 11: return M(1, 0xE9E7E0F0u, 0x33507AF0u, 0, load: 3, sandals: true, shoe: 0x2B4F8FC0u);
                case 12: return W(5, White, Kitenge + 1, 4, 5);
                case 13: return M(0, 0x7F3A3FF0u, 0x2B2B30F0u, 1, cloth: Check, bald: true, beard: true, shoe: Leather);
                case 14: return W(4, 0xF0ECE2F0u, Kanga + 2, 0, 3, 2);
                case 15: return M(2, 0xD98B2BF0u, 0x5C6A7CF0u, 2, shoe: 0xD8D8D4B0u);
                case 16: return W(8, 0xE2A03CF0u, Plain, 1, 4, 5, legs: 0x2E4468F0u, shoe: 0xD9D3C8B0u);
                case 17: return M(0, 0xC9D2C0F0u, 0x31363CF0u, 4, tucked: true, shoe: Leather);
                case 18: return W(5, White, 14, 2, 6, 1);
                case 19: return M(1, 0x2D3A55F0u, 0x8A7B60F0u, 3, head: 2, load: 4, shoe: 0xB43A30B0u);
                case 20: return W(7, 0x7A3E4CF0u, Plain, 0, 3, 5, legs: 0x7A3E4CF0u);
                case 21: return M(0, 0x4E86B4F0u, 0x4C5F84F0u, 1, sandals: true, shoe: 0x5A3A26C0u);
                case 22: return W(5, White, 13, 3, 4);
                default: return M(3, 0xCFC3A8F0u, 0xCFC3A8F0u, 2, head: 1, sandals: true, shoe: Leather);
            }
        }

        /// <summary>Builds one part at a time into a mesh. Detail: 2 close up, 1 across the street, 0 far away.</summary>
        class Maker
        {
            public readonly MeshLists M = new MeshLists(); public int Detail; public int Limb, Cloth = None;
            /// <summary>Bends what is being made, e.g. an arm that holds something. Takes and gives x, y, z.</summary>
            public Func<double[], double[]> Pose;
            public int Seg(int close, int mid, int far) => Detail == 2 ? close : Detail == 1 ? mid : far;
            int Point(double x, double y, double z, double u, double v, uint c)
            {
                if (Pose != null) { var p = Pose(new[] { x, y, z }); x = p[0]; y = p[1]; z = p[2]; } M.Nrm.Add(0); M.Nrm.Add(0); M.Nrm.Add(0);
                return M.Vert(x, -y, z, Limb * 16 + Math.Max(0.01, Math.Min(15.9, u)), Cloth * 16 + Math.Max(0.01, Math.Min(15.9, v)), c);
            }
            /// <summary>The angle of a point on a slice. For a face, more of them lie in front.</summary>
            static double Turn(double t, bool face) => Math.PI * (face ? t * (0.42 + 0.58 * t * t) : t);
            static double Side(double t, double p) => Math.Sign(t) * Math.Pow(Math.Abs(t), 2 / p);
            /// <summary>A skin round a row of slices, from the top down or the bottom up. wide: how often the cloth goes round; tall: how often per metre up (or once over the whole height when negative). Puff moves a point outwards by angle (0 is the front) and height.</summary>
            public void Loft(int seg, uint col, Ring[] all, double wide = 1, double tall = 1, double square = 2.2, Func<double, double, double> puff = null, Func<double, double, uint, uint> paint = null, Func<double, double, bool> hole = null, bool smooth = false, bool face = false)
            {
                var r = new List<Ring>(); for (int i = 0; i < all.Length; i++) if (all[i].Rank <= Detail || i == 0 || i == all.Length - 1) r.Add(all[i]); if (smooth && Detail == 2) r = Finer(r);
                int o = M.Count; double low = Math.Min(all[0].Z, all[all.Length - 1].Z), high = Math.Max(all[0].Z, all[all.Length - 1].Z);
                for (int i = 0; i < r.Count; i++) for (int k = 0; k <= seg; k++)
                {
                    double a = Turn(k * 2.0 / seg - 1, face), s = Side(Math.Sin(a), square), c = Side(Math.Cos(a), square), out_ = puff == null || Detail == 0 ? 0 : puff(a, r[i].Z), w = r[i].W + out_, d = (c > 0 ? r[i].F : r[i].B) + out_;
                    double v = tall < 0 ? (r[i].Z - low) / (high - low) * -tall : (r[i].Z - low) * tall; Point(r[i].X + s * w, r[i].Y + c * d, r[i].Z, (k * 1.0 / seg) * wide, v, paint == null ? col : paint(a, r[i].Z, col));
                }
                for (int i = 0; i + 1 < r.Count; i++) for (int k = 0; k < seg; k++) { double a = Turn((k + 0.5) * 2 / seg - 1, face); if (hole != null && hole(a, (r[i].Z + r[i + 1].Z) / 2)) continue; int q = o + i * (seg + 1) + k; if (r[i].Z > r[i + 1].Z) M.Quad(q, q + 1, q + seg + 2, q + seg + 1); else M.Quad(q, q + seg + 1, q + seg + 2, q + 1); }
                Round(o, seg + 1);
            }
            /// <summary>Puts a soft slice between every two.</summary>
            static List<Ring> Finer(List<Ring> r)
            {
                var o = new List<Ring>(); double Mid(double a, double b, double c, double d) => (9 * (b + c) - a - d) / 16;
                for (int i = 0; i < r.Count; i++) { o.Add(r[i]); if (i + 1 == r.Count || Math.Abs(r[i].Z - r[i + 1].Z) < 0.025) continue; Ring a = r[Math.Max(0, i - 1)], b = r[i], c = r[i + 1], d = r[Math.Min(r.Count - 1, i + 2)]; o.Add(R((b.Z + c.Z) / 2, Mid(a.X, b.X, c.X, d.X), Mid(a.Y, b.Y, c.Y, d.Y), Mid(a.W, b.W, c.W, d.W), Mid(a.F, b.F, c.F, d.F), Mid(a.B, b.B, c.B, d.B))); }
                return o;
            }
            /// <summary>Works out which way the surface faces, for the points from o on; the first and last point of a row are the same spot.</summary>
            void Round(int o, int row = 0)
            {
                var p = M.Pos; var n = new double[(M.Count - o) * 3];
                for (int i = M.Tri.Count - 3; i >= 0 && M.Tri[i] >= o; i -= 3)
                {
                    int a = M.Tri[i], b = M.Tri[i + 1], c = M.Tri[i + 2]; double ux = p[3 * b] - p[3 * a], uy = p[3 * b + 1] - p[3 * a + 1], uz = p[3 * b + 2] - p[3 * a + 2], vx = p[3 * c] - p[3 * a], vy = p[3 * c + 1] - p[3 * a + 1], vz = p[3 * c + 2] - p[3 * a + 2];
                    double x = uy * vz - uz * vy, y = uz * vx - ux * vz, z = ux * vy - uy * vx; foreach (int q in new[] { a, b, c }) { n[3 * (q - o)] += x; n[3 * (q - o) + 1] += y; n[3 * (q - o) + 2] += z; }
                }
                if (row > 0) for (int i = 0; i + row <= M.Count - o; i += row) for (int k = 0; k < 3; k++) n[3 * i + k] = n[3 * (i + row - 1) + k] = n[3 * i + k] + n[3 * (i + row - 1) + k];
                for (int i = 0; i < n.Length; i += 3) { double l = Math.Sqrt(n[i] * n[i] + n[i + 1] * n[i + 1] + n[i + 2] * n[i + 2]); if (l < 1e-12) { n[i + 2] = -1; l = 1; } for (int k = 0; k < 3; k++) M.Nrm[3 * o + i + k] = (float)(n[i + k] / l); }
            }
            public void Ball(double x, double y, double z, double rx, double ry, double rz, uint col, int seg = 8, int rings = 5)
            {
                var r = new Ring[rings + 1]; for (int i = 0; i <= rings; i++) { double a = Math.PI * i / rings, s = Math.Max(0.001, Math.Sin(a)); r[i] = R(z + rz * Math.Cos(a), x, y, rx * s, ry * s, ry * s, 0); } Loft(seg, col, r, 2, 3, 2);
            }
            /// <summary>A flat piece sewn onto the front of a body part: a row of buttons, a pocket, a buckle. It runs from (xa, za) to (xb, zb) and is as wide as given.</summary>
            public void Sewn(Ring[] on, double xa, double za, double xb, double zb, double wide, uint col, double lift = 0.004, int steps = 6, double end = -1)
            {
                int o = M.Count; for (int i = 0; i <= steps; i++) { double t = i * 1.0 / steps, z = za + (zb - za) * t, x = xa + (xb - xa) * t; for (int k = -1; k <= 1; k += 2) { double q = x + k * (end < 0 ? wide : wide + (end - wide) * t) / 2; Point(q, On(on, q, z) + lift, z, 0.5 + k * wide, z, col); } if (i > 0) { int a = o + 2 * i - 2; M.Quad(a, a + 1, a + 3, a + 2); } }
                Round(o);
            }
            /// <summary>How far to the front the surface of a body part is.</summary>
            static double On(Ring[] r, double x, double z)
            {
                int i = 0; while (i + 2 < r.Length && (r[i + 1].Z - z) * (r[i].Z - r[i + 1].Z) > 0) i++; Ring a = r[i], b = r[i + 1]; double t = Math.Max(0, Math.Min(1, (z - a.Z) / (b.Z - a.Z))), w = a.W + (b.W - a.W) * t, d = a.F + (b.F - a.F) * t, y = a.Y + (b.Y - a.Y) * t, m = a.X + (b.X - a.X) * t;
                double e = Math.Pow(Math.Max(0, 1 - Math.Pow(Math.Min(1, Math.Abs(x - m) / w), 2.2)), 1 / 2.2); return y + d * e;
            }
        }

        static uint Dark(uint c, double t) => ModelMaker.Shade(c, t);
        static double Near(double x, double at, double wide) { double t = (x - at) / wide; return Math.Exp(-t * t); }
        /// <summary>Creases in cloth: strongest at a height, running round.</summary>
        static Func<double, double, double> Folds(double at, double wide, double deep, double seed) => (a, z) => deep * Near(z, at, wide) * Math.Sin(z * 95 + Math.Sin(a * 2 + seed) * 2.6 + Math.Cos(a * 3 - seed) * 1.4);

        public static MeshLists Build(int look, int detail)
        {
            var w = Look(look); if (detail < 0) return Tiny(w); var m = new Maker { Detail = detail }; var chest = w.Woman ? Female(w) : Male(w);
            if (w.Wear == 3 || w.Wear == 7) Robe(m, w, chest); else if (w.Woman && w.Wear != 8) Skirted(m, w); else Trousers(m, w, chest);
            Top(m, w, chest); for (int s = -1; s <= 1; s += 2) Arm(m, w, s); Feet(m, w); Neck(m, w); Head(m, w); Carry(m, w, chest); return m.M;
        }

        /// <summary>A few dozen triangles in the right colours, for whoever is only a hand high on the screen.</summary>
        static MeshLists Tiny(Who w)
        {
            var m = new Maker(); bool print = w.Wear == 5, robe = w.Wear == 3 || w.Wear == 7, skirt = robe || w.Woman && w.Wear != 8; uint top = print ? Flat(w.Cloth) : w.Top, low = robe ? w.Top : w.Wear == 4 || print ? Flat(w.Cloth) : w.Legs, head = w.Head == 3 || w.Head == 6 ? w.Wear == 4 || w.Wear == 5 ? Flat(w.Cloth) : w.Top : w.Head == 1 ? White : w.Head == 2 ? Dark(w.Top, 0.62) : HairBlack; double k = w.Woman ? 0.88 : 1;
            for (int s = -1; s <= 1; s += 2) { m.Limb = (skirt ? UnderL : LegL) + (s < 0 ? 0 : 1); m.Loft(3, skirt ? w.Skin : low, new[] { R(skirt ? 0.4 : 0.93, s * 0.085, 0, 0.08, 0.09, 0.09, 0), R(0.05, s * 0.095, 0, 0.055, 0.07, 0.06, 0) }); m.Loft(3, w.Shoe, new[] { R(0.09, s * 0.095, 0, 0.045, 0.06, 0.06, 0), R(0, s * 0.095, 0.02, 0.05, 0.15, 0.09, 0) }); }
            if (skirt) { m.Limb = Skirt; m.Loft(5, low, new[] { R(1.05, 0, 0, 0.15, 0.11, 0.115, 0), R(0.85, 0, 0, 0.19, 0.13, 0.155, 0), R(robe || w.Wear == 4 ? 0.11 : 0.35, 0, 0, print ? 0.24 : 0.2, 0.16, 0.16, 0) }); }
            m.Limb = Body; m.Loft(6, top, new[] { R(1.47, 0, 0, 0.06, 0.06, 0.06, 0), R(1.38, 0, 0, 0.19 * k, 0.11, 0.11, 0), R(1.08, 0, 0, 0.155 * k, 0.115, 0.105, 0), R(skirt ? 1.0 : 0.86, 0, 0, 0.17 * k, 0.115, 0.125, 0) }); m.Loft(5, w.Skin, new[] { R(1.68, 0, 0.018, 0.076, 0.092, 0.09, 0), R(1.52, 0, 0.018, 0.052, 0.085, 0.05, 0), R(1.45, 0, 0, 0.05, 0.05, 0.05, 0) }); m.Loft(5, head, new[] { R(1.75, 0, 0, 0.03, 0.03, 0.04, 0), R(1.68, 0, 0.012, 0.083, 0.094, 0.1, 0), R(1.6, 0, -0.03, 0.08, 0.04, 0.075, 0) });
            for (int s = -1; s <= 1; s += 2) { bool up = s > 0 && w.Load >= 1 && w.Load <= 3; m.Limb = up ? Holding : s < 0 ? ArmL : ArmL + 1; double x = s * 0.185 * k; if (up) { m.Loft(3, w.Skin, new[] { R(1.36, x, 0, 0.05, 0.05, 0.05, 0), R(1.55, x + 0.17, 0, 0.045, 0.045, 0.045, 0), R(1.92, x + 0.06, 0, 0.03, 0.03, 0.03, 0) }); continue; } double cut = w.Long || w.Wear == 3 ? 0.88 : 1.16; m.Loft(3, top, new[] { R(1.4, x, 0, 0.055, 0.06, 0.06, 0), R(cut, x + s * 0.03, 0, 0.05, 0.055, 0.055, 0) }); m.Loft(3, w.Skin, new[] { R(cut, x + s * 0.03, 0, 0.04, 0.04, 0.04, 0), R(0.68, x + s * 0.03, 0.01, 0.02, 0.035, 0.03, 0) }); }
            m.Limb = Body; if (w.Load == 1) { m.Loft(6, 0xA87F48F0u, new[] { R(1.77, 0, 0, 0.13, 0.13, 0.13, 0), R(1.9, 0, 0, 0.245, 0.245, 0.245, 0) }); m.Loft(6, 0xDF9A2AF0u, new[] { R(1.9, 0, 0, 0.24, 0.24, 0.24, 0), R(1.98, 0, 0, 0.04, 0.04, 0.04, 0) }); } else if (w.Load == 2) m.Loft(6, 0x2A6FB548u, new[] { R(1.77, 0, 0, 0.11, 0.11, 0.11, 0), R(2.05, 0, 0, 0.15, 0.15, 0.15, 0), R(2.03, 0, 0, 0.01, 0.01, 0.01, 0) });
            else if (w.Load == 3) m.Loft(6, 0xD9CDB2F0u, new[] { R(1.77, 0, 0, 0.17, 0.09, 0.09, 0), R(1.89, 0, 0, 0.33, 0.185, 0.185, 0), R(2.0, 0, 0, 0.12, 0.06, 0.06, 0) }); else if (w.Load == 4) m.Loft(4, w.Wear == 1 ? 0x8E2F2BE0u : 0x2C3B4CE0u, new[] { R(1.4, 0, -0.17, 0.13, 0.05, 0.07, 0), R(1.0, 0, -0.17, 0.14, 0.05, 0.11, 0) }); return m.M;
        }

        static Ring[] Male(Who w)
        {
            double hem = w.Wear == 3 ? 0.96 : w.Tucked ? 1.0 : 0.87, o = w.Tucked ? -0.004 : 0.008;
            return new[] { R(1.462, 0, -0.004, 0.066, 0.062, 0.062, 0), R(1.445, 0, -0.004, 0.1, 0.074, 0.078, 2), R(1.425, 0, -0.004, 0.146, 0.086, 0.094), R(1.4, 0, -0.002, 0.18, 0.096, 0.104, 2), R(1.37, 0, 0, 0.194, 0.108, 0.114, 0), R(1.3, 0, 0, 0.187, 0.126, 0.12, 1), R(1.2, 0, 0, 0.175 + o * 0.5, 0.124, 0.112, 1), R(1.09, 0, 0, 0.16 + o, 0.114 + o, 0.106 + o, 0), R(Math.Max(1.0, hem) + 0.001, 0, 0, 0.163 + o, 0.112 + o, 0.118 + o, 2), R(hem, 0, 0, 0.176 + o * 1.4, 0.118 + o * 1.4, 0.138 + o * 1.4, 0) };
        }
        static Ring[] Female(Who w)
        {
            double hem = w.Wear == 5 || w.Wear == 6 || w.Wear == 4 || w.Wear == 7 ? 1.045 : 0.84, o = w.Wear == 7 ? 0.012 : 0;
            return new[] { R(1.45, 0, -0.004, 0.06, 0.056, 0.058, 0), R(1.435, 0, -0.004, 0.09, 0.066, 0.07, 2), R(1.41, 0, -0.004, 0.13, 0.078, 0.084), R(1.385, 0, -0.002, 0.156, 0.088, 0.092, 2), R(1.35, 0, 0, 0.166, 0.1, 0.1, 0), R(1.29, 0, 0, 0.16, 0.132, 0.106, 1), R(1.24, 0, 0, 0.155, 0.138, 0.102, 1), R(1.17, 0, 0, 0.142 + o, 0.112 + o, 0.096 + o, 2), R(1.09, 0, 0, 0.136 + o, 0.1 + o, 0.1 + o, 0), R(Math.Max(1.001, hem + 0.001), 0, 0, 0.144 + o, 0.104 + o, 0.112 + o, 1), R(hem, 0, 0, hem < 0.9 ? 0.19 : 0.144 + o, hem < 0.9 ? 0.122 : 0.104 + o, hem < 0.9 ? 0.152 : 0.112 + o, 0) };
        }

        static void Top(Maker m, Who w, Ring[] body)
        {
            bool print = w.Wear == 5; m.Limb = Body; m.Cloth = print ? w.Cloth : w.Woman ? Plain : w.Cloth; uint c = print ? 0xFFFFFFF0u : w.Top; double low = body[body.Length - 1].Z; var folds = Folds(1.1, 0.13, 0.0035, w.Top % 7);
            m.Loft(m.Seg(26, 12, 6), m.Detail == 0 && print ? Flat(w.Cloth) : c, body, print ? 3 : w.Cloth == Check ? 3 : 2, w.Cloth == Check ? 3.2 : print ? 3 : 2, 2.3, (a, z) => folds(a, z) + (z < low + 0.01 && !w.Tucked && w.Wear < 3 ? 0.006 * Math.Sin(a * 5) : 0), (a, z, q) => Dark(q, 1 - 0.22 * Near(Math.Abs(Math.Sin(a)), 1, 0.25) * Near(z, 1.24, 0.13)), smooth: true);
            if (m.Detail == 0) return; m.Cloth = Plain; uint seam = Dark(c, 0.78), light = Dark(c, 1.12);
            if (w.Wear == 0 || w.Wear == 2)
            {   // collar, open at the neck, with buttons below it
                bool polo = w.Wear == 2; uint collar = polo ? Dark(w.Top, 0.72) : w.Cloth == Check ? Dark(w.Top, 0.82) : light; if (m.Detail == 2) { m.Cloth = None; m.Sewn(body, 0, 1.455, 0, 1.35, 0.085, w.Skin, 0.005, 6, 0.006); m.Cloth = Plain; m.Sewn(body, 0.012, 1.375, 0.012, polo ? 1.24 : low + 0.01, 0.026, polo ? collar : light, 0.0045, 9); m.Sewn(body, -0.002, 1.375, -0.002, polo ? 1.24 : low + 0.01, 0.003, seam, 0.0055, 9); for (int i = 0; i < (polo ? 2 : 6); i++) { double z = 1.35 - i * 0.075; m.Sewn(body, 0.012, z, 0.012, z - 0.011, 0.011, 0xD9D2C2A0u, 0.007, 1); } }
                m.Loft(m.Seg(20, 9, 6), collar, new[] { R(1.435, 0, 0.002, 0.081, 0.092, 0.074, 0), R(1.462, 0, 0, 0.075, 0.08, 0.072, 1), R(1.487, 0, 0, 0.066, 0.062, 0.07, 0), R(1.47, 0, 0, 0.06, 0.055, 0.064, 2) }, hole: (a, z) => Math.Abs(a) < (z < 1.462 ? 0.36 : 0.5));
                if (!polo && m.Detail == 2) { m.Sewn(body, 0.09, 1.31, 0.09, 1.215, 0.078, Dark(c, w.Cloth == Check ? 0.86 : 0.94), 0.009, 3); m.Sewn(body, 0.09, 1.31, 0.09, 1.3, 0.078, seam, 0.0105, 1); }
            }
            else if (w.Wear == 1 && m.Detail == 2) { m.Loft(20, seam, new[] { R(1.444, 0, 0, 0.076, 0.074, 0.07, 0), R(1.458, 0, 0, 0.07, 0.066, 0.067, 0) }); uint band = w.Top >> 24 > 0x90 ? 0x26303FF0u : 0xE3DCCBF0u; m.Loft(26, band, new[] { R(1.292, 0, 0, 0.1905, 0.13, 0.1245, 0), R(1.236, 0, 0, 0.1845, 0.13, 0.1205, 0) }, square: 2.3); }
            else if (w.Wear == 3 && m.Detail == 2) { m.Sewn(body, 0, 1.45, 0, 1.14, 0.03, 0xD8C89AF0u, 0.004, 7); m.Loft(20, 0xD8C89AF0u, new[] { R(1.45, 0, 0, 0.074, 0.07, 0.069, 0), R(1.478, 0, 0, 0.062, 0.06, 0.066, 0) }); for (int i = 0; i < 4; i++) m.Sewn(body, 0, 1.42 - i * 0.07, 0, 1.41 - i * 0.07, 0.01, 0xF2EEE4B0u, 0.007, 1); }
            else if (w.Woman && w.Wear != 7 && m.Detail == 2) { m.Cloth = None; m.Sewn(body, 0, 1.452, 0, 1.365, 0.12, w.Skin, 0.005, 6, 0.03); m.Cloth = Plain; if (w.Head != 3) for (int i = 0; i < 9; i++) { double a = -1.2 + i * 0.3; m.Ball(Math.Sin(a) * 0.066, 0.045 + Math.Cos(a) * 0.035, 1.452 - Math.Cos(a) * 0.045, 0.007, 0.007, 0.007, i % 2 == 0 ? 0xD8A83E50u : 0xB8342CF0u, 6, 4); } }
            if (w.Wear == 5 || w.Wear == 6) { m.Cloth = Plain; m.Loft(m.Seg(26, 10, 6), w.Wear == 5 ? 0x2A2224F0u : 0x2B1B16A0u, new[] { R(1.115, 0, 0, 0.143, 0.108, 0.106, 0), R(1.075, 0, 0, 0.144, 0.11, 0.108, 0) }); }
        }
        static void Trousers(Maker m, Who w, Ring[] body)
        {
            bool jeans = (w.Legs >> 8 & 0xFF) > (w.Legs >> 24) + 40; m.Cloth = jeans ? Denim : Plain; m.Limb = Body; double k = w.Woman ? 1.04 : 1;
            var pelvis = new[] { R(1.03, 0, 0, 0.158 * k, 0.11, 0.115, 0), R(0.95, 0, 0, 0.17 * k, 0.112, 0.133, 1), R(0.87, 0, 0, 0.167 * k, 0.098, 0.12, 0), R(0.81, 0, 0, 0.13, 0.08, 0.1, 1), R(0.785, 0, 0, 0.05, 0.05, 0.06, 0) }; m.Loft(m.Seg(24, 10, 6), w.Legs, pelvis, 3, 4);
            if (w.Tucked && m.Detail > 0) { m.Loft(m.Seg(26, 10, 6), Leather, new[] { R(1.03, 0, 0, 0.166, 0.119, 0.123, 0), R(0.992, 0, 0, 0.17, 0.121, 0.127, 0) }); if (m.Detail == 2) { m.Sewn(new[] { R(1.04, 0, 0, 0.168, 0.12, 0.12), R(0.98, 0, 0, 0.168, 0.12, 0.12) }, 0, 1.031, 0, 0.991, 0.05, 0xC9B06A06u, 0.006, 2); m.Sewn(pelvis, 0, 0.985, 0, 0.87, 0.004, Dark(w.Legs, 0.6), 0.004, 4); } }
            for (int s = -1; s <= 1; s += 2)
            {
                m.Limb = s < 0 ? LegL : LegL + 1; var folds = Folds(0.5, 0.07, 0.004, s + 2); var ankle = Folds(0.1, 0.07, 0.005, s); double slim = w.Woman ? -0.008 : 0;
                m.Loft(m.Seg(16, 8, 4), w.Legs, new[] { R(0.97, s * 0.078, 0, 0.076, 0.085, 0.1, 0), R(0.86, s * 0.089, 0, 0.087, 0.096, 0.11, 0), R(0.7, s * 0.092, 0.004, 0.081, 0.092, 0.092), R(0.52, s * 0.094, 0.008, 0.066, 0.074, 0.07, 0), R(0.46, s * 0.095, 0.004, 0.063, 0.068, 0.07, 2), R(0.32, s * 0.096, -0.008, 0.06 + slim, 0.062, 0.075), R(0.13, s * 0.097, -0.006, 0.057 + slim, 0.066, 0.064), R(0.045, s * 0.097, -0.002, 0.06 + slim, 0.076, 0.066, 0) }, 3, 4, 2.2, (a, z) => folds(a, z) + ankle(a, z), (a, z, c) => Dark(c, (1 - 0.2 * Near(Math.Sin(a) * s, -1, 0.6) * Near(z, 0.8, 0.2)) * (jeans ? 1 + 0.16 * Math.Max(0, Math.Cos(a)) * Near(z, 0.66, 0.16) : 1 + 0.07 * Near(a, 0, 0.18))), smooth: true);
            }
        }

        static void Skirted(Maker m, Who w)
        {
            m.Limb = Skirt; bool wrap = w.Wear == 4, dress = w.Wear == 5; double flare = dress ? 0.055 : wrap ? 0.006 : 0.02, hem = wrap ? 0.11 : dress ? 0.3 : 0.4; m.Cloth = wrap || dress ? w.Cloth : Plain; uint c = wrap || dress ? 0xFFFFFFF0u : w.Legs; double y = wrap ? 0.008 : 0;
            var r = new[] { R(1.085, 0, 0, 0.143, 0.108, 0.109, 0), R(1.02, 0, 0, 0.161, 0.116, 0.13, 1), R(0.94, 0, 0, 0.182, 0.122, 0.156, 0), R(0.84, 0, 0, 0.19 + flare * 0.15, 0.125, 0.156, 1), R(0.68, 0, y, 0.186 + flare * 0.4, 0.128 + flare * 0.3, 0.14 + flare * 0.4, 0), R((0.68 + hem) / 2, 0, y, 0.176 + flare * 0.75, 0.124 + flare * 0.7, 0.132 + flare * 0.7), R(hem, 0, y, 0.176 + flare * 1.2, 0.126 + flare * 1.1, 0.134 + flare * 1.1, 0) };
            m.Loft(m.Seg(30, 14, 6), m.Detail == 0 && (wrap || dress) ? Flat(w.Cloth) : c, r, wrap ? 2 : dress ? 4 : 2, wrap ? -1 : 3.2, 2.2, (a, z) => { double t = Math.Max(0, 0.95 - z); return Math.Sin(a * (dress ? 9 : 6) + 0.6) * t * (dress ? 0.022 : 0.009); }, (a, z, q) => Dark(q, 1 + 0.1 * Math.Sin(a * (dress ? 9 : 6) + 0.6) * Math.Min(1, Math.Max(0, 1 - z) * 2)), smooth: true);
            if (wrap && m.Detail == 2) { m.Cloth = w.Cloth; m.Cloth = None; m.Sewn(r, 0.06, 1.08, 0.03, 0.12, 0.007, 0x2A2020F0u, 0.012, 14); }
            for (int s = -1; s <= 1; s += 2) { m.Cloth = None; m.Limb = s < 0 ? UnderL : UnderL + 1; m.Loft(m.Seg(12, 6, 3), w.Skin, new[] { R(0.52, s * 0.075, 0.004, 0.052, 0.056, 0.054, 0), R(0.42, s * 0.076, -0.004, 0.047, 0.047, 0.054), R(0.32, s * 0.077, -0.01, 0.047, 0.044, 0.06), R(0.18, s * 0.078, -0.008, 0.035, 0.036, 0.04), R(0.07, s * 0.079, -0.004, 0.032, 0.036, 0.04, 0) }, smooth: true); }
        }

        static void Robe(Maker m, Who w, Ring[] body)
        {
            m.Limb = Skirt; m.Cloth = Plain; double wide = w.Woman ? 0.006 : 0; var top = body[body.Length - 1];
            m.Loft(m.Seg(30, 14, 6), w.Top, new[] { R(top.Z + 0.035, 0, 0, top.W + 0.001, top.F + 0.001, top.B, 0), R(0.9, 0, 0, 0.188, 0.126, 0.15, 0), R(0.7, 0, 0, 0.198 + wide, 0.136, 0.15), R(0.45, 0, 0, 0.206 + wide * 2, 0.146, 0.156), R(0.1, 0, 0, 0.215 + wide * 4, 0.16, 0.168, 0) }, 2, 2, 2.2, (a, z) => Math.Sin(a * 7 + 0.4) * Math.Max(0, 0.95 - z) * 0.018, (a, z, q) => Dark(q, 1 + 0.12 * Math.Sin(a * 7 + 0.4) * Math.Min(1, Math.Max(0, 1 - z) * 2)), smooth: true);
        }

        /// <summary>The arm hangs at first; a joint can bend it for holding something. s is -1 for the left.</summary>
        static void Arm(Maker m, Who w, int s)
        {
            double x = s * (w.Woman ? 0.158 : 0.181), k = w.Woman ? 0.86 : 1, top = w.Woman ? 1.355 : 1.375; bool head = w.Load >= 1 && w.Load <= 3 && s > 0, phone = w.Load == 6 && s > 0, bag = w.Load == 5 && s < 0, held = head || phone || bag; m.Limb = held ? Holding : s < 0 ? ArmL : ArmL + 1;
            if (head) m.Pose = p => Joint(Joint(p, x, top - 0.28, 0.05, s, 1.08), x, top, 0.12, s, 2.3); else if (phone) m.Pose = p => Joint(Joint(p, x, top - 0.28, 1.75, s, -0.3), x, top, 0.35, s, 0.05); else if (bag) m.Pose = p => Joint(Joint(p, x, top - 0.28, 1.5, s, -0.2), x, top, 0.1, s, 0.1);
            bool print = w.Wear == 5, longs = w.Long || w.Wear == 3; m.Cloth = print ? w.Cloth : w.Woman ? Plain : w.Cloth; uint sleeve = print ? 0xFFFFFFF0u : w.Top; double puff = w.Wear == 5 ? 0.014 : w.Wear == 3 || w.Wear == 7 ? 0.012 : 0; var folds = Folds(top - 0.27, 0.08, longs ? 0.0035 : 0.001, s); int seg = m.Seg(14, 7, 4); if (m.Detail == 0 && print) sleeve = Flat(w.Cloth);
            var r = longs ? new[] { R(top + 0.026, x - s * 0.045, 0, 0.022, 0.034, 0.036, 0), R(top + 0.016, x - s * 0.014, 0, 0.046 * k, 0.052 * k, 0.055 * k, 1), R(top - 0.01, x, 0, 0.058 * k, 0.066 * k, 0.068 * k, 0), R(top - 0.12, x + s * 0.012, 0, 0.056 * k + puff, 0.06 * k + puff, 0.06 * k + puff), R(top - 0.28, x + s * 0.022, 0, 0.049 * k + puff, 0.053 * k + puff, 0.053 * k + puff, 0), R(top - 0.4, x + s * 0.03, 0.002, 0.045 * k + puff * 1.4, 0.048 * k + puff * 1.4, 0.048 * k + puff * 1.4), R(top - 0.505, x + s * 0.034, 0.004, 0.036 * k + puff * 1.8, 0.04 * k + puff * 1.8, 0.04 * k + puff * 1.8, 0), R(top - 0.525, x + s * 0.034, 0.004, 0.035 * k + puff * 1.6, 0.039 * k + puff * 1.6, 0.039 * k + puff * 1.6, 2) }
                : new[] { R(top + 0.026, x - s * 0.045, 0, 0.022, 0.034, 0.036, 0), R(top + 0.016, x - s * 0.014, 0, 0.046 * k, 0.052 * k, 0.055 * k, 1), R(top - 0.01, x, 0, 0.058 * k + puff, 0.066 * k + puff, 0.068 * k + puff, 0), R(top - 0.12, x + s * 0.012, 0, 0.059 * k + puff, 0.064 * k + puff, 0.064 * k + puff), R(top - 0.215, x + s * 0.02, 0, 0.06 * k + puff * 0.4, 0.064 * k + puff * 0.4, 0.064 * k + puff * 0.4, 0) };
            m.Loft(seg, sleeve, r, print ? 1.5 : w.Cloth == Check ? 1 : 1, w.Cloth == Check ? 3.2 : 3, 2.1, folds, (a, z, q) => Dark(q, (1 - 0.2 * Near(Math.Sin(a) * s, -1, 0.7) * Near(z, 1.24, 0.12)) * (z < r[r.Length - 1].Z + 0.004 ? 0.82 : 1)), smooth: true);
            m.Cloth = None; double e = top - 0.28, sx = x + s * 0.022; if (!longs) m.Loft(seg, w.Skin, new[] { R(top - 0.15, x + s * 0.014, 0, 0.043 * k, 0.047 * k, 0.047 * k, 0), R(e + 0.03, sx, 0, 0.037 * k, 0.041 * k, 0.041 * k), R(e - 0.02, sx, 0, 0.036 * k, 0.038 * k, 0.041 * k, 2), R(e - 0.07, x + s * 0.026, 0.002, 0.039 * k, 0.042 * k, 0.041 * k), R(e - 0.17, x + s * 0.032, 0.004, 0.03 * k, 0.034 * k, 0.034 * k), R(e - 0.24, x + s * 0.034, 0.005, 0.022 * k, 0.029 * k, 0.029 * k, 0) }, smooth: true);
            double hz = e - 0.235, hx = x + s * 0.034; m.Loft(m.Seg(10, 5, 3), w.Skin, new[] { R(hz + 0.01, hx, 0.005, 0.021 * k, 0.028 * k, 0.028 * k, 0), R(hz - 0.03, hx, 0.008, 0.019 * k, 0.038 * k, 0.034 * k, 1), R(hz - 0.075, hx - s * 0.002, 0.01, 0.018 * k, 0.04 * k, 0.036 * k, 2), R(hz - 0.12, hx - s * 0.008, 0.012, 0.016 * k, 0.034 * k, 0.032 * k), R(hz - 0.165, hx - s * 0.016, 0.013, 0.011 * k, 0.022 * k, 0.022 * k), R(hz - 0.18, hx - s * 0.019, 0.013, 0.003, 0.006, 0.006, 0) });
            if (m.Detail == 2)
            {
                m.Loft(8, w.Skin, new[] { R(hz - 0.015, hx - s * 0.004, 0.034, 0.012, 0.012, 0.014, 0), R(hz - 0.055, hx - s * 0.012, 0.051, 0.011, 0.011, 0.012, 0), R(hz - 0.09, hx - s * 0.018, 0.056, 0.009, 0.009, 0.01, 0), R(hz - 0.1, hx - s * 0.019, 0.056, 0.002, 0.002, 0.002, 0) }); if (s < 0 && !w.Woman) { m.Loft(12, 0x2A2A2C60u, new[] { R(hz + 0.03, hx, 0.005, 0.026, 0.034, 0.034, 0), R(hz + 0.012, hx, 0.005, 0.026, 0.034, 0.034, 0) }); m.Ball(hx + s * 0.026, 0.005, hz + 0.021, 0.006, 0.018, 0.018, 0xC8CCD006u, 10, 4); } else if (w.Woman) m.Loft(12, 0xD2A64240u, new[] { R(hz + 0.026, hx, 0.005, 0.025, 0.032, 0.032, 0), R(hz + 0.018, hx, 0.005, 0.025, 0.032, 0.032, 0) });
            }
            if (phone && m.Detail > 0) { m.Loft(4, 0x15171B30u, new[] { R(hz - 0.03, hx - s * 0.03, 0.02, 0.006, 0.05, 0.05, 0), R(hz - 0.17, hx - s * 0.03, 0.02, 0.006, 0.05, 0.05, 0) }); } m.Pose = null;
        }
        /// <summary>Turns what lies below a joint: forward by one angle and out to the side by another.</summary>
        static double[] Joint(double[] p, double x, double z, double forward, int s, double side)
        {
            double t = Math.Max(0, Math.Min(1, (z + 0.03 - p[2]) / 0.06)); if (t <= 0) return p; double a = forward * t, b = side * t * s, dx = p[0] - x, dy = p[1], dz = p[2] - z, c = Math.Cos(a), n = Math.Sin(a), y1 = dy * c - dz * n, z1 = dy * n + dz * c; c = Math.Cos(b); n = Math.Sin(b); return new[] { x + dx * c - z1 * n, y1, z + dx * n + z1 * c };
        }

        static void Feet(Maker m, Who w)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                bool under = w.Wear >= 3 && w.Wear <= 7; m.Limb = (under ? UnderL : LegL) + (s < 0 ? 0 : 1); m.Cloth = None; double x = s * (w.Woman && w.Wear != 8 ? 0.08 : 0.1), k = w.Woman ? 0.88 : 1; int seg = m.Seg(16, 7, 4); uint sole = w.Sandals ? w.Shoe : w.Shoe >> 24 > 0x90 ? 0xF0F0ECC0u : 0x141312C0u;
                m.Loft(seg, sole, new[] { R(0.024, x, 0.02, 0.047 * k, 0.155 * k, 0.095 * k, 0), R(0.0, x, 0.02, 0.046 * k, 0.152 * k, 0.093 * k, 0) }, square: 2.7); if (m.Detail == 0 && w.Sandals) { m.Loft(seg, w.Skin, new[] { R(0.09, x, -0.004, 0.033, 0.035, 0.04, 0), R(0.02, x, 0.015, 0.042, 0.13, 0.07, 0) }); continue; }
                if (w.Sandals)
                {
                    m.Loft(seg, w.Skin, new[] { R(0.12, x, -0.006, 0.032 * k, 0.036 * k, 0.04 * k, 0), R(0.085, x, -0.004, 0.035 * k, 0.052 * k, 0.048 * k), R(0.058, x, 0.006, 0.039 * k, 0.1 * k, 0.062 * k), R(0.022, x, 0.015, 0.042 * k, 0.142 * k, 0.076 * k, 0) }, square: 2.5);
                    if (m.Detail == 2) for (int q = -1; q <= 1; q += 2) for (int i = 0; i < 4; i++) { double t = i / 4.0, y = 0.12 - t * 0.075; m.Ball(x + q * (0.006 + t * 0.034) * k, y * k, 0.047 + Math.Sin(t * 2.6) * 0.016, 0.009, 0.014, 0.006, Dark(w.Shoe, 0.8), 6, 4); }
                }
                else { m.Loft(seg, w.Shoe, new[] { R(0.115, x, -0.004, 0.037 * k, 0.04, 0.046, 0), R(0.088, x, -0.002, 0.041 * k, 0.066, 0.06), R(0.062, x, 0.008, 0.045 * k, 0.118 * k, 0.08), R(0.022, x, 0.02, 0.046 * k, 0.15 * k, 0.092 * k, 0) }, square: 2.6); if (m.Detail == 2) for (int i = 0; i < 3; i++) m.Ball(x, 0.052 + i * 0.022, 0.09 - i * 0.012, 0.02, 0.004, 0.004, Dark(sole, 0.9), 6, 4); }
            }
        }

        static void Neck(Maker m, Who w) { m.Limb = Body; m.Cloth = None; double k = w.Woman ? 0.88 : 1; m.Loft(m.Seg(14, 7, 4), w.Skin, new[] { R(1.55, 0, 0.004, 0.05 * k, 0.045 * k, 0.055 * k, 0), R(1.5, 0, 0.002, 0.052 * k, 0.05 * k, 0.057 * k), R(1.45, 0, -0.002, 0.06 * k, 0.055 * k, 0.06 * k, 0), R(1.425, 0, -0.004, 0.085, 0.066, 0.066, 2) }, paint: (a, z, c) => Dark(c, z > 1.52 ? 0.72 : 0.9)); }

        /// <summary>A face with brow, eyes, nose, lips, cheeks, chin and ears; hair, or what they wear on the head.</summary>
        static void Head(Maker m, Who w)
        {
            m.Limb = Body; m.Cloth = None; const double c = 1.5, y0 = 0.018; int d = m.Detail; double lady = w.Woman ? 1 : 0; uint lips = Mix(w.Skin, w.Woman ? 0x9A3A3AA0u : 0x7A3E38A0u, w.Woman ? 0.6 : 0.4), hair = HairBlack; bool own = w.Head == 0 && !w.Bald || w.Head == 4 || w.Head == 5;
            var r = new[] { R(c + 0.238, 0, y0 - 0.012, 0.004, 0.004, 0.004, 0), R(c + 0.231, 0, y0 - 0.012, 0.032, 0.036, 0.042, 2), R(c + 0.215, 0, y0 - 0.008, 0.055, 0.062, 0.07, 1), R(c + 0.196, 0, y0 - 0.004, 0.067, 0.078, 0.085, 2), R(c + 0.176, 0, y0, 0.0735, 0.0865, 0.094, 0), R(c + 0.158, 0, y0, 0.0755, 0.0905, 0.098, 2), R(c + 0.147, 0, y0, 0.0757, 0.0905, 0.099, 2), R(c + 0.138, 0, y0, 0.0755, 0.088, 0.0985, 1), R(c + 0.129, 0, y0, 0.075, 0.0865, 0.0975, 2), R(c + 0.12, 0, y0, 0.0745, 0.0865, 0.096, 2), R(c + 0.108, 0, y0, 0.0735, 0.0875, 0.092, 2), R(c + 0.096, 0, y0, 0.0715, 0.0885, 0.087, 0), R(c + 0.085, 0, y0, 0.069, 0.0885, 0.081, 2), R(c + 0.076, 0, y0, 0.067, 0.089, 0.075, 2), R(c + 0.068, 0, y0, 0.0655, 0.0885, 0.07, 2), R(c + 0.061, 0, y0, 0.0635, 0.0885, 0.066, 2), R(c + 0.052, 0, y0, 0.0615, 0.087, 0.06, 1), R(c + 0.04, 0, y0, 0.0575, 0.0855, 0.053, 2), R(c + 0.026, 0, y0, 0.0515 - lady * 0.004, 0.0865, 0.045, 2), R(c + 0.012, 0, y0, 0.043 - lady * 0.004, 0.084, 0.036, 0), R(c + 0.001, 0, y0, 0.032, 0.073, 0.03, 2), R(c - 0.006, 0, y0, 0.015, 0.045, 0.02, 0) };
            bool Haired(double a, double z) { double q = Math.Abs(a), line = q < 0.75 ? c + 0.186 - lady * 0.004 : q < 1.2 ? c + 0.186 - (q - 0.75) / 0.45 * 0.075 : q < 1.75 ? c + 0.1 + (q > 1.45 ? 0.03 : 0) : c + 0.035; return z > line; }
            double Shape(double a, double z)
            {   // how far each spot sticks out or in, in metres
                double h = z - c, x = Math.Sin(a) * 0.075, q = Math.Abs(x); if (Math.Abs(a) > 1.5) return own && Haired(a, z) ? 0.011 : 0; double o = 0;
                o += (0.0225 - lady * 0.003) * Math.Exp(-Math.Pow(q / (0.0095 + 0.009 * Near(h, 0.094, 0.012)), 2)) * (h > 0.1 ? Math.Max(0, 1 - (h - 0.1) / 0.05) : Near(h, 0.1, 0.0095)); // nose
                o -= 0.0085 * Near(q, 0.03, 0.013) * Near(h, 0.13, 0.012); o += (0.0045 - lady * 0.002) * Near(q, 0.026, 0.026) * Near(h, 0.152, 0.009); // eye sockets, brow
                o += 0.0075 * Near(x, 0, 0.021) * (Near(h, 0.0745, 0.0062) + 1.05 * Near(h, 0.0585, 0.0062)); o -= 0.004 * Near(x, 0, 0.022) * Near(h, 0.0665, 0.0028); // lips and the line between them
                o += 0.004 * Near(q, 0.045, 0.018) * Near(h, 0.098, 0.018); o -= 0.003 * Near(x, 0, 0.025) * Near(h, 0.045, 0.006); o += 0.003 * Near(x, 0, 0.018) * Near(h, 0.02, 0.014); if (own && Haired(a, z)) o += 0.009; return o;
            }
            uint Colour(double a, double z, uint skin)
            {
                double h = z - c, x = Math.Sin(a) * 0.075, q = Math.Abs(x); bool front = Math.Abs(a) < 1.5; if (own && Haired(a, z)) return hair; if (w.Bald && Haired(a, z)) return Mix(skin, hair, 0.35); if (!front) return Dark(skin, h < 0.03 ? 0.8 : 1);
                if (d > 0 && q < 0.0235 && Math.Abs(h - 0.0665) < 0.0125 - q * 0.28) return Math.Abs(h - 0.0665) < 0.0022 ? Dark(lips, 0.45) : lips; uint o = Dark(skin, (1 - 0.3 * Near(q, 0.03, 0.017) * Near(h, 0.132, 0.013)) * (1 - 0.35 * Near(q, 0.007, 0.006) * Near(h, 0.0885, 0.004)) * (h < 0.005 ? 0.75 : 1) * (1 + 0.1 * Near(q, 0.045, 0.02) * Near(h, 0.1, 0.02) + 0.08 * Near(x, 0, 0.01) * Near(h, 0.11, 0.02)));
                if (w.Beard && (h < 0.055 && h > -0.01 || q > 0.026 && h < 0.09 || h > 0.079 && h < 0.0875 && q < 0.028)) o = Mix(o, hair, 0.8); else if (!w.Woman && h < 0.06) o = Mix(o, hair, 0.12); return o;
            }
            // more points in front, where the face is
            m.Loft(m.Seg(40, 14, 6), w.Skin, r, square: 2.12, puff: Shape, paint: Colour, face: true);
            if (d == 2) for (int s = -1; s <= 1; s += 2)
            {
                m.Ball(s * 0.0305, y0 + 0.0665, c + 0.1305, 0.0125, 0.0125, 0.0105, 0xE9E3DA50u, 12, 8); m.Ball(s * 0.0302, y0 + 0.0748, c + 0.1303, 0.0056, 0.0052, 0.0056, 0x1A0F0A20u, 10, 6); // the eye
                for (int i = 0; i < 6; i++) { double t = i / 5.0, bx = s * (0.0135 + t * 0.032); m.Ball(bx, y0 + 0.0915 - t * t * 0.0165, c + 0.1505 + Math.Sin(t * 2.4) * 0.005 - t * 0.002, 0.0055, 0.003, (w.Woman ? 0.0017 : 0.0028) * (1.25 - t * 0.6), 0x1C1512F0u, 6, 4); }
                m.Loft(12, w.Skin, new[] { R(c + 0.143, s * 0.03, y0 + 0.068, 0.0125, 0.0115, 0.01, 0), R(c + 0.1375, s * 0.0303, y0 + 0.068, 0.0138, 0.0142, 0.01, 0), R(c + 0.1345, s * 0.0303, y0 + 0.068, 0.0136, 0.0145, 0.01, 0), R(c + 0.1343, s * 0.0303, y0 + 0.068, 0.012, 0.012, 0.01, 0) }, paint: (a, z, q) => z < c + 0.135 ? 0x1A1210E0u : Dark(q, 0.86)); // the upper lid
                if (w.Head != 3) { m.Ball(s * 0.079, y0 - 0.006, c + 0.112, 0.009, 0.017, 0.03, w.Skin, 10, 6); m.Ball(s * 0.084, y0 - 0.002, c + 0.114, 0.0055, 0.009, 0.017, Dark(w.Skin, 0.7), 8, 5); if (w.Woman) m.Ball(s * 0.084, y0 - 0.002, c + 0.074, 0.004, 0.004, 0.012, 0xD8A83E40u, 6, 5); }
            }
            Ring[] Cap(double lift, double low, double high, double wide) => new[] { R(c + high, 0, y0 - 0.012, 0.004, 0.004, 0.004, 0), R(c + high - 0.004, 0, y0 - 0.01, 0.045 + lift, 0.055 + lift, 0.06 + lift, 1), R(c + high - 0.022, 0, y0 - 0.006, 0.066 + lift, 0.078 + lift, 0.085 + lift, 0), R(c + low, 0, y0 - 0.002, 0.0755 + wide, 0.0905 + wide, 0.099 + wide, 0) };
            if (w.Head == 1) { m.Cloth = Plain; m.Loft(m.Seg(24, 10, 6), 0xECE6D8F0u, new[] { R(c + 0.258, 0, y0 - 0.004, 0.004, 0.004, 0.004, 0), R(c + 0.256, 0, y0 - 0.004, 0.066, 0.077, 0.082, 0), R(c + 0.25, 0, y0 - 0.003, 0.0735, 0.085, 0.092, 2), R(c + 0.176, 0, y0 - 0.001, 0.0785, 0.092, 0.1, 0) }, square: 2); if (d == 2) for (int k = 0; k < 2; k++) for (int i = 0; i < 18; i++) { double a = i * Math.PI / 9 + k * 0.17; m.Ball(Math.Sin(a) * 0.0785, y0 - 0.003 + Math.Cos(a) * (Math.Cos(a) > 0 ? 0.0905 : 0.0975), c + 0.192 + k * 0.034, 0.004, 0.004, 0.011, 0xB98F3EF0u, 4, 3); } }
            else if (w.Head == 2) { m.Cloth = Plain; uint cap = Dark(w.Top, 0.62); m.Loft(m.Seg(24, 10, 6), cap, Cap(0.007, 0.168, 0.25, 0.0085), square: 2); if (d > 0) m.Loft(m.Seg(20, 8, 6), Dark(cap, 0.85), new[] { R(c + 0.176, 0, y0 + 0.05, 0.062, 0.055, 0.02, 0), R(c + 0.168, 0, y0 + 0.055, 0.07, 0.115, 0.02, 0), R(c + 0.164, 0, y0 + 0.055, 0.069, 0.112, 0.02, 0) }); }
            else if (w.Head == 3)
            {   // a cloth over head and shoulders that leaves the face free
                bool kanga = w.Wear == 4; m.Cloth = kanga ? w.Cloth : Plain; uint col = kanga ? d == 0 ? Flat(w.Cloth) : 0xFFFFFFF0u : Dark(w.Top, 1.25); double o = kanga ? 0.012 : 0.004;
                m.Loft(m.Seg(34, 16, 8), col, new[] { R(c + 0.25, 0, y0 - 0.014, 0.004, 0.004, 0.004, 0), R(c + 0.245, 0, y0 - 0.013, 0.036, 0.042, 0.05, 2), R(c + 0.226, 0, y0 - 0.01, 0.062, 0.07, 0.08, 1), R(c + 0.19, 0, y0 - 0.004, 0.0785, 0.092, 0.102, 0), R(c + 0.166, 0, y0 - 0.002, 0.083, 0.098, 0.108, 2), R(c + 0.13, 0, y0, 0.085, 0.09, 0.11, 1), R(c + 0.08, 0, y0, 0.082, 0.09, 0.106, 2), R(c + 0.03, 0, y0, 0.076, 0.1, 0.1, 0), R(c + 0.004, 0, y0, 0.074, 0.105, 0.096, 1), R(c - 0.03, 0, y0 - 0.002, 0.082, 0.094, 0.09, 1), R(c - 0.06, 0, -0.002, 0.112 + o, 0.1, 0.1, 0), R(c - 0.1, 0, 0, 0.17 + o, 0.12, 0.124, 1), R(c - 0.18, 0, 0, 0.2 + o * 1.6, 0.146, 0.138, 0), R(c - 0.26 - o * 5, 0, 0, 0.2 + o * 2, 0.158, 0.14, 0) }, kanga ? 3 : 2, kanga ? -1.6 : 2, 2.1, (a, z) => Math.Sin(a * 8 + z * 30) * 0.0035 * Math.Max(0, Math.Min(1, (c + 0.02 - z) * 12)) - (z > c + 0.02 && Math.Abs(a) < 1.1 ? 0.004 : 0), (a, z, q) => Dark(q, (z < c - 0.02 && z > c - 0.05 ? 0.85 : 1) * (1 + 0.1 * Math.Sin(a * 8 + z * 30) * (z < c ? 1 : 0))), (a, z) => Math.Abs(a) < (d == 0 ? 0.9 : 0.82) && z > c + 0.012 && z < c + 0.18, smooth: false);
            }
            else if (w.Head == 4) { m.Cloth = Curls; m.Ball(0, y0 - 0.1, c + 0.2, 0.045, 0.042, 0.043, HairBlack, m.Seg(14, 7, 5), m.Seg(9, 5, 3)); if (d == 2) for (int i = -5; i <= 5; i++) for (int k = 0; k < 9; k++) { double t = k / 8.0 * 1.7 + 0.12, b = i * 0.2 * (1 - Math.Max(0, t - 0.9) * 0.5); m.Ball(Math.Sin(b) * 0.082, y0 - 0.006 + Math.Cos(t + 0.55) * 0.105 * Math.Cos(b * 0.6), c + 0.13 + Math.Sin(t + 0.55) * 0.112 * Math.Cos(b), 0.007, 0.012, 0.009, k % 2 == 0 ? 0x342C28E0u : 0x1C1715E0u, 5, 4); } }
            else if (w.Head == 5) { m.Cloth = Curls; m.Loft(m.Seg(26, 12, 6), 0x3A302BF0u, new[] { R(c + 0.288, 0, y0 - 0.03, 0.004, 0.004, 0.004, 0), R(c + 0.28, 0, y0 - 0.03, 0.055, 0.06, 0.06, 1), R(c + 0.245, 0, y0 - 0.03, 0.1, 0.11, 0.105, 0), R(c + 0.2, 0, y0 - 0.035, 0.122, 0.128, 0.126, 1), R(c + 0.14, 0, y0 - 0.045, 0.125, 0.1, 0.125, 0), R(c + 0.08, 0, y0 - 0.05, 0.11, 0.06, 0.112, 1), R(c + 0.045, 0, y0 - 0.05, 0.08, 0.02, 0.085, 0) }, 4, 9, 2, (a, z) => 0.004 * Math.Sin(a * 13 + z * 160), hole: (a, z) => Math.Abs(a) < 0.95 && z < c + 0.185); }
            else if (w.Head == 6)
            {
                m.Cloth = w.Wear == 4 && w.Load == 1 ? Plain : w.Cloth; uint col = m.Cloth == Plain ? w.Top : d == 0 ? Flat(w.Cloth) : 0xFFFFFFF0u; bool flat = w.Load > 0; m.Loft(m.Seg(26, 12, 6), col, new[] { R(c + (flat ? 0.256 : 0.29), 0, y0 - 0.03, 0.004, 0.004, 0.004, 0), R(c + (flat ? 0.252 : 0.283), 0, y0 - 0.03, 0.05, 0.05, 0.05, 1), R(c + (flat ? 0.232 : 0.25), 0, y0 - 0.02, 0.082, 0.09, 0.095, 0), R(c + 0.2, 0, y0 - 0.008, 0.086, 0.1, 0.108, 1), R(c + 0.165, 0, y0 - 0.002, 0.083, 0.099, 0.108, 0) }, 3, 5, 2.1, (a, z) => 0.004 * Math.Sin(z * 170 + a * 2), (a, z, q) => Dark(q, 1 + 0.12 * Math.Sin(z * 170 + a * 2)));
                if (!flat && d > 0) { m.Ball(0.03, y0 + 0.095, c + 0.21, 0.03, 0.018, 0.024, col, 10, 6); m.Ball(-0.02, y0 + 0.095, c + 0.215, 0.032, 0.018, 0.022, col, 10, 6); }
            }
        }

        static void Carry(Maker m, Who w, Ring[] body)
        {
            m.Limb = Body; int d = m.Detail; const double t = 1.752; if (w.Load >= 1 && w.Load <= 3) { m.Cloth = Plain; m.Loft(m.Seg(18, 8, 5), 0xB8462EF0u, new[] { R(t + 0.03, 0, 0, 0.05, 0.05, 0.05, 1), R(t + 0.02, 0, 0, 0.085, 0.085, 0.085, 0), R(t - 0.012, 0, 0, 0.085, 0.09, 0.09, 0) }); }
            if (w.Load == 1)
            {
                m.Cloth = Basket; m.Loft(m.Seg(26, 12, 6), 0xC99A58F0u, new[] { R(t + 0.025, 0, 0, 0.02, 0.02, 0.02, 0), R(t + 0.026, 0, 0, 0.15, 0.15, 0.15, 0), R(t + 0.08, 0, 0, 0.215, 0.215, 0.215, 1), R(t + 0.15, 0, 0, 0.245, 0.245, 0.245, 0), R(t + 0.155, 0, 0, 0.232, 0.232, 0.232, 1), R(t + 0.12, 0, 0, 0.2, 0.2, 0.2, 0) }, 5, 7, 2); m.Cloth = None;
                uint fruit = w.Wear == 5 ? 0xE27A1E70u : 0xE9B72C70u; if (d == 0) m.Ball(0, 0, t + 0.14, 0.2, 0.2, 0.09, fruit, 6, 3); else for (int i = 0; i < (d == 2 ? 24 : 11); i++) { double q = i * 2.4, far = Math.Sqrt((i + 0.5) / (d == 2 ? 24 : 11)) * 0.185; m.Ball(Math.Cos(q) * far, Math.Sin(q) * far, t + 0.2 - far * far * 1.9, d == 2 ? 0.045 : 0.062, d == 2 ? 0.041 : 0.058, d == 2 ? 0.043 : 0.05, Dark(i % 5 == 0 ? 0x9FAE3A70u : fruit, 0.9 + 0.2 * (i % 3) / 2), m.Seg(9, 5, 4), m.Seg(6, 3, 3)); }
            }
            else if (w.Load == 2) { m.Cloth = None; m.Loft(m.Seg(24, 10, 6), 0x2A6FB548u, new[] { R(t + 0.3, 0, 0, 0.13, 0.13, 0.13, 0), R(t + 0.315, 0, 0, 0.15, 0.15, 0.15, 0), R(t + 0.295, 0, 0, 0.152, 0.152, 0.152, 1), R(t + 0.02, 0, 0, 0.11, 0.11, 0.11, 0), R(t + 0.019, 0, 0, 0.01, 0.01, 0.01, 0) }, square: 2); m.Loft(m.Seg(20, 8, 5), 0x7FA7B818u, new[] { R(t + 0.292, 0, 0, 0.14, 0.14, 0.14, 0), R(t + 0.291, 0, 0, 0.002, 0.002, 0.002, 0) }, square: 2); }
            else if (w.Load == 3) { m.Cloth = Plain; m.Loft(m.Seg(22, 10, 6), 0xD9CDB2F0u, new[] { R(t + 0.255, 0, 0, 0.1, 0.05, 0.05, 0), R(t + 0.24, 0, 0, 0.27, 0.13, 0.13, 1), R(t + 0.15, 0, 0, 0.33, 0.185, 0.185, 0), R(t + 0.06, 0, 0, 0.31, 0.165, 0.165, 1), R(t + 0.018, 0, 0, 0.15, 0.08, 0.08, 0) }, 3, 5, 2.8, (a, z) => 0.006 * Math.Sin(a * 6 + z * 40)); if (d == 2) m.Loft(22, 0x2F7A4AF0u, new[] { R(t + 0.172, 0, 0, 0.336, 0.19, 0.19, 0), R(t + 0.135, 0, 0, 0.336, 0.19, 0.19, 0) }, square: 2.8, puff: (a, z) => 0.006 * Math.Sin(a * 6 + z * 40)); }
            else if (w.Load == 4) { m.Cloth = Plain; uint bag = w.Wear == 1 ? 0x8E2F2BE0u : 0x2C3B4CE0u; m.Loft(m.Seg(18, 8, 5), bag, new[] { R(1.42, 0, -0.16, 0.08, 0.03, 0.05, 0), R(1.4, 0, -0.17, 0.13, 0.06, 0.085, 1), R(1.25, 0, -0.17, 0.148, 0.065, 0.115, 0), R(1.05, 0, -0.17, 0.15, 0.062, 0.125, 0), R(1.0, 0, -0.165, 0.12, 0.04, 0.07, 0) }, 2, 3, 3); if (d == 2) { m.Loft(16, Dark(bag, 0.75), new[] { R(1.2, 0, -0.27, 0.1, 0.03, 0.03, 0), R(1.17, 0, -0.27, 0.11, 0.04, 0.045, 0), R(1.06, 0, -0.275, 0.11, 0.04, 0.045, 0), R(1.04, 0, -0.27, 0.1, 0.03, 0.03, 0) }, square: 3); for (int s = -1; s <= 1; s += 2) { m.Sewn(body, s * 0.1, 1.425, s * 0.125, 1.16, 0.04, Dark(bag, 0.85), 0.012, 8); } } }
            else if (w.Load == 5) { m.Cloth = None; uint bag = w.Wear == 6 ? 0x3A2019A0u : 0xA8632FA0u; const double x = -0.2, y = 0.13; m.Loft(m.Seg(16, 7, 4), bag, new[] { R(1.0, x, y, 0.03, 0.1, 0.1, 0), R(0.985, x, y, 0.045, 0.125, 0.125, 1), R(0.8, x, y, 0.06, 0.15, 0.15, 0), R(0.785, x, y, 0.045, 0.135, 0.135, 0) }, square: 3); if (d == 2) for (int k = -1; k <= 1; k += 2) for (int i = 0; i <= 16; i++) { double a = Math.PI * i / 16; m.Ball(x + k * 0.022, y + Math.Cos(a) * 0.07, 0.985 + Math.Sin(a) * 0.115, 0.007, 0.013, 0.013, Dark(bag, 0.75), 5, 4); } }
        }

        /// <summary>What a print looks like from far away: one colour.</summary>
        static uint Flat(int cloth) { switch (cloth) { case 4: return 0xAD4A46F0u; case 5: return 0x5B7391F0u; case 6: return 0xC79F40F0u; case 7: return 0x625068F0u; case 8: return 0x6B7F53F0u; case 9: return 0xA9643CF0u; case 10: return 0x8F5559F0u; case 13: return 0xB4BCC2F0u; default: return 0x6A4A3AF0u; } }
        static uint Mix(uint a, uint b, double t) { uint o = 0; for (int i = 0; i < 32; i += 8) { double x = a >> i & 0xFF, y = b >> i & 0xFF; o |= (uint)(x + (y - x) * t) << i; } return o; }
    }
}
