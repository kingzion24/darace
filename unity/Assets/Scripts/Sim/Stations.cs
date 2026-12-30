using System;
using System.Collections.Generic;

namespace Darace.Sim
{
    /// <summary>
    /// The mwendokasi stations, daladala stops, railway stations and bus terminals modelled in Blender (art/stations, turned into game files by tools/models/stations.py), and the other landmarks and the petrol stations (art/landmarks, tools/models/landmarks.py). They stand in the town the way the modelled houses do (Houses.cs): light far away, full close to the camera.
    /// Picture only. What of a daladala stop is solid is in Posts in World.cs.
    /// </summary>
    public static class Stations
    {
        /// <summary>false brings back the stations and buildings made in code (Landmarks.cs, KnownBuildings.cs).</summary>
        public static bool On = true;
        /// <summary>In the order of ORDER in tools/models/stations.py and then of ORDER in landmarks.py: its picture, and for a landmark half its width and half its depth. A Known one keeps its shape when it is made smaller or larger to fit its plan. Side: its long front looks sideways from the way the plan points.</summary>
        class Kind { public string Picture = "stops", Landmark; public double W, D; public bool Known, Side; }
        static Kind Place(string landmark, string picture, double w, double d, bool side = false) => new Kind { Landmark = landmark, Picture = picture, W = w, D = d, Known = true, Side = side };
        static readonly Kind[] Kinds =
        {
            new Kind(), new Kind(), new Kind(), new Kind(), new Kind(), new Kind(),
            new Kind { Landmark = "landmark_oldstation", Picture = "oldstation", W = 13, D = 7 }, new Kind { Landmark = "landmark_sgr", Picture = "sgr", W = 17, D = 15 }, new Kind { Landmark = "landmark_tazara", Picture = "tazara", W = 24, D = 8 },
            new Kind { Landmark = "landmark_magufuli", Picture = "magufuli", W = 30, D = 13 }, new Kind { Landmark = "landmark_mwenge", Picture = "mwenge", W = 30, D = 15 },
            Place("landmark_askari", "askarimonument", 2.2, 2.2), Place("landmark_clocktower", "clocktower", 2.2, 2.2), Place("landmark_uhuru", "uhurumonument", 2.6, 2.6), Place("landmark_stjoseph", "stjoseph", 9, 16), Place("landmark_azania", "azaniafront", 9, 16), Place("landmark_stpeter", "stpeter", 16.4, 8.4, true), Place("landmark_kariakoo", "kariakoomarket", 11, 16), Place("landmark_stadium", "stadium", 27, 33),
            Place("landmark_mkapatowers", "mkapatower", 7.4, 7.4), Place("landmark_pssf", "pspftower", 7.6, 6.8), Place("landmark_tpa", "tpatower", 5, 4), Place("landmark_jubilee", "jubileetowers", 10, 8), Place("landmark_airport", "airport", 46, 16), Place("landmark_millennium", "millenniumtowers", 14, 12), Place("landmark_eaclc", "eaclc", 49, 25), Place("landmark_mlimani", "mlimanicity", 40, 13.5),
            Place("landmark_oceanroad", "oceanroad", 18.3, 8.6), Place("landmark_agakhan", "agakhan", 14.2, 9.6), Place("landmark_seacliff", "seacliff", 27, 12), Place("landmark_slipway", "slipway", 20, 10), Place("landmark_coco", "beachbar", 8.6, 6.6), Place("harbour_ferry", "ferryboat", 27.8, 6.6, true), Place("landmark_ferry", "ferryterminal", 18, 9), Place("landmark_fishmarket", "fishmarket", 19, 11),
            Place("landmark_ikulu", "statehouse", 29, 12.8), Place("landmark_jnicc", "jnicc", 31, 18.2), Place("landmark_hyatt", "hyatt", 27.8, 15), Place("landmark_harbourtower", "porttower", 10.8, 8), Place("fuel_", "petrolstation", 11, 8.5), Place("", "clinic", 10.4, 8), Place("", "hotel", 11.6, 8.2), Place("", "officetower", 9.5, 9), Place("", "villa", 11.6, 9.6),
            Place("landmark_boma", "oldboma", 7, 4.4), Place("landmark_cityhall", "cityhall", 12.2, 6.2), Place("landmark_oldpost", "oldpostoffice", 14.7, 5), Place("landmark_atiman", "atimanhouse", 7.4, 5.4), Place("landmark_rita", "ritatower", 9.4, 9), Place("landmark_rotana", "joharirotana", 12.2, 9.2), Place("landmark_harbourview", "harbourview", 9.6, 7.2), Place("landmark_zanzibar", "zanzibarferry", 16, 6.2), Place("landmark_nbc", "nbchouse", 13, 7.8), Place("landmark_newafrica", "newafrica", 14.4, 10.4),
        };
        const int Own = 11; // from here on they are landmarks, whose full versions come later, each in a file of its own
        public const int Entrance = 0, Bay = 1, Shelter = 2, Sign = 3, Seller = 4, Bench = 5;
        /// <summary>The model of an entrance: 4 m of platform and 4 m of ramp, half as wide as Half; one bay is 10 m long.</summary>
        const double Way = 8, Long = 10, Half = 1.4;
        public const double Floor = 0.9;
        static int Of(string landmark) { if (!On) return -1; if (landmark.StartsWith("fuel_", StringComparison.Ordinal)) landmark = "fuel_"; else if (landmark == "beach_bar") landmark = "landmark_coco"; return Array.FindIndex(Kinds, k => k.Landmark == landmark); }
        /// <summary>A big building with a name in the parts of town the user asked for (big_ in the map): its shared model, unless that would look stretched. Then Shore in ShoreBuildings.cs draws it.</summary>
        static int Big(SpotData q, out double sz)
        {
            sz = 1; int kind = !On ? -1 : q.n == "big_hospital" ? 0 : q.n == "big_hotel" ? 1 : q.n == "big_office" ? 2 : -1; if (kind < 0) return -1; int first = Array.FindIndex(Kinds, k => k.Picture == "clinic");
            for (int i = 0; i < 3; i++) { int at = kind == 0 ? new[] { 0, 1, 2 }[i] : kind == 1 ? new[] { 1, 0, 2 }[i] : new[] { 2, 1, 0 }[i]; if (kind != 0 && at == 0) continue; if (Fits(at, q.d / 10.0 / Kinds[first + at].W, q.w / 10.0 / Kinds[first + at].D, q.z / 10.0, out sz)) return first + at; } return -1;
        }
        static bool Fits(int kind, double sx, double sd, double high, out double sz) { sz = high / Tops[kind]; double mid = Math.Sqrt(sx * sd); return mid >= 0.45 && sx / sd <= 1.7 && sd / sx <= 1.7 && sz / mid <= 2.1 && sz / mid >= 0.6; }
        /// <summary>Is this landmark one of the modelled ones? Then Landmarks.cs leaves it out.</summary>
        public static bool Has(SpotData q) => Of(q.n) >= 0 || Big(q, out _) >= 0;
        static void Way1(SpotData q, out double tx, out double ty) { double l = Math.Sqrt((double)q.tx * q.tx + (double)q.ty * q.ty); tx = q.tx / l; ty = q.ty / l; }

