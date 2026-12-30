using System;
using System.Collections.Generic;

// The Sim folder has no Unity code in it. The game and the score server both compile it, so the
// server can replay a race and get exactly the same time. Rules that keep that true:
//   * double only, and only + - * / and Math.Sqrt / Floor / Min / Max / Abs (no Sin, Pow, Atan2)
//   * no wall clock, no System.Random, no Dictionary iteration
// Game coordinates are metres, x east and y SOUTH. The view flips y.
namespace Darace.Sim
{
    [Serializable] public class RoadData { public int n; public string c; public int hw; public int one; public int ln; public int[] p; /// <summary>On a bridge or flyover: how many centimetres above the ground each point is. Empty for a road on the ground.</summary>
        public int[] up; /// <summary>People per 100 metres of street, every 40 metres along it.</summary>
        public int[] cr; }
    /// <summary>Heights of the ground above the sea in centimetres, on a grid of squares, row by row from the north.</summary>
    [Serializable] public class GroundData { public int x, y, step, cols, rows; public int[] h; }
    [Serializable] public class WayData { public string name; public double km; public int secs; public int[] p; }
    /// <summary>A river, or a stretch of road that is dug up: its middle line and half its width.</summary>
    [Serializable] public class BandData { public int hw; public int[] p; }
    [Serializable] public class SignData { public string n; public int x, y, tx, ty; }
    [Serializable] public class RouteData { public string id, from, to; /* the road the game suggests, counted from 1; 0: the usual rule */ public int suggest; public WayData[] ways; }
    /// <summary>One line of Maps/races.json: a trip for the menu, the part of town it is listed under, and its shortest and longest road in tenths of a kilometre. Its number in the list is its number on the score server.</summary>
    [Serializable] public class RaceInfo { public string id, from, to, area; public int near, far; }
    [Serializable] public class RaceList { public RaceInfo[] races; }
    [Serializable] public class PlaceData { public string n; public int x, y; }
    /// <summary>Something standing at x, y that looks along (tx, ty); w and d are its half sizes along and across that direction.</summary>
    [Serializable] public class SpotData { public string n; public int x, y, tx, ty, w, d, z, c; } // c: the colour of a name board as 0xRRGGBB, 0 for one of the usual three, -1 for letters without a board
    [Serializable] public class MapData
    {
        public string attribution; public string[] names; public GroundData ground; public RoadData[] roads; public RouteData[] routes;
        public int[] buildings, trees, water, holes, police, left, blocks, lights; public BandData[] rivers, works; public PlaceData[] places; public SpotData[] landmarks, stops, waits, named, boards; public SignData[] signs;
    }

    /// <summary>A polyline that can be sampled by distance along it.</summary>
    public class Polyline
    {
        public readonly double[] X, Y, S; public readonly double Length, MinX, MinY, MaxX, MaxY;
        public Polyline(int[] p)
        {
            int n = p.Length / 2; X = new double[n]; Y = new double[n]; S = new double[n];
            MinX = MinY = 1e9; MaxX = MaxY = -1e9;
            for (int i = 0; i < n; i++)
            {
                X[i] = p[2 * i] / 10.0; Y[i] = p[2 * i + 1] / 10.0;
                MinX = Math.Min(MinX, X[i]); MaxX = Math.Max(MaxX, X[i]); MinY = Math.Min(MinY, Y[i]); MaxY = Math.Max(MaxY, Y[i]);
                if (i > 0) { double dx = X[i] - X[i - 1], dy = Y[i] - Y[i - 1]; S[i] = S[i - 1] + Math.Sqrt(dx * dx + dy * dy); }
            }
            Length = S[n - 1];
        }
        public void Sample(double s, out double x, out double y, out double tx, out double ty)
        {
            int a = 0, b = S.Length - 1;
            while (b - a > 1) { int m = (a + b) >> 1; if (S[m] <= s) a = m; else b = m; }
            double l = S[b] - S[a]; if (l < 1e-9) l = 1e-9;
            double t = Math.Max(0, Math.Min(1, (s - S[a]) / l));
            tx = (X[b] - X[a]) / l; ty = (Y[b] - Y[a]) / l; x = X[a] + (X[b] - X[a]) * t; y = Y[a] + (Y[b] - Y[a]) * t;
        }
    }

