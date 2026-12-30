using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>
    /// The houses modelled in Blender (art/houses, turned into game files by tools/models/houses.py). Painted.cs says which building becomes which house; here they are stretched to fit its plan, turned to the street and painted.
    /// Each comes twice: the full one close to the camera, and a light one of 14 to 140 triangles for further away. All the full ones share one picture, and so do all the light ones, so a square of town is one mesh. Picture only.
    /// </summary>
    public static class HouseKit
    {
        /// <summary>The town is swapped between full and light houses in squares of this size, in metres.</summary>
        public const double Cell = 40;
        /// <summary>One modelled house: half its width and half its depth at the walls, and, for what hides behind it (Skyline.cs), how high it is solid and how far the solid part lies inside the walls, because of open verandas and balconies. Beside: how high no gap is left between it and a neighbour on the same plan. Tops: how high it is drawn, for the camera. Body: how high its walls are. Out and Sign: where a name hangs, how far before its front and how high its lower edge. Trim: what its awning or roof may be painted with.</summary>
        public class Kit { public string Name; public double W, D, Solid, Inside, Tops, Beside = 99, Body, Out = 1.2, Sign = 3.3; public uint[] Trim; }
        static readonly uint[] Cloth = { 0x2F9C82FF, 0xD9572FFF, 0x3E6FB0FF, 0xE0A02EFF, 0xB8443CFF }, Tiles = { 0xC4482AFF, 0xB25A3AFF, 0x9C4A3CFF }, Doors = { 0x3F8A64FF, 0x3A6FA0FF, 0xA8583AFF };
        /// <summary>In the order of ORDER in tools/models/houses.py.</summary>
        public static readonly Kit[] Kits =
        {
            new Kit { Name = "CornerFlats", W = 4, D = 3.5, Solid = 11.5, Inside = 1.4, Tops = 15.1, Body = 12.6, Out = 1.25, Sign = 3.3, Trim = Cloth }, new Kit { Name = "DukaRow", W = 5.11, D = 2.82, Solid = 2.2, Inside = 0.6, Tops = 4.3, Body = 3.6, Out = 0.25, Sign = 3.3, Trim = Cloth },
            new Kit { Name = "KariakooShophouse", W = 4, D = 3.5, Solid = 9, Inside = 1.6, Tops = 12.5, Body = 9.8, Out = 1.25, Sign = 3.3, Trim = Cloth }, new Kit { Name = "MarketStalls", W = 4, D = 3.8, Solid = 0.3, Inside = 1, Tops = 3.1, Body = 3, Out = 0.3, Sign = 3, Trim = Cloth },
            new Kit { Name = "MasakiHouse", W = 4.6, D = 4.6, Solid = 0.3, Inside = 1.6, Tops = 9, Body = 7, Out = 0.3, Sign = 3, Trim = Tiles }, new Kit { Name = "Mosque", W = 4.4, D = 3.8, Solid = 4, Inside = 0.6, Tops = 15.1, Body = 6, Out = 0.3, Sign = 3, Trim = Doors },
            new Kit { Name = "PostaOldHouse", W = 4.6, D = 4.2, Solid = 5.5, Inside = 2.1, Tops = 9.9, Body = 7.3, Out = 0.3, Sign = 3.2, Trim = Tiles }, new Kit { Name = "PostaTower", W = 6, D = 5, Solid = 28, Inside = 2.7, Beside = 6, Tops = 36.5, Body = 28.6, Out = 0.4, Sign = 3.7, Trim = Cloth },
            new Kit { Name = "RedRoofHouse", W = 4.2, D = 3.6, Solid = 5.5, Inside = 1.6, Tops = 9.3, Body = 7, Out = 1.2, Sign = 3.2, Trim = Cloth }, new Kit { Name = "SlabFlats", W = 6.6, D = 3.6, Solid = 14, Inside = 1.4, Tops = 17.5, Body = 15.8, Out = 1.2, Sign = 3.2, Trim = Doors },
            new Kit { Name = "SwahiliHouse", W = 5, D = 3.6, Solid = 2.4, Inside = 1.7, Tops = 6, Body = 3.8, Out = 0.9, Sign = 2.9, Trim = Doors }, new Kit { Name = "Unfinished", W = 4, D = 3.5, Solid = 3, Inside = 0.6, Tops = 7.5, Body = 6.2, Out = 0.3, Sign = 3.1, Trim = Doors },
            new Kit { Name = "YellowShop", W = 4.2, D = 3.4, Solid = 3, Inside = 0.6, Tops = 4.4, Body = 4.1, Out = 0.3, Sign = 3.2, Trim = Cloth },
            new Kit { Name = "FlatsTower", W = 5, D = 4.2, Solid = 27, Inside = 1.4, Tops = 31, Body = 28.5, Out = 1.2, Sign = 3.6, Trim = Cloth }, new Kit { Name = "GlassTower", W = 6.4, D = 5.6, Solid = 48.5, Inside = 1.2, Tops = 53, Beside = 6, Body = 49.5, Out = 0.4, Sign = 3.6, Trim = Cloth },
            new Kit { Name = "OfficeBlock", W = 7, D = 4.6, Solid = 22.5, Inside = 1.7, Tops = 26, Body = 23.5, Out = 0.75, Sign = 3.9, Trim = Doors },
        };
        const int Corner = 0, Duka = 1, Shophouse = 2, Old = 6, Tower = 7, RedRoof = 8, Slab = 9, Swahili = 10, Bare = 11, Shop = 12, Flats = 13, Offices = 15; public const int Glass = 14;
        /// <summary>Which houses suit a building of 1, 2, 3 or 4 and more floors. The more often one is named, the more often it is taken.</summary>
        static readonly int[][] Suits = { new[] { Shop, Duka, Swahili, Shop, Swahili, Duka }, new[] { Old, RedRoof, Swahili, Bare, RedRoof, Old, Shop }, new[] { Shophouse, Old, RedRoof, Shophouse, Bare }, new[] { Shophouse, Corner, Slab, Shophouse, RedRoof, Corner } };
        const double Narrow = 0.68, Wide = 1.45, Askew = 1.6;

        /// <summary>One house in its place: X, Y the middle of its plan, Fx, Fy the way its front looks, Sx, Sd, Sz how much it is stretched along its front, in depth and in height.</summary>
        public class Placed { public int Of; public double X, Y, Fx, Fy, Sx, Sd, Sz; public uint Wall, Trim; public Building On; /* one of Stations.cs instead of a house; for a big building what it is on the map, and from how much further away it is built in full */ public bool Station; public SpotData Known; public double More; }
        /// <summary>The house for a plan of half size w along the street and d away from it; -1 when none fits without looking stretched.</summary>
        public static int Pick(double w, double d, int floors, bool tower, double chance)
        {
            bool Fits(int k) { double a = w / Kits[k].W, b = d / Kits[k].D; return a > Narrow && a < Wide && b > Narrow && b < Wide && a / b < Askew && b / a < Askew; }
            if (tower && Fits(Tower)) return Tower; var from = Suits[Math.Max(1, Math.Min(4, floors)) - 1]; int first = (int)(chance * from.Length) % from.Length; for (int i = 0; i < from.Length; i++) { int k = from[(first + i) % from.Length]; if (Fits(k)) return k; } return -1;
        }

        static readonly int[] Any = { Corner, Duka, Shophouse, Old, Tower, RedRoof, Slab, Swahili, Bare, Shop, Flats, Glass, Offices, Shophouse, Corner, RedRoof };
        /// <summary>The house for a plan and a building as high as the real one; sz is how much it is stretched upwards. -1 when none fits.</summary>
        public static int PickHigh(double w, double d, double high, double chance, out double sz)
        {
            sz = 1; int first = (int)(chance * Any.Length) % Any.Length, best = -1; double least = 1e9;
            for (int i = 0; i < Any.Length; i++)
            {
                int k = Any[(first + i) % Any.Length]; var t = Kits[k]; double a = w / t.W, b = d / t.D, up = Math.Min(high / t.Body, k == Glass ? 1.7 : 99); if (a < 0.5 || a > 1.65 || b < 0.4 || b > 1.75 || a / b > 2.4 || b / a > 2 || up < 0.62 || up > (k == Glass ? 1.7 : 1.45)) continue;
                double off = Math.Max(0, Math.Max(up, 1 / up) - 1.18) + Math.Max(0, Math.Max(a / b, b / a) - 1.35) + Math.Max(0, 0.65 - Math.Min(a, b)); if (off < least) { least = off; best = k; sz = up; } if (off == 0) break; // the first that fits well, by chance, else the one stretched least
            }
            return best;
        }

        // ---- the shapes ----
        internal class Shape { public int Points; public double[] At, Turn, Uv; public byte[] Col; public int[] Tri; }
        static Shape[] near, far;
        internal static Shape[] Read(string file)
        {
            var b = Models.Load(file); int o = 4; var all = new Shape[BitConverter.ToInt32(b, 0)]; for (int k = 0; k < all.Length; k++) all[k] = One(b, ref o); return all;
        }
        internal static Shape One(byte[] b, ref int o)
        {
            int n = BitConverter.ToInt32(b, o), t = BitConverter.ToInt32(b, o + 4); o += 16; var s = new Shape { Points = n, At = new double[3 * n], Turn = new double[3 * n], Uv = new double[2 * n], Col = new byte[4 * n], Tri = new int[t] };
            for (int i = 0; i < n; i++, o += 21) { for (int j = 0; j < 3; j++) { s.At[3 * i + j] = BitConverter.ToInt16(b, o + 2 * j) / 500.0; s.Turn[3 * i + j] = (sbyte)b[o + 6 + j] / 127.0; } for (int j = 0; j < 4; j++) s.Col[4 * i + j] = b[o + 9 + j]; s.Uv[2 * i] = BitConverter.ToSingle(b, o + 13); s.Uv[2 * i + 1] = BitConverter.ToSingle(b, o + 17); }
            for (int i = 0; i < t; i++, o += 2) s.Tri[i] = BitConverter.ToUInt16(b, o); return s;
        }
        /// <summary>Adds one house to a mesh. Its front looks along Fx, Fy; seen from the street, its right side lies along Fy, -Fx.</summary>
        public static void Build(World w, SurfaceSet set, Placed h, bool full)
        {
            if (h.Station) { Stations.Build(w, set, h, full); return; } var s = (full ? near ??= Read("houses") : far ??= Read("houses_far"))[h.Of]; set.Foot.Hold(w.FloorOf(h.On)); Add(set.On(full ? "houses" : "housesfar"), s, h); set.Foot.Follow();
        }
        internal static void Add(MeshLists m, Shape s, Placed h)
        {
            int first = m.Count; double rx = h.Fy, ry = -h.Fx;
            uint Times(uint c, byte r, byte g, byte b) => (uint)((c >> 24) * r / 255) << 24 | (uint)((c >> 16 & 255) * g / 255) << 16 | (uint)((c >> 8 & 255) * b / 255) << 8 | 255; // both are as the eye sees them, not linear light: close enough for shade
            for (int i = 0; i < s.Points; i++)
            {
                double a = s.At[3 * i] * h.Sx, f = s.At[3 * i + 1] * h.Sd, z = s.At[3 * i + 2] * h.Sz; byte part = s.Col[4 * i + 3]; m.Vert(h.X + rx * a + h.Fx * f, h.Y + ry * a + h.Fy * f, z, s.Uv[2 * i], s.Uv[2 * i + 1], Times(part > 200 ? h.Wall : part > 60 ? h.Trim : 0xFFFFFFFF, s.Col[4 * i], s.Col[4 * i + 1], s.Col[4 * i + 2]));
                a = s.Turn[3 * i] / h.Sx; f = s.Turn[3 * i + 1] / h.Sd; z = s.Turn[3 * i + 2] / h.Sz; double l = Math.Sqrt(a * a + f * f + z * z) + 1e-9; m.Nrm.Add((float)((rx * a + h.Fx * f) / l)); m.Nrm.Add((float)(-(ry * a + h.Fy * f) / l)); m.Nrm.Add((float)(-z / l));
            }
            foreach (int t in s.Tri) m.Tri.Add(first + t);
        }
        /// <summary>Every modelled house, station and stop of a town, by square of Cell metres.</summary>
        public static Dictionary<long, List<Placed>> Plan(World w)
        {
            var o = new Dictionary<long, List<Placed>>(); void Put(Placed h) { long k = Models.Block(h.X, h.Y, Cell); if (!o.TryGetValue(k, out var l)) o[k] = l = new List<Placed>(); l.Add(h); }
            Stations.Plan(w, Put); for (int i = 0; i < w.Buildings.Length; i++) if (Painted.Has(w, w.Buildings[i])) foreach (var h in Painted.Modelled(w, w.Buildings[i], i + 1)) Put(h); return o;
        }
    }
}