        // ---- hospitals, hotels and office towers that have a name on the map: one model each, made larger or smaller to fit the plan and the height of the real building ----
        static readonly System.Runtime.CompilerServices.ConditionalWeakTable<World, Dictionary<Building, HouseKit.Placed>> shared = new System.Runtime.CompilerServices.ConditionalWeakTable<World, Dictionary<Building, HouseKit.Placed>>(); static readonly double[] Tops = { 11.1, 25.8, 41.4 }; // how high the clinic, the hotel and the office tower are
        static int Shared(string name)
        { string n = name.ToLowerInvariant(); bool Has(string words) { foreach (var q in words.Split(' ')) if (n.Contains(q)) return true; return false; } return Has("hospital clinic dispensary") ? 0 : Has("hotel lodge") ? 1 : Has("tower plaza") ? 2 : -1; }
        static Dictionary<Building, HouseKit.Placed> Named(World w)
        {
            if (shared.TryGetValue(w, out var o)) return o; o = new Dictionary<Building, HouseKit.Placed>(); int first = Array.FindIndex(Kinds, k => k.Picture == "clinic");
            foreach (var q in w.Data.named)
            {
                int kind = Shared(q.n); if (kind < 0) continue; double x = q.x / 10.0, y = q.y / 10.0;
                foreach (var b in w.Buildings)
                {
                    if (b.Behind || b.Style > 4 || o.ContainsKey(b) || Painted.Trial(w, b)) continue; double dx = x - b.X, dy = y - b.Y, a = dx * b.Ux + dy * b.Uy, c = -dx * b.Uy + dy * b.Ux; if (Math.Abs(a) > b.W + 1.5 || Math.Abs(c) > b.D + 1.5) continue;
                    // its front is the side with the name
                    bool along = Math.Abs(a) - b.W > Math.Abs(c) - b.D; double e = (along ? a : c) < 0 ? -1 : 1, fx = along ? b.Ux * e : -b.Uy * e, fy = along ? b.Uy * e : b.Ux * e, wide = along ? b.D : b.W, deep = along ? b.W : b.D; var k = Kinds[first + kind]; double sx = wide / k.W, sd = deep / k.D;
                    if (!Fits(kind, sx, sd, b.H, out var sz)) break; // it would look stretched: the building stays as it was
                    o[b] = new HouseKit.Placed { Of = first + kind, Station = true, X = b.X, Y = b.Y, Fx = fx, Fy = fy, Sx = sx, Sd = sd, Sz = sz, On = b, More = 25 }; break;
                }
            }
            // large houses with a garden by the sea and in Mikocheni: a villa behind its wall, as they stand there. Which of them it is follows from the map alone
            foreach (var b in w.Buildings)
            {
                if (b.Behind || b.Style != 9 || b.H > 9 || b.Y > -3000 || b.X < -1500 || o.ContainsKey(b)) continue; var k = Kinds[first + 3]; double best = 1e9, fx = 0, fy = 0; bool along = false; for (int i = 0; i < 4; i++) { double s = i < 2 ? 1 : -1, x = i % 2 == 0 ? b.Ux * s : -b.Uy * s, y = i % 2 == 0 ? b.Uy * s : b.Ux * s, reach = i % 2 == 0 ? b.W : b.D, gap = w.RoadGap(b.X + x * (reach + 1), b.Y + y * (reach + 1), out _); if (gap < best) { best = gap; fx = x; fy = y; along = i % 2 == 0; } }
                double wide = along ? b.D : b.W, deep = along ? b.W : b.D, sx = wide / k.W, sd = deep / k.D; if (sx < 0.55 || sd < 0.5 || sx / sd > 1.5 || sd / sx > 1.5) continue; o[b] = new HouseKit.Placed { Of = first + 3, Station = true, X = b.X, Y = b.Y, Fx = fx, Fy = fy, Sx = sx, Sd = sd, Sz = Math.Min(1.1, Math.Sqrt(sx * sd) * 1.1), On = b };
            }
            return shared.GetValue(w, _ => o);
        }
        /// <summary>Does one of the shared models stand on the plan of this building? Then the town leaves the building out.</summary>
        public static bool Stands(World w, Building b) => On && Named(w).ContainsKey(b);