    public class Strip
    {
        public Polyline Line; public double Half; public bool OneWay; public string Class, Name; /// <summary>All lanes, both ways together.</summary>
        public int Lanes = 2; /// <summary>How full of people the street is, in people per metre of it, both sides together, every 40 metres. tools/build-map.mjs works it out.</summary>
        public double[] People;
        public double PeopleAt(double s) { if (People == null || People.Length == 0) return 0; double k = Math.Max(0, s / 40); int i = Math.Min((int)k, People.Length - 1), j = Math.Min(i + 1, People.Length - 1); return People[i] + (People[j] - People[i]) * Math.Min(1, k - i); }
        /// <summary>How high the road runs above the ground at each point, in metres. Null when it lies on the ground.</summary>
        public double[] Up;
        /// <summary>How high above the ground the road is, this far along it.</summary>
        public double LiftAt(double s)
        {
            if (Up == null) return 0; var S = Line.S; int a = 0, b = S.Length - 1; while (b - a > 1) { int m = (a + b) >> 1; if (S[m] <= s) a = m; else b = m; }
            double l = Math.Max(1e-9, S[b] - S[a]), t = Math.Max(0, Math.Min(1, (s - S[a]) / l)); return Up[a] + (Up[b] - Up[a]) * t;
        }
        /// <summary>Lanes in one direction, and how wide each is.</summary>
        public int Each => OneWay ? Lanes : Math.Max(1, Lanes / 2);
        /// <summary>A road with marked lanes, not a side street: grass beside the kerb, lamps, painted kerbs.</summary>
        public bool Big => Half > 2.5 && (Class == "trunk" || Class == "primary" || Class == "secondary" || Class == "tertiary");
        public double LaneWidth => (2 * Half - 0.8) / (OneWay ? Each : 2 * Each);
        /// <summary>How far to the right of the road's middle a lane runs, seen by its own drivers. Lane 0 is at the kerb; Tanzania drives on the left.</summary>
        public double LaneAt(int lane) => OneWay ? (lane - (Each - 1) / 2.0) * LaneWidth : (lane - Each + 0.5) * LaneWidth;
    }
    public class Building { public double X, Y, Ux, Uy, W, D, H; public int Style; /// <summary>How high its ground floor lies above the sea, once worked out. For the picture only.</summary>
        public double Floor = double.NaN; /// <summary>In the row behind: only looked at, drawn simply, never hit.</summary>
        public bool Behind; }
    public class Way { public string Name; public double Km; public int Seconds; public Polyline Line; }
    /// <summary>A race from A to B with three suggested roads, quickest first. The game suggests one that is clearly slower than the quickest: the middle one, or the last when the middle one is less than 8% slower. Any street counts: only the finish matters.</summary>
    public class Route { public string Id, From, To; public int Told; public Way[] Ways; public Way Suggested => Ways[Told > 0 ? Told - 1 : Ways[1].Seconds >= Ways[0].Seconds * 1.08 ? 1 : 2]; public double FinishX, FinishY; }

    /// <summary>A traffic policeman. X, Y is a spot on the road, T the way its traffic goes, and Px, Py where he stands at the kerb.</summary>
    public class PoliceZone { public double X, Y, Tx, Ty, Px, Py; }
    /// <summary>A speed hump (tuta) across a street. T runs along the street, and Half is half the street's width.</summary>
    public class Hump { public double X, Y, Tx, Ty, Half; }
    public class Pothole { public double X, Y, R; }

    /// <summary>One traffic light: it stops the traffic that runs in one direction on one road.</summary>
    public class TrafficLight
    {
        /// <summary>All lights with the same junction number share one cycle.</summary>
        public int Junction; /// <summary>The road it stops, as an index in World.Strips, and which way: 1 along that road, -1 against it.</summary>
        public int Strip, Dir; /// <summary>0 for the main road, 1 for the road across, 2 for a crossing where only people cross.</summary>
        public int Group; /// <summary>Metres along the road to the stop line, always counted from the road's beginning.</summary>
        public double S; /// <summary>Where the stop line is, the way its traffic goes, and where the pole stands. HasPole is false where there was no room for one.</summary>
        public double X, Y, Tx, Ty, Px, Py; public bool HasPole; /// <summary>How far the pole stands to the right of the middle of the road, seen by the traffic. Negative on the left.</summary>
        public double Side;
    }

    public partial class World
    {
        public const double Cell = 16;
        /// <summary>Added to the style in map.json for buildings in the row behind.</summary>
        public const int Back = 20;
        public readonly MapData Data; public readonly Strip[] Strips; public readonly Building[] Buildings; public readonly Route[] Routes;
        public readonly Polyline Shore; public readonly Pothole[] Holes; public readonly Hump[] Humps; public readonly PoliceZone[] Police;
        /// <summary>The middle of the map. Ghosts are stored as quarter metres from here in 16 bits, which reach 8 kilometres to each side: counted from Posta, the far races would not fit.</summary>
        public readonly int MidX, MidY;
        readonly double minX, minY; readonly int cols, rows; readonly List<int>[] roadCells, buildingCells, holeCells, leftCells, humpCells;

        /// <summary>The roads in each square of the map, as strip << 12 | piece.</summary>
        internal List<int>[] RoadCells => roadCells; public List<int> RoadsNear(double x, double y) => At(roadCells, x, y);
        /// <summary>How the streets join up.</summary>
        public readonly RoadNet Net;

