using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>
    /// The mwendokasi stations, daladala stops, railway stations and bus terminals modelled in Blender (art/stations, turned into game files by tools/models/stations.py). They stand in the town the way the modelled houses do (Houses.cs): light far away, full close to the camera.
    /// Picture only. What of a daladala stop is solid is in Posts in World.cs.
    /// </summary>
    public static class Stations
    {
        /// <summary>false brings back the stations and buildings made in code (Landmarks.cs, KnownBuildings.cs).</summary>
        public static bool On = true;
        /// <summary>In the order of ORDER in tools/models/stations.py: its picture, and for a landmark half its width and half its depth.</summary>
        class Kind { public string Picture = "stops", Landmark; public double W, D; }
        static readonly Kind[] Kinds =
        {
            new Kind(), new Kind(), new Kind(), new Kind(), new Kind(), new Kind(),
            new Kind { Landmark = "landmark_oldstation", Picture = "oldstation", W = 13, D = 7 }, new Kind { Landmark = "landmark_sgr", Picture = "sgr", W = 17, D = 15 }, new Kind { Landmark = "landmark_tazara", Picture = "tazara", W = 24, D = 8 },
            new Kind { Landmark = "landmark_magufuli", Picture = "magufuli", W = 30, D = 13 }, new Kind { Landmark = "landmark_mwenge", Picture = "mwenge", W = 30, D = 15 },
        };
        public const int Entrance = 0, Bay = 1, Shelter = 2, Sign = 3, Seller = 4, Bench = 5;
        /// <summary>The model of an entrance: 4 m of platform and 4 m of ramp, half as wide as Half; one bay is 10 m long.</summary>
        const double Way = 8, Long = 10, Half = 1.4;
        public const double Floor = 0.9;
        static int Of(string landmark) => On ? Array.FindIndex(Kinds, k => k.Landmark == landmark) : -1;
        /// <summary>Is this landmark one of the modelled ones? Then Landmarks.cs leaves it out.</summary>
        public static bool Has(SpotData q) => Of(q.n) >= 0;
        static void Way1(SpotData q, out double tx, out double ty) { double l = Math.Sqrt((double)q.tx * q.tx + (double)q.ty * q.ty); tx = q.tx / l; ty = q.ty / l; }

        /// <summary>Adds everything modelled to the plan of the town. Each big building has a place of its own there, because it is seen in full from further away.</summary>
        public static void Plan(World w, Action<HouseKit.Placed> put)
        {
            if (!On) return; HouseKit.Placed One(int of, double x, double y, double fx, double fy, double sx = 1, double sd = 1) => new HouseKit.Placed { Of = of, Station = true, X = x, Y = y, Fx = fx, Fy = fy, Sx = sx, Sd = sd, Sz = 1 };
            foreach (var q in w.Data.landmarks) { int k = Of(q.n); if (k < 0) continue; Way1(q, out var tx, out var ty); var h = One(k, q.x / 10.0, q.y / 10.0, tx, ty, q.d / 10.0 / Kinds[k].W, q.w / 10.0 / Kinds[k].D); h.Known = q; h.More = Math.Max(q.w, q.d) / 10.0 + 25; put(h); }
            foreach (var q in w.Data.stops)
            {   // the platforms in the game are 18 to 90 m long: an entrance at each end, and as many bays between them as fit
                Way1(q, out var tx, out var ty); double x = q.x / 10.0, y = q.y / 10.0, half = q.w / 10.0, wide = q.d / 10.0 / Half, room = 2 * half - 2 * Way; int bays = room < 4 ? 0 : Math.Max(1, (int)Math.Round(room / Long)); double end = bays == 0 ? 0 : half - Way, s = bays == 0 ? half / Way : 1;
                foreach (int e in new[] { -1, 1 }) put(One(Entrance, x + tx * end * e, y + ty * end * e, -ty * e, tx * e, s, wide));
                for (int i = 0; i < bays; i++) { double at = -end + (i + 0.5) * 2 * end / bays; put(One(Bay, x + tx * at, y + ty * at, -ty, tx, 2 * end / bays / Long, wide)); }
            }
            foreach (var q in w.Data.waits ?? new SpotData[0])
            {   // right of the shelter, seen from the street, stands the sign, and at some the seller under an umbrella
                Way1(q, out var tx, out var ty); double x = q.x / 10.0, y = q.y / 10.0; if (q.d < 10) { put(One(Sign, x, y, tx, ty)); continue; }
                double rx = ty, ry = -tx, off = q.d > 40 ? -1.2 : 0; put(One(Shelter, x + rx * off, y + ry * off, tx, ty)); if (off == 0) continue; put(One(Sign, x + rx * 2.0 + tx * 0.75, y + ry * 2.0 + ty * 0.75, tx, ty)); put(One(Seller, x + rx * 3.4 - tx * 0.1, y + ry * 3.4 - ty * 0.1, tx, ty));
            }
        }
        /// <summary>Where the name of a mwendokasi station goes: on the boards over both entrances. e is 1 or -1 for the end.</summary>
        public static void Board(SpotData q, int e, out double x, out double y, out double tx, out double ty, out double z)
        { Way1(q, out tx, out ty); double half = q.w / 10.0, s = half * 2 - 2 * Way < 4 ? half / Way : 1, at = half - s * (Way - 5.83); x = q.x / 10.0 + tx * at * e; y = q.y / 10.0 + ty * at * e; z = 5.13; tx *= -e; ty *= -e; }
        /// <summary>People who wait: on the platform of a mwendokasi station, or in a daladala shelter.</summary>
        public static void Waiting(SurfaceSet s, SpotData q, bool platform)
        {
            Way1(q, out var tx, out var ty); double x = q.x / 10.0, y = q.y / 10.0, end = q.w / 10.0 - 4, wide = q.d / 10.0 / Half; int seed = (int)Math.Abs(x * 3 + y * 7), many = platform ? 6 + seed % 5 : 2 + seed % 3; if (!platform && q.d < 10) return;
            for (int i = 0; i < many; i++)
            {
                double along = platform ? -end + 4 + (2 * end - 8) * ((i * 0.618 + seed * 0.13) % 1) : -1.2 * (q.d > 40 ? 1 : 0) + (i - (many - 1) / 2.0) * 1.15 + 0.3 * ((seed + i * 3) % 3 - 1), off = platform ? (i % 3 - 1) * 0.5 * wide : 0.05 + 0.25 * ((seed + i) % 2), face = platform && i % 2 == 0 ? -1 : 1;
                var m = new ModelMaker(s.On("paint")) { Coarse = true }; if (platform) m.Place(x + tx * along - ty * off, y + ty * along + tx * off, -ty * face, tx * face, Floor); else m.Place(x + ty * along + tx * off, y - tx * along + ty * off, tx, ty, 0.16); People.Standing(m, seed + i);
            }
        }

        static HouseKit.Shape[] near, far;
        /// <summary>Adds one of them to a mesh, full or light.</summary>
        public static void Build(World w, SurfaceSet set, HouseKit.Placed h, bool full)
        { var s = (full ? near ??= HouseKit.Read("stations") : far ??= HouseKit.Read("stations_far"))[h.Of]; if (s.Points == 0) return; if (h.Known != null) set.Foot.Hold(w.FloorOf(h.Known)); HouseKit.Add(set.On(full ? Kinds[h.Of].Picture : "stationsfar"), s, h); set.Foot.Follow(); }
    }
}