        /// <summary>Adds everything modelled to the plan of the town. Each big building has a place of its own there, because it is seen in full from further away.</summary>
        public static void Plan(World w, Action<HouseKit.Placed> put)
        {
            if (!On) return; HouseKit.Placed One(int of, double x, double y, double fx, double fy, double sx = 1, double sd = 1) => new HouseKit.Placed { Of = of, Station = true, X = x, Y = y, Fx = fx, Fy = fy, Sx = sx, Sd = sd, Sz = 1 };
            foreach (var q in w.Data.landmarks) { int k = Of(q.n); double high = 0; if (k < 0) k = Big(q, out high); if (k < 0) continue; Way1(q, out var tx, out var ty); double x = q.x / 10.0, y = q.y / 10.0, wide = q.d / 10.0, deep = q.w / 10.0; var kind = Kinds[k];
                if (kind.Side) { double at = deep; deep = wide; wide = at; double a = tx; tx = ty; ty = -a; if (w.RoadGap(x - tx * deep, y - ty * deep, out _) < w.RoadGap(x + tx * deep, y + ty * deep, out _)) { tx = -tx; ty = -ty; } } // turned a quarter, towards the nearer road
                var h = One(k, x, y, tx, ty, wide / kind.W, deep / kind.D); if (kind.Known) h.Sz = high > 0 ? high : (h.Sx + h.Sd) / 2; if (kind.Landmark == "fuel_") h.Wall = Brand(q.n); h.Known = q; h.More = Math.Max(q.w, q.d) / 10.0 + 25; put(h); }
            foreach (var h in Named(w).Values) put(h);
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
                var m = new ModelMaker(s.On("folk")); if (platform) m.Place(x + tx * along - ty * off, y + ty * along + tx * off, -ty * face, tx * face, Floor); else m.Place(x + ty * along + tx * off, y - tx * along + ty * off, tx, ty, 0.16); Passers.Stand(m, Passers.Anyone(seed + i));
            }
        }