        /// <param name="look">False on the score server: the buildings that are only looked at are left out to save memory. The ones a vehicle can hit always stay, or a race would go differently there than on the phone.</param>
        public World(MapData d, bool look = true)
        {
            Data = d; land = d.ground != null && d.ground.h != null && d.ground.h.Length > 0 ? d.ground : null; Strips = new Strip[d.roads.Length];
            double x0 = 1e9, y0 = 1e9, x1 = -1e9, y1 = -1e9;
            for (int i = 0; i < Strips.Length; i++)
            {
                var r = d.roads[i]; var l = new Polyline(r.p);
                Strips[i] = new Strip { Line = l, Half = r.hw / 10.0, OneWay = r.one == 1, Class = r.c, Name = d.names[r.n], Lanes = Math.Max(1, r.ln) }; if (r.cr != null) { var cr = Strips[i].People = new double[r.cr.Length]; for (int k = 0; k < cr.Length; k++) cr[k] = r.cr[k] / 100.0; }
                if (r.up != null && r.up.Length == l.X.Length) { var up = Strips[i].Up = new double[r.up.Length]; for (int k = 0; k < up.Length; k++) up[k] = r.up[k] / 100.0; }
                x0 = Math.Min(x0, l.MinX); y0 = Math.Min(y0, l.MinY); x1 = Math.Max(x1, l.MaxX); y1 = Math.Max(y1, l.MaxY);
            }
            MidX = (int)Math.Floor((x0 + x1) / 2); MidY = (int)Math.Floor((y0 + y1) / 2); minX = x0 - 64; minY = y0 - 64; cols = (int)((x1 - minX + 64) / Cell) + 1; rows = (int)((y1 - minY + 64) / Cell) + 1;
            roadCells = new List<int>[cols * rows]; buildingCells = new List<int>[cols * rows];
            for (int i = 0; i < Strips.Length; i++)
            {
                var l = Strips[i].Line; double pad = Strips[i].Half + 10;
                for (int k = 1; k < l.X.Length; k++)
                    Fill(roadCells, i << 12 | k, Math.Min(l.X[k], l.X[k - 1]) - pad, Math.Min(l.Y[k], l.Y[k - 1]) - pad, Math.Max(l.X[k], l.X[k - 1]) + pad, Math.Max(l.Y[k], l.Y[k - 1]) + pad);
            }
            var houses = new List<Building>(d.buildings.Length / 8);
            for (int i = 0; i < d.buildings.Length / 8; i++)
            {
                int o = i * 8; var q = d.buildings; double ux = q[o + 2], uy = q[o + 3], n = Math.Sqrt(ux * ux + uy * uy);
                var b = new Building { X = q[o] / 10.0, Y = q[o + 1] / 10.0, Ux = ux / n, Uy = uy / n, W = q[o + 4] / 10.0, D = q[o + 5] / 10.0, H = q[o + 6] / 10.0, Style = q[o + 7] % Back, Behind = q[o + 7] >= Back };
                bool far = b.Behind && RoadGap(b.X, b.Y, out _) - Math.Sqrt(b.W * b.W + b.D * b.D) > Verge; if (far && !look) continue; int at = houses.Count; houses.Add(b); if (far) continue; double r = Math.Sqrt(b.W * b.W + b.D * b.D) + 3; Fill(buildingCells, at, b.X - r, b.Y - r, b.X + r, b.Y + r);
            }
            Buildings = houses.ToArray(); if (!look) d.buildings = new int[0];
            Routes = new Route[d.routes.Length];
            for (int i = 0; i < Routes.Length; i++)
            {
                var r = d.routes[i]; var ways = new Way[r.ways.Length];
                for (int k = 0; k < ways.Length; k++) ways[k] = new Way { Name = r.ways[k].name, Km = r.ways[k].km, Seconds = r.ways[k].secs, Line = new Polyline(r.ways[k].p) };
                var l = ways[0].Line; Routes[i] = new Route { Id = r.id, From = r.from, To = r.to, Told = r.suggest, Ways = ways, FinishX = l.X[l.X.Length - 1], FinishY = l.Y[l.Y.Length - 1] };
            }
            Shore = new Polyline(d.water);
            Holes = new Pothole[d.holes.Length / 3]; holeCells = new List<int>[cols * rows];
            for (int i = 0; i < Holes.Length; i++)
            {
                var h = Holes[i] = new Pothole { X = d.holes[3 * i] / 10.0, Y = d.holes[3 * i + 1] / 10.0, R = d.holes[3 * i + 2] / 10.0 };
                Fill(holeCells, i, h.X - 3, h.Y - 3, h.X + 3, h.Y + 3);
            }
            // speed humps on the smaller two-way streets, away from junctions
            var humps = new List<Hump>(); humpCells = new List<int>[cols * rows];
            for (int i = 0; i < Strips.Length; i++)
            {
                var s = Strips[i]; if (s.OneWay || s.Lanes > 2 || s.Class != "residential" && s.Class != "unclassified" && s.Class != "tertiary") continue;
                for (double at = 45 + i % 5 * 9; at < s.Line.Length - 35; at += 150)
                {
                    s.Line.Sample(at, out var x, out var y, out var tx, out var ty); if (RoadGapExcept(x, y, i) < 7) continue;
                    Fill(humpCells, humps.Count, x - s.Half - 1, y - s.Half - 1, x + s.Half + 1, y + s.Half + 1); humps.Add(new Hump { X = x, Y = y, Tx = tx, Ty = ty, Half = s.Half });
                }
            }
            Humps = humps.ToArray();
            leftCells = new List<int>[cols * rows]; int step = 2 + Routes.Length; for (int i = 0; i < d.left.Length; i += step) Fill(leftCells, i, d.left[i] - 48, d.left[i + 1] - 48, d.left[i] + 48, d.left[i + 1] + 48);
            Police = new PoliceZone[d.police.Length / 4];
            for (int i = 0; i < Police.Length; i++)
            {
                double tx = d.police[4 * i + 2], ty = d.police[4 * i + 3], n = Math.Sqrt(tx * tx + ty * ty);
                Police[i] = new PoliceZone { X = d.police[4 * i] / 10.0, Y = d.police[4 * i + 1] / 10.0, Tx = tx / n, Ty = ty / n }; Kerb(Police[i], 0, 0.7, out Police[i].Px, out Police[i].Py);
            }
            // traffic lights, and for each road the ones along it, nearest to its beginning first
            var li = d.lights ?? new int[0]; Lights = new TrafficLight[li.Length / 6]; var along = new List<TrafficLight>[Strips.Length]; for (int i = 0; i < Lights.Length; i++)
            {
                int o = i * 6; var q = Lights[i] = new TrafficLight { Junction = li[o], Strip = li[o + 1], Dir = li[o + 2], S = li[o + 3] / 10.0, Group = li[o + 4], Side = li[o + 5] / 10.0, HasPole = li[o + 5] != 0 };
                Strips[q.Strip].Line.Sample(q.S, out q.X, out q.Y, out q.Tx, out q.Ty); q.Tx *= q.Dir; q.Ty *= q.Dir; q.Px = q.X - q.Ty * q.Side; q.Py = q.Y + q.Tx * q.Side;
                var l = along[q.Strip] ??= new List<TrafficLight>(); int at = l.Count; while (at > 0 && l[at - 1].S > q.S) at--; l.Insert(at, q);
            }
            LightsOn = new TrafficLight[Strips.Length][]; for (int i = 0; i < along.Length; i++) LightsOn[i] = along[i] == null ? NoLights : along[i].ToArray();
            Net = new RoadNet(this);
            // what stands beside the road and stops a vehicle: trunks, poles, stalls, the columns of flyovers
            var posts = new List<Post>(); postCells = new List<int>[cols * rows]; void Stands(double x, double y, double r, bool onRoad = false) { double g = RoadGap(x, y, out _); if (!onRoad && g - r < 0.3 || g > Verge + 1) return; Fill(postCells, posts.Count, x - 4, y - 4, x + 4, y + 4); posts.Add(new Post { X = x, Y = y, R = r }); }
            var t = d.trees; for (int i = 0; i + 3 < t.Length; i += 4) if (t[i + 3] < 4) Stands(t[i] / 10.0, t[i + 1] / 10.0, t[i + 3] == 0 ? 0.4 : t[i + 3] == 1 ? 0.27 : 0.8);
            foreach (var q in TownMesh.Poles(this)) Stands(q.X, q.Y, 0.17); foreach (var q in MapMesh.Columns(this)) Stands(q.X, q.Y, 0.65); foreach (var q in d.signs) Stands(q.x / 10.0, q.y / 10.0, 0.08); foreach (var q in Lights) if (q.HasPole) Stands(q.Px, q.Py, 0.13); foreach (var q in Boards) Stands(q.x / 10.0, q.y / 10.0, q.n == "billboard" ? 0.4 : 0.2);
            foreach (var q in d.waits ?? new SpotData[0])
            {   // daladala stops: the shelter, its sign and the seller's table (Stations.cs)
                double l = Math.Sqrt((double)q.tx * q.tx + (double)q.ty * q.ty), fx = q.tx / l, fy = q.ty / l, x = q.x / 10.0, y = q.y / 10.0; if (q.d < 10) { Stands(x, y, 0.12); continue; } bool big = q.d > 40; void At(double side, double front, double r) => Stands(x + fy * side + fx * front, y - fx * side + fy * front, r);
                for (int i = 0; i < 4; i++) At((big ? -1.2 : 0) + (i - 1.5) * 1.35, -0.05, 0.85); if (big) { At(2.0, 0.75, 0.12); At(3.4, 0.2, 0.75); }
            }
            foreach (var z in Police) { Stands(z.Px, z.Py, 0.35); Kerb(z, 7, 1.7, out double px, out double py); Stands(px, py, 1.1); }
            var blocks = d.blocks ?? new int[0]; for (int i = 0; i + 3 < blocks.Length; i += 4) foreach (int e in new[] { -1, 1 }) Stands(blocks[i] / 10.0 + e * 0.5 * blocks[i + 2] / 1000.0, blocks[i + 1] / 10.0 + e * 0.5 * blocks[i + 3] / 1000.0, 0.25, true); // the concrete between cars and buses at Jangwani
            Posts = posts.ToArray(); Populate();
        }

        /// <summary>Tall signs with the name of a place, and billboards. Never null.</summary>
        public SpotData[] Boards => Data.boards ?? NoBoards; static readonly SpotData[] NoBoards = new SpotData[0];
        public readonly TrafficLight[] Lights; /// <summary>The lights along each road, in order of S, for both directions. Never null.</summary>
        public readonly TrafficLight[][] LightsOn; static readonly TrafficLight[] NoLights = new TrafficLight[0];
        // One round of a junction in ticks: the main road drives, amber, everybody waits, the road across drives, amber, everybody waits. People crossing get a shorter turn.
        const int Main = 10 * Race.Hz, Across = 7 * Race.Hz, People = 5 * Race.Hz, Amber = 2 * Race.Hz, Wait = 3 * Race.Hz / 2;
        /// <summary>What a light shows at a tick of the race: 0 green, 1 amber, 2 red. Whole numbers only, so everybody sees the same.</summary>
        public static int Shows(TrafficLight q, int tick)
        {
            int other = q.Group == 2 ? People : Across, main = q.Group == 2 ? 2 * Main : Main, round = main + other + 2 * Amber + 2 * Wait, t = (int)((tick + q.Junction * 437L) % round); if (t < 0) t += round;
            if (q.Group == 1) { t -= main + Amber + Wait; return t < 0 ? 2 : t < other ? 0 : t < other + Amber ? 1 : 2; }
            return t < main ? 0 : t < main + Amber ? 1 : 2;
        }
        public static bool Red(TrafficLight q, int tick) => Shows(q, tick) == 2;