        /// <summary>The colour of a petrol company, for the roof over its pumps.</summary>
        static uint Brand(string n) { switch (n) { case "fuel_total": return 0xD8262CFF; case "fuel_puma": return 0xC4161CFF; case "fuel_engen": return 0x1C3F94FF; case "fuel_gbp": return 0x1F7A3AFF; case "fuel_lake": return 0x1B62B0FF; case "fuel_camel": return 0xE8A81EFF; case "fuel_oilcom": return 0xE86A1EFF; case "fuel_meru": return 0x1F6A40FF; default: return 0x2F7D4CFF; } }

        static HouseKit.Shape[] near, far, ownFar; static readonly Dictionary<string, HouseKit.Shape> arrived = new Dictionary<string, HouseKit.Shape>();
        /// <summary>The name of the landmark's file that must arrive before this can be built in full, or null. The game fetches them when you come near (Packs.cs).</summary>
        public static string Missing(HouseKit.Placed h) => h.Station && h.Of >= Own && !arrived.ContainsKey(File(h)) ? File(h) : null;
        public static string File(HouseKit.Placed h) => Kinds[h.Of].Picture;
        public static void Arrive(string name, byte[] shape) { int o = 0; arrived[name] = HouseKit.One(shape, ref o); }
        public static void Leave(string name) => arrived.Remove(name);
        /// <summary>Adds one of them to a mesh, full or light.</summary>
        public static void Build(World w, SurfaceSet set, HouseKit.Placed h, bool full)
        {
            bool own = h.Of >= Own; var s = own ? full ? arrived[Kinds[h.Of].Picture] : (ownFar ??= HouseKit.Read("landmarks_far"))[h.Of - Own] : (full ? near ??= HouseKit.Read("stations") : far ??= HouseKit.Read("stations_far"))[h.Of]; if (s.Points == 0) return; if (h.Known != null) set.Foot.Hold(w.FloorOf(h.Known)); else if (h.On != null) set.Foot.Hold(w.FloorOf(h.On)); HouseKit.Add(set.On(full ? Kinds[h.Of].Picture : own ? "landmarksfar" : "stationsfar"), s, h); set.Foot.Follow();
        }
    }
}