        /// <summary>How far from the tarmac a vehicle can ever get, in metres.</summary>
        public const double Verge = 8.5;
        /// <summary>Things beside the road that a vehicle cannot drive through.</summary>
        public class Post { public double X, Y, R; }
        public readonly Post[] Posts; readonly List<int>[] postCells; public List<int> PostsNear(double x, double y) => At(postCells, x, y);
        /// <summary>Distance to the side of a ramp or a low bridge, for a vehicle on the ground beside it, and the way from it to here. 99 when there is none: further up it stands on columns and you can pass below.</summary>
        public double RampGap(double x, double y, double level, out double nx, out double ny)
        {
            double best = 99; nx = ny = 0; foreach (int v in At(roadCells, x, y)) { if (Strips[v >> 12].Up == null) continue; double g = Piece(v, x, y, out double lift, out double ex, out double ey) - 0.9; if (lift - level < 0.25 || lift > MapMesh.Open || g >= best) continue; best = g; nx = ex; ny = ey; }
            return best;
        }

        readonly GroundData land;
        /// <summary>How high the ground is above the sea, in metres. Each square of the grid is two flat triangles, the same ones as on screen.</summary>
        public double Ground(double x, double y)
        {
            if (land == null) return 0; double u = Math.Max(0, Math.Min(land.cols - 1.001, (x - land.x / 10.0) * 10 / land.step)), v = Math.Max(0, Math.Min(land.rows - 1.001, (y - land.y / 10.0) * 10 / land.step));
            int i = (int)u, j = (int)v, k = j * land.cols + i; u -= i; v -= j; double a = land.h[k], b = land.h[k + 1], c = land.h[k + land.cols], d = land.h[k + land.cols + 1]; return (u + v < 1 ? a + (b - a) * u + (c - a) * v : d + (c - d) * (1 - u) + (b - d) * (1 - v)) / 100;
        }
        /// <summary>The floor of a building on a slope lies level with the highest ground along its front, the side nearest a road. Lower ground shows the base of its walls.</summary>
        public double FloorOf(Building b)
        {
            if (!double.IsNaN(b.Floor)) return b.Floor; if (b.Behind) return b.Floor = Ground(b.X, b.Y); double near = 1e9, high = 0;
            for (int k = 0; k < 4; k++)
            {
                double s = k % 2 == 0 ? 1 : -1, fx = k < 2 ? b.Ux * b.W * s : -b.Uy * b.D * s, fy = k < 2 ? b.Uy * b.W * s : b.Ux * b.D * s, ax = k < 2 ? -b.Uy * b.D : b.Ux * b.W, ay = k < 2 ? b.Ux * b.D : b.Uy * b.W, x = b.X + fx, y = b.Y + fy, l = Math.Max(1e-6, Math.Sqrt(fx * fx + fy * fy)), g = RoadGap(x + fx / l * 2, y + fy / l * 2, out _);
                if (g < near) { near = g; high = Math.Max(Ground(x, y), Math.Max(Ground(x + ax, y + ay), Ground(x - ax, y - ay))); }
            }
            return b.Floor = near > 90 ? Ground(b.X, b.Y) : high;
        }
        /// <summary>The same for a landmark, which looks along (tx, ty). The bridge and its toll gate stand on the road.</summary>
        public double FloorOf(SpotData q)
        {
            double l = Math.Sqrt((double)q.tx * q.tx + (double)q.ty * q.ty), tx = q.tx / l, ty = q.ty / l, x = q.x / 10.0, y = q.y / 10.0; if (q.n == "landmark_nyerere" || q.n == "landmark_toll" || q.n == "landmark_tanzanite" || q.n == "bridge_fork") { double lift = 0; foreach (int v in RoadsNear(x, y)) lift = Math.Max(lift, LiftOn(v >> 12, x, y)); return Ground(x, y) + lift; }
            double fx = x + tx * q.w / 10.0, fy = y + ty * q.w / 10.0, d = q.d / 10.0; return Math.Max(Ground(fx, fy), Math.Max(Ground(fx - ty * d, fy + tx * d), Ground(fx + ty * d, fy - tx * d)));
        }
        /// <summary>The floor of whatever stands at a point, for a name on its wall. The ground when nothing does.</summary>
        public double FloorAt(double x, double y)
        {
            foreach (int i in BuildingsNear(x, y)) { var b = Buildings[i]; double dx = x - b.X, dy = y - b.Y; if (b.Style != 10 && Math.Abs(dx * b.Ux + dy * b.Uy) < b.W + 0.5 && Math.Abs(-dx * b.Uy + dy * b.Ux) < b.D + 0.5) return FloorOf(b); }
            foreach (var q in Data.landmarks) { double l = Math.Sqrt((double)q.tx * q.tx + (double)q.ty * q.ty), dx = x - q.x / 10.0, dy = y - q.y / 10.0, a = (dx * q.tx + dy * q.ty) / l, c = (-dx * q.ty + dy * q.tx) / l; if (Math.Abs(a) < q.w / 10.0 + 1 && Math.Abs(c) < q.d / 10.0 + 1) return FloorOf(q); }
            return Ground(x, y);
        }
        /// <summary>Roads further than this above or below you are on another floor: you cannot get there from here.</summary>
        public const double Reach = 0.7;
        /// <summary>The road under a vehicle that is 'level' metres above the ground: the one it is already on if it still is, and otherwise the nearest on this floor. Gives the distance to the road's edge, and moves level along with the road.</summary>
        public double Under(double x, double y, ref double level, out int strip)
        {
            double gap = 99, best = 1e9, to = level; int on = -1; strip = -1; double any = 1e9, back = 0;
            foreach (int v in At(roadCells, x, y))
            {
                double g = Piece(v, x, y, out double lift, out _, out _), off = Math.Abs(lift - level); if (g < 2 && off < any) { any = off; back = lift; } if (off > Reach) continue; if (g < gap) { gap = g; strip = v >> 12; }
                double half = Strips[v >> 12].Half, score = g > 0.3 ? 10 + g : off + 0.8 * (g + half) / half; // where two roads part on a ramp, you are on the one whose middle is nearer
                     if (score < best) { best = score; to = lift; on = v >> 12; }
            }
            if (strip < 0 && any < 1e9 && level > Reach) { level = back; return Under(x, y, ref level, out strip); }
            level = on >= 0 && Strips[on].Up != null ? LiftOn(on, x, y, level) : to; return gap;
        }
        /// <summary>How high above the ground the underside of a flyover over your head is, or 1000 under the open sky. For the camera only.</summary>
        public double RoofAt(double x, double y, double level)
        {
            double low = 1000; foreach (int v in At(roadCells, x, y)) { if (Strips[v >> 12].Up == null) continue; double g = Piece(v, x, y, out double lift, out _, out _); if (g < 1.5 && lift > level + 3) low = Math.Min(low, lift - MapMesh.Thick); }
            return low;
        }
        /// <summary>How high one road runs above the ground at the place on it nearest to a point.</summary>
        public double LiftOn(int strip, double x, double y)
        {
            if (strip < 0 || Strips[strip].Up == null) return 0; double best = 1e9, z = 0; foreach (int v in At(roadCells, x, y)) { if (v >> 12 != strip) continue; double g = Piece(v, x, y, out double lift, out _, out _); if (g < best) { best = g; z = lift; } }
            return z;
        }
        /// <summary>The same for a vehicle on that road at about this height.</summary>
        public double LiftOn(int strip, double x, double y, double level)
        {
            if (strip < 0 || Strips[strip].Up == null) return 0; double all = 0, sum = 0, half = Strips[strip].Half; foreach (int v in At(roadCells, x, y))
            {   // in a bend two pieces of the road are equally near: it goes from one to the other smoothly, without a step
                if (v >> 12 != strip) continue; double far = Piece(v, x, y, out double lift, out _, out _) + half, q = 1 / (far * far + 0.5); if (Math.Abs(lift - level) > Reach * 2) continue; q *= q; q *= q; all += q; sum += q * lift;
            }
            return all > 0 ? sum / all : level;
        }
        /// <summary>Distance from a point to the edge of one straight piece of road, how high the road is there, and the way from its middle to the point.</summary>
        double Piece(int v, double x, double y, out double lift, out double nx, out double ny)
        {
            var st = Strips[v >> 12]; int k = v & 4095; var l = st.Line; double ax = l.X[k - 1], ay = l.Y[k - 1], dx = l.X[k] - ax, dy = l.Y[k] - ay, q = dx * dx + dy * dy, t = q > 0 ? Math.Max(0, Math.Min(1, ((x - ax) * dx + (y - ay) * dy) / q)) : 0, ex = x - ax - t * dx, ey = y - ay - t * dy, far = Math.Sqrt(ex * ex + ey * ey);
            lift = st.Up == null ? 0 : st.Up[k - 1] + (st.Up[k] - st.Up[k - 1]) * t; nx = far > 0 ? ex / far : 0; ny = far > 0 ? ey / far : 0; return far - st.Half;
        }

        void Fill(List<int>[] g, int v, double x0, double y0, double x1, double y1)
        {
            int a = Math.Max(0, (int)((x0 - minX) / Cell)), b = Math.Min(cols - 1, (int)((x1 - minX) / Cell)), c = Math.Max(0, (int)((y0 - minY) / Cell)), e = Math.Min(rows - 1, (int)((y1 - minY) / Cell));
            for (int j = c; j <= e; j++) for (int i = a; i <= b; i++) (g[j * cols + i] ??= new List<int>()).Add(v);
        }
        static readonly List<int> None = new List<int>();
        List<int> At(List<int>[] g, double x, double y)
        {
            if (x < minX || y < minY) return None; int i = (int)((x - minX) / Cell), j = (int)((y - minY) / Cell);
            return i >= cols || j >= rows ? None : g[j * cols + i] ?? None;
        }
        /// <summary>The first free place beside the road next to a policeman: 'on' metres further along, 'gap' metres from the tarmac. Left side of the traffic if there is room.</summary>
        public void Kerb(PoliceZone z, double on, double gap, out double px, out double py)
        {
            for (int k = 0; k < 14; k++) for (int side = -1; side <= 1; side += 2)
            {   // no room here: try a little further along, forwards and back
                double at = on + (k + 1) / 2 * 5 * (k % 2 == 0 ? 1 : -1);
                for (double o = 2; o < 22; o += 0.25) { px = z.X + z.Tx * at - z.Ty * o * side; py = z.Y + z.Ty * at + z.Tx * o * side; if (RoadGap(px, py, out _) >= gap) { if (!Blocked(px, py, 0.4)) return; break; } }
            }
            px = z.X + z.Tx * on + z.Ty * 6; py = z.Y + z.Ty * on - z.Tx * 6;
        }
        internal bool Blocked(double x, double y, double more)
        {
            foreach (int i in BuildingsNear(x, y)) { var b = Buildings[i]; double dx = x - b.X, dy = y - b.Y; if (Math.Abs(dx * b.Ux + dy * b.Uy) < b.W + more && Math.Abs(-dx * b.Uy + dy * b.Ux) < b.D + more) return true; }
            return false;
        }
        /// <summary>True when no building stands between two points.</summary>
        public bool Clear(double ax, double ay, double bx, double by)
        {
            double dx = bx - ax, dy = by - ay; int n = (int)(Math.Sqrt(dx * dx + dy * dy) / 1.5) + 1;
            for (int i = 1; i < n; i++) if (Blocked(ax + dx * i / n, ay + dy * i / n, 0)) return false; return true;
        }
        /// <summary>What a driver at x, y heading (hx, hy) is doing wrong by being on this road. Where roads cross, any road that allows it is enough.</summary>
        public Offence RoadRule(double x, double y, double hx, double hy, double level = 0)
        {
            var found = Offence.None;
            foreach (int v in At(roadCells, x, y))
            {
                var st = Strips[v >> 12]; int k = v & 4095; var l = st.Line; double ax = l.X[k - 1], ay = l.Y[k - 1], dx = l.X[k] - ax, dy = l.Y[k] - ay, q = dx * dx + dy * dy; if (q < 1e-6) continue;
                double t = Math.Max(0, Math.Min(1, ((x - ax) * dx + (y - ay) * dy) / q)), ex = x - ax - t * dx, ey = y - ay - t * dy; if (ex * ex + ey * ey > st.Half * st.Half) continue; if (st.Up != null || level > Reach) { double lift = st.Up == null ? 0 : st.Up[k - 1] + (st.Up[k] - st.Up[k - 1]) * t; if (Math.Abs(lift - level) > Reach) continue; }
                if (st.Class == "busway") { if (found == Offence.None) found = Offence.BusLane; continue; }
                if (!st.OneWay || (dx * hx + dy * hy) / Math.Sqrt(q) > -0.7) return Offence.None; found = Offence.WrongWay;
            }
            return found;
        }

        public List<int> HumpsNear(double x, double y) => At(humpCells, x, y);
        public List<int> HolesNear(double x, double y) => At(holeCells, x, y);
        public List<int> BuildingsNear(double x, double y) => At(buildingCells, x, y);

        /// <summary>Distance to the nearest road edge: negative on the tarmac, 99 when no road is near.</summary>
        public double RoadGap(double x, double y, out int strip) => Gap(x, y, -1, out strip, out _, out _);
        /// <summary>The same, with the way from the nearest road's middle line to here.</summary>
        public double RoadGap(double x, double y, out double nx, out double ny) => Gap(x, y, -1, out _, out nx, out ny);
        /// <summary>The same, counting only roads on the floor you are on.</summary>
        public double RoadGapAt(double x, double y, double level, out double nx, out double ny) => Gap(x, y, -1, out _, out nx, out ny, level);
        /// <summary>The same, and which road that is.</summary>
        public double RoadGapAt(double x, double y, double level, out double nx, out double ny, out int strip) => Gap(x, y, -1, out strip, out nx, out ny, level);
        public double RoadGapExcept(double x, double y, int skip, out int strip) => Gap(x, y, skip, out strip, out _, out _);
        public double RoadGapExcept(double x, double y, int skip, double level = -1) => Gap(x, y, skip, out _, out _, out _, level);
        /// <summary>Which way a road runs at the place on it nearest to a point.</summary>
        public void Along(int strip, double x, double y, out double tx, out double ty)
        {
            var l = Strips[strip].Line; double best = 1e18; tx = 1; ty = 0; for (int k = 1; k < l.X.Length; k++)
            {
                double ax = l.X[k - 1], ay = l.Y[k - 1], dx = l.X[k] - ax, dy = l.Y[k] - ay, q = dx * dx + dy * dy; if (q <= 0) continue; double t = Math.Max(0, Math.Min(1, ((x - ax) * dx + (y - ay) * dy) / q)), ex = x - ax - t * dx, ey = y - ay - t * dy, far = ex * ex + ey * ey;
                if (far < best) { best = far; double n = Math.Sqrt(q); tx = dx / n; ty = dy / n; }
            }
        }
        double Gap(double x, double y, int skip, out int strip, out double nx, out double ny, double level = -1)
        {
            double best = 99; strip = -1; nx = ny = 0;
            foreach (int v in At(roadCells, x, y))
            {
                if (v >> 12 == skip) continue; double g = Piece(v, x, y, out double lift, out double ex, out double ey); if (level >= 0 && Math.Abs(lift - level) > Reach) continue;
                if (g < best) { best = g; strip = v >> 12; if (ex != 0 || ey != 0) { nx = ex; ny = ey; } }
            }
            return best;
        }

        /// <summary>About how many seconds of good driving are left from here to the finish, by the best road. -1 when far from any street. For positions on screen, never for scores.</summary>
        public double SecondsLeft(int route, double x, double y)
        {
            double best = 1e9, v = -1; var l = Data.left; foreach (int i in At(leftCells, x, y)) { double dx = l[i] - x, dy = l[i + 1] - y, q = dx * dx + dy * dy; if (q < best) { best = q; v = l[i + 2 + route]; } }
            return v;
        }

        /// <summary>A river and half its width.</summary>
        public class River { public Polyline Line; public double Half; }
        List<River> rivers;
        public List<River> Rivers { get { if (rivers == null) { rivers = new List<River>(); foreach (var q in Data.rivers ?? new BandData[0]) rivers.Add(new River { Line = new Polyline(q.p), Half = q.hw / 10.0 }); } return rivers; } }
        /// <summary>True over a river or its banks. Only for looks: where a bridge is open underneath.</summary>
        public bool OverRiver(double x, double y)
        {
            foreach (var r in Rivers)
            {
                var l = r.Line; double h = r.Half + 5; if (x < l.MinX - h || x > l.MaxX + h || y < l.MinY - h || y > l.MaxY + h) continue;
                for (int i = 1; i < l.X.Length; i++) { double dx = l.X[i] - l.X[i - 1], dy = l.Y[i] - l.Y[i - 1], q = dx * dx + dy * dy, t = q < 1e-9 ? 0 : Math.Max(0, Math.Min(1, ((x - l.X[i - 1]) * dx + (y - l.Y[i - 1]) * dy) / q)), ex = x - l.X[i - 1] - t * dx, ey = y - l.Y[i - 1] - t * dy; if (ex * ex + ey * ey < h * h) return true; }
            }
            return false;
        }

        public bool InWater(double x, double y)
        {
            if (x < Shore.MinX || x > Shore.MaxX || y < Shore.MinY || y > Shore.MaxY) return false;
            bool c = false; var X = Shore.X; var Y = Shore.Y;
            for (int i = 0, j = X.Length - 1; i < X.Length; j = i++)
                if ((Y[i] > y) != (Y[j] > y) && x < (X[j] - X[i]) * (y - Y[i]) / (Y[j] - Y[i]) + X[i]) c = !c;
            return c;
        }
    }
}
