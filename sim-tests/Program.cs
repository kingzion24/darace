using System.Collections.Generic;
// dotnet run --project sim-tests : drives every route with every vehicle and checks the score rules.
using System; using System.IO; using System.Linq; using System.Threading; using System.Threading.Tasks; using System.Text.Json; using System.Diagnostics; using Darace.Sim;
class Program
{
    static int bad; [ThreadStatic] static List<string> said; // the towns are tested side by side, and each reports when it is done
    static void Say(string line) { if (said == null) lock (typeof(Program)) Console.WriteLine(line); else said.Add(line); }
    /// <summary>Traffic lights: roads that cross never have green together, everybody gets a turn, and each stop line lies on its own road before the junction. Millennium to Kawe and Ubungo to Tabata are the trips that the open map has no lights on.</summary>
    static void Lights(World w)
    {
        int clash = 0, off = 0, never = 0, order = 0; foreach (var l in w.LightsOn) for (int i = 1; i < l.Length; i++) if (l[i].S < l[i - 1].S) order++;
        foreach (var g in w.Lights.GroupBy(q => q.Junction)) { var turns = new HashSet<int>(); for (int t = 0; t < 3600; t += 5) { var go = g.Where(q => World.Shows(q, t) < 2).Select(q => q.Group).Distinct().ToList(); if (go.Count > 1) clash++; turns.UnionWith(go); } if (turns.Count != g.Select(q => q.Group).Distinct().Count()) never++; }
        foreach (var q in w.Lights) { var s = w.Strips[q.Strip]; if (q.S <= 0 || q.S >= s.Line.Length || s.OneWay && q.Dir < 0 || s.LiftAt(q.S) > 0.5) off++; }
        Check((w.Lights.Length > 0 || w.Routes[0].Id == "millennium-kawe" || w.Routes[0].Id == "ubungo-tabata") && clash + off + never + order == 0, $"{w.Lights.Length} traffic lights at {w.Lights.Select(q => q.Junction).Distinct().Count()} places ({clash} clashes, {off} off the road, {never} stuck, {order} out of order)");
    }
    static void Check(bool ok, string what) { Say((ok ? "ok    " : "FAIL  ") + what); if (!ok) Interlocked.Increment(ref bad); }
    /// <summary>Files the game fetches: Unzip gives the same as .NET's own, and notices when one was cut short or damaged.</summary>
    static void Packed(string dir)
    {
        int wrong = 0, missed = 0, files = 0; foreach (var f in Directory.GetFiles(dir, "*.pack").Concat(Directory.GetFiles(Path.Combine(dir, "../Landmarks"), "*.pack")))
        {
            files++; var b = File.ReadAllBytes(f); var o = new MemoryStream(); using (var z = new System.IO.Compression.GZipStream(new MemoryStream(b), System.IO.Compression.CompressionMode.Decompress)) z.CopyTo(o); if (!o.ToArray().AsSpan().SequenceEqual(Unzip.Open(b))) wrong++; if (Unzip.Open(o.ToArray()).Length != o.Length) wrong++;
            for (int i = 1; i < 4; i++) try { Unzip.Open(b[..(b.Length * i / 4)]); missed++; } catch (FormatException) { }
        }
        foreach (var level in new[] { System.IO.Compression.CompressionLevel.NoCompression, System.IO.Compression.CompressionLevel.Fastest }) foreach (int n in new[] { 1, 40, 70000, 200000 }) { var d = new byte[n]; new Random(n).NextBytes(d); if (n == 40) Array.Clear(d); var o = new MemoryStream(); using (var z = new System.IO.Compression.GZipStream(o, level)) z.Write(d); if (!Unzip.Open(o.ToArray()).AsSpan().SequenceEqual(d)) wrong++; }
        Check(files > 40 && wrong + missed == 0, $"{files} packed files open ({wrong} wrong, {missed} cut short and not noticed)");
    }
    static int Main(string[] a)
    {
        string dir = AppContext.BaseDirectory; while (!Directory.Exists(Path.Combine(dir, "unity/Assets/Resources/Maps"))) dir = Path.GetDirectoryName(dir);
        T Read<T>(string name) => JsonSerializer.Deserialize<T>(Unzip.Open(File.ReadAllBytes(Path.Combine(dir, "unity/Assets", name))), new JsonSerializerOptions { IncludeFields = true });
        Packed(Path.Combine(dir, "unity/Assets/StreamingAssets/Maps")); Handling(); Slopes(); Sky(); // give the name of a race to test only that one
        Parallel.ForEach(Read<RaceList>("Resources/Maps/races.json").races.Where(r => a.Length == 0 || a.Contains(r.id)), r => { said = new List<string>(); try { Town(new World(Read<MapData>($"StreamingAssets/Maps/{r.id}.pack")), new World(Read<MapData>($"StreamingAssets/Maps/{r.id}.pack"), look: false), r); } catch (Exception e) { Check(false, r.id + ": " + e); } var all = said; said = null; lock (typeof(Program)) foreach (var line in all) Console.WriteLine(line); });
        return bad == 0 ? 0 : 1;
    }

    /// <summary>What Skyline says is behind buildings really is: the straight line from the eye to its top goes through one, or past it by less than 10 cm. That is as fine as its lines of sight are.</summary>
    static void Hidden(World w)
    {
        var line = w.Routes[0].Ways[0].Line; var sky = new Skyline(); var all = new bool[w.Buildings.Length]; Array.Fill(all, true); int asked = 0, hidden = 0, wrong = 0;
        for (double s = 50; s < line.Length; s += line.Length / 12)
        {
            line.Sample(s, out var ex, out var ey, out _, out _); double ez = w.Ground(ex, ey) + 5.6; if (w.OverRiver(ex, ey)) continue; sky.Look(w, ex, ey, ez, all); var near = w.Buildings.Where(b => Math.Abs(b.X - ex) < 230 && Math.Abs(b.Y - ey) < 230).ToList();
            foreach (var b in near)
            {
                double top = w.FloorOf(b) + b.H; if (Math.Sqrt((b.X - ex) * (b.X - ex) + (b.Y - ey) * (b.Y - ey)) < 25) continue; asked++; if (!sky.Hides(new Bulk { X0 = (float)b.X - 1, X1 = (float)b.X + 1, Y0 = (float)b.Y - 1, Y1 = (float)b.Y + 1, Top = (float)top })) continue; hidden++;
                bool met = false; for (int k = 1; k < 2000 && !met; k++) { double t = k / 2000.0, x = ex + (b.X - ex) * t, y = ey + (b.Y - ey) * t, z = ez + (top - ez) * t; foreach (var q in near) if (q != b && Math.Abs((x - q.X) * q.Ux + (y - q.Y) * q.Uy) < q.W + 0.1 && Math.Abs(-(x - q.X) * q.Uy + (y - q.Y) * q.Ux) < q.D + 0.1 && z < w.FloorOf(q) + q.H) { met = true; break; } }
                if (!met) wrong++;
            }
        }
        Check(wrong == 0 && hidden * 5 > asked, $"{hidden} of {asked} buildings round the road are behind others, {wrong} of them wrongly");
    }

    static void Town(World w, World server, RaceInfo info)
    {
        Say($"---- {info.from} to {info.to}: {w.Strips.Length} streets, {w.Buildings.Length} buildings"); Check(w.Routes[0].Id == info.id, "the map is the one the menu names"); Lights(w); double wide = w.Strips.Max(s => Math.Max(Math.Max(w.MidX - s.Line.MinX, s.Line.MaxX - w.MidX), Math.Max(w.MidY - s.Line.MinY, s.Line.MaxY - w.MidY))); Check(wide + 20 < short.MaxValue / 4.0 && server.MidX == w.MidX && server.MidY == w.MidY, $"ghosts can be stored everywhere on the map ({wide:0} m from its middle, at most {short.MaxValue / 4} fit)");
        Hidden(w); var took = new double[3];
        for (int route = 0; route < w.Routes.Length; route++) for (int v = 0; v < 3; v++)
        {
            var best = (t: int.MaxValue, b: new byte[0], crash: 0, slip: 0, resc: 0, top: 0.0);
            foreach (double care in new[] { 0.8, 0.9, 1.0, 1.1 })
            {
                var r = new Race(w, route, v); var bot = new Bot(r) { Care = care }; var rec = new Replay(); int crash = 0, slip = 0, resc = 0; double top = 0;
                while (!r.Finished && r.Tick < Slowest) { var i = bot.Next(); rec.Add(i); r.Step(i); top = Math.Max(top, r.Speed); foreach (var e in r.Events) { if (e.Kind == EventKind.Crash) crash++; if (e.Kind == EventKind.Slip) slip++; if (e.Kind == EventKind.Rescue) { resc++; Say($"   rescue t={r.Tick} at {e.X:0},{e.Y:0}"); } } }
                if (r.Finished && r.Tick < best.t) best = (r.Tick, rec.ToBytes(), crash, slip, resc, top);
            }
            took[0] += best.t; string id = w.Routes[route].Id + "/" + VehicleSpec.All[v].Id;
            Check(best.t < Slowest, $"{id} finishes: {best.t / 60.0:0.00}s, {best.crash} crashes, {best.slip} slips, {best.resc} rescues, top {best.top:0} m/s, replay {best.b.Length} bytes");
            for (int way = 1; way < 3; way++) { var r = new Race(w, route, v); var bot = new Bot(r, way) { Care = 0.9 }; while (!r.Finished && r.Tick < Slowest) r.Step(bot.Next()); took[way] += r.Tick; Check(r.Finished, $"{id} via {w.Routes[route].Ways[way].Name}: {r.Tick / 60.0:0.0}s"); }
            var free = new Race(w, route, v, false); var fb = new Bot(free); while (!free.Finished && free.Tick < Slowest) free.Step(fb.Next());
            Say($"      empty road: {free.Tick / 60.0:0.00}s");
            if (best.b.Length == 0) continue;
            var sw = Stopwatch.StartNew(); int again = Replay.Verify(server, route, v, best.b); Check(again == best.t, $"{id} replays to the same tick on the score server ({sw.ElapsedMilliseconds} ms)");
            Check(Replay.Verify(w, route, (v + 1) % 3, best.b) != best.t, id + " replay does not count for another vehicle");
        }
        int told = Array.IndexOf(w.Routes[0].Ways, w.Routes[0].Suggested); double most = took.Min(); Check(took[told] > most * 1.02, $"another road is faster than the suggested {w.Routes[0].Suggested.Name}, by {(took[told] / most - 1) * 100:0}% on average");
        Platforms(w); Patience(w, server); Swerving(w, server); Police(w); Crashes(w); Pedals(w); Cars(w); Jams(w); Steering(w); Guides(w); Hills(w); Flyovers(w); Beside(w); Mwendokasi(w); People(w, info.id);
        Check(Replay.Verify(w, 0, 0, new byte[] { 255, 255, 255, 255, 255, 255 }) == -1, "garbage replay is refused");
        Check(Replay.Verify(w, 0, 0, new byte[] { 80 }) == -1, "unfinished replay is refused");
    }

    /// <summary>The people in the street: nobody stands in a wall, hitting one costs four seconds, creeping through them costs nothing, and Kariakoo is fuller than anywhere else.</summary>
    static void People(World w, string id)
    {
        int inWall = 0, room = 0; for (int i = 0; i < w.Folks.Length; i += 7)
        {
            var f = w.Folks[i]; w.Settle(f); if (f.None) continue; room++; var st = w.Strips[f.Strip]; foreach (double s in new[] { f.Lo, f.S, f.Hi }) { st.Line.Sample(s, out var x, out var y, out var tx, out var ty); double side = f.Kind == Folk.Across ? st.Half + 0.6 : f.Side; if (w.Blocked(x - ty * side, y + tx * side, 0.2)) inWall++; }
        }
        Check(room > 200 && inWall == 0, $"{w.Folks.Length} people live along the streets, none of them in a wall");
        for (int v = 0; v < 3; v++)
        {
            int hits = 0, wrong = 0, pushed = 0; double least = 99, most = 0; for (int i = 5, tries = 0; i < w.Folks.Length && tries < (hits > 1 ? 60 : 240); i += w.Folks.Length / 600 + 1)
            {
                var f = w.Folks[i]; w.Settle(f); var st = w.Strips[f.Strip]; if (f.None || f.Kind != Folk.Stands || f.S < 25 || st.Line.Length < f.S + 25) continue; tries++; st.Line.Sample(f.S - 14, out var x, out var y, out var tx, out var ty);
                foreach (double go in new[] { 12.0, 2.0 })
                {
                    var r = new Race(w, 0, v) { X = x - ty * f.Side, Y = y + tx * f.Side, Hx = tx, Hy = ty, Vx = tx * go, Vy = ty * go }; if (w.Blocked(r.X, r.Y, r.V.Radius + 0.3)) break; int held = 0; bool hit = false, shoved = false /* by a car: that says nothing about walking pace */; for (int t = 0; t < 8 * Race.Hz; t++)
                    {
                        r.Step(r.Speed < go ? Input.Gas : Input.None); if (r.Events.Exists(e => e.Kind == EventKind.Busted || e.Kind == EventKind.Crash)) { hit = false; shoved = true; break; } if (r.Events.Exists(e => e.Kind == EventKind.Person)) { if (hit) break; hit = true; } if (hit) { if (r.Held > 0 && Math.Abs(r.Speed) < 1) held++; else if (held > 0) break; }
                    }
                    if (go < Race.Knock) { if (shoved) { } else if (r.Hits > 0) wrong++; else pushed++; } else if (hit && held > 0 && r.Held <= 0) { hits++; least = Math.Min(least, held / 60.0); most = Math.Max(most, held / 60.0); }
                }
            }
            Check(hits > 0 && wrong == 0 && pushed > 0 && least > 3.8 && most < 4.2, $"{VehicleSpec.All[v].Id} hit {hits} people and stood still for {least:0.0} to {most:0.0}s each time; at walking pace {pushed} let it through");
        }
        if (id == "kariakoo-coco") { double start = 0, rest = 0; for (int i = 0; i < w.Strips.Length; i++) { var st = w.Strips[i]; for (double s = 0; s < st.Line.Length; s += 40) { st.Line.Sample(s, out var x, out var y, out _, out _); double far = Math.Sqrt((x - w.Routes[0].Ways[0].Line.X[0]) * (x - w.Routes[0].Ways[0].Line.X[0]) + (y - w.Routes[0].Ways[0].Line.Y[0]) * (y - w.Routes[0].Ways[0].Line.Y[0])); if (far < 200) start = Math.Max(start, st.PeopleAt(s)); else if (far > 700) rest = Math.Max(rest, st.PeopleAt(s)); } } Check(start > 3 * rest, $"Kariakoo has {start * 100:0} people to 100 metres, the fullest place far from it {rest * 100:0}"); }
    }
    /// <summary>The test driver should need far less than the longest a race can last.</summary>
    const int Slowest = 15 * 60 * Race.Hz;
    /// <summary>Somebody who stops for a long while on the way still gets a time, up to the longest a race can last.</summary>
    static void Patience(World w, World server)
    {
        Replay Drive(int wait, out Race r) { r = new Race(w, 0, 1); var bot = new Bot(r) { Care = 0.9 }; var rec = new Replay(); while (!r.Finished && r.Tick < Race.MaxTicks) { var i = r.Tick < wait ? Input.None : bot.Next(); rec.Add(i); r.Step(i); } return rec; }
        Drive(0, out var quick); var slow = Drive(Race.MaxTicks - quick.Tick - 180 * Race.Hz, out var late); Check(late.Finished && late.Tick > Slowest && Replay.Verify(server, 0, 1, slow.ToBytes()) == late.Tick, $"a race of {late.Tick / 3600.0:0.0} minutes gets its time from the score server");
    }
    /// <summary>The score server leaves out the buildings nobody can hit. A driver who often leaves the road, among trees and houses, must get the same time from it.</summary>
    static void Swerving(World w, World server)
    {
        double back = 0; int same = 0, other = 0, cut = w.Buildings.Length - server.Buildings.Length; for (int v = 0; v < 3; v++) for (int way = 0; way < 3; way++)
        {
            var r = new Race(w, 0, v); var bot = new Bot(r, way) { Care = 0.9 }; var rec = new Replay(); uint luck = (uint)(v * 31 + way * 7 + 106); int left = 0; Input pull = Input.None; while (!r.Finished && r.Tick < Race.MaxTicks)
            {
                var i = bot.Next(); luck = luck * 1664525u + 1013904223u; if (left > 0) { left--; i = (i & ~(Input.Left | Input.Right)) | pull; } else if ((luck >> 8) % 500 == 0) { left = 25 + (int)((luck >> 20) % 40); pull = (luck >> 5) % 2 == 0 ? Input.Left : Input.Right; }
                rec.Add(i); double x = r.X, y = r.Y; bool near = w.RoadGapAt(x, y, r.Level, out _, out _, out _) < World.Verge; r.Step(i); foreach (var e in r.Events) if (e.Kind == EventKind.Rescue && near) back = Math.Max(back, Math.Sqrt((x - r.X) * (x - r.X) + (y - r.Y) * (y - r.Y)));
            }
            var check = new Race(server, 0, v); foreach (var k in Replay.Decode(rec.ToBytes())) for (int i = 0; i < k.Value; i++) check.Step(k.Key); if (check.Tick == r.Tick && check.X == r.X && check.Y == r.Y) same++; else other++; // compared also when it never got there
        }
        Check(other == 0 && cut > 0, $"the score server, with {cut} buildings fewer, follows a swerving driver exactly ({same} drives the same, {other} not)"); Check(back < 60, $"a vehicle stuck near a road is put back close by (at most {back:0} m away)");
    }
    /// <summary>Drives past every policeman, wrong way, too fast and politely, starting at different moments of his looking about.</summary>
    static void Police(World w)
    {
        int wrongSeen = 0, wrongMissed = 0, fastSeen = 0, fastMissed = 0, politeStopped = 0, twice = 0, oneWay = 0; double longest = 0, shortest = 99;
        for (int i = 0; i < w.Police.Length; i++)
        {
            var z = w.Police[i]; double gap = w.RoadGap(z.Px, z.Py, out _); if (gap < 0.5) Check(false, $"policeman {i} stands off the tarmac ({gap:0.0})");
            for (int way = 0; way < 3; way++) for (int start = 0; start < 13; start++)
            {
                double s = way == 0 ? -1 : 1, v = way == 2 ? 12 : 22; var r = new Race(w, 0, 0, false) { X = z.X - z.Tx * 55 * s, Y = z.Y - z.Ty * 55 * s, Hx = z.Tx * s, Hy = z.Ty * s, Vx = z.Tx * s * v, Vy = z.Ty * s * v, Tick = start * Race.Hz };
                if (way == 0 && w.RoadRule(z.X, z.Y, r.Hx, r.Hy) != Offence.WrongWay) continue; if (way == 0 && start == 0) oneWay++;
                int stops = 0, still = 0; bool missed = false; for (int t = 0; t < 18 * Race.Hz; t++)
                { r.Step(r.Speed > v ? Input.Brake : Input.Gas); if (r.Held > 0 && r.Speed < 1) still++; foreach (var e in r.Events) { if (e.Kind == EventKind.Busted && r.Cop == i) stops++; if (e.Kind == EventKind.Unseen) missed = true; } double dx = r.X - z.X, dy = r.Y - z.Y; if (dx * dx + dy * dy > 60 * 60) break; }
                if (stops > 1) twice++; if (stops > 0 && still > 0 && r.Held <= 0) { longest = Math.Max(longest, still / 60.0); shortest = Math.Min(shortest, still / 60.0); }
                if (way == 0) { if (stops > 0) wrongSeen++; else if (missed) wrongMissed++; } else if (way == 1) { if (stops > 0) fastSeen++; else fastMissed++; } else if (stops > 0 && r.Caught == Offence.Speeding) politeStopped++;
            }
        }
        Say($"      {w.Police.Length} police, {oneWay} on one-way roads. Wrong way: seen {wrongSeen}, got away {wrongMissed}. Fast: seen {fastSeen}, got away {fastMissed}. Stop {shortest:0.00} to {longest:0.00}s");
        Check(wrongSeen > 0 && wrongMissed > 0, "wrong way is stopped when seen and not when unseen"); Check(fastSeen > 0 && fastMissed > 0, "speeding is stopped when seen and not when unseen");
        Check(politeStopped == 0, "driving under 50 is never stopped for speeding"); Check(twice == 0, "nobody is stopped twice in one go"); Check(shortest > 2.9 && longest < 3.1, "a stop takes 3 seconds");
    }

    /// <summary>Rams the traffic with each vehicle: weight decides who is thrown.</summary>
    static void Crashes(World w)
    {
        var lost = new double[3]; var shoved = new double[3]; int falls = 0, spins = 0; for (int v = 0; v < 3; v++)
        {
            int n = 0; for (int way = 0; way < 3; way++)
            {
                var r = new Race(w, 0, v); var bot = new Bot(r, way) { Care = 1.3 }; for (int t = 0; t < 60 * 200 && !r.Finished; t++)
                {
                    double vx = r.Vx, vy = r.Vy; bool up = r.Down <= 0; var before = new Dictionary<TrafficCar, double>(); foreach (var c in r.Active) if (c.Far < 200) before[c] = c.Now + c.Push; r.Step(bot.Next()); foreach (var e in r.Events) if (e.Kind == EventKind.Fall && v != 2) falls++; if (!up || !r.Events.Exists(e => e.Kind == EventKind.Crash)) continue;
                    TrafficCar hit = null; foreach (var c in r.Active) if (c.Stun > 1.3 && c.Far < 80 && TrafficKind.All[c.Kind].Mass == 1.4) hit = c; if (hit == null || !before.ContainsKey(hit)) continue; n++; double push = hit.Now + hit.Push - before[hit]; lost[v] += Math.Sqrt((r.Vx - vx) * (r.Vx - vx) + (r.Vy - vy) * (r.Vy - vy)); shoved[v] += Math.Sqrt(hit.SideV * hit.SideV + push * push); if (Math.Abs(hit.Spin) > 0.5) spins++;
                }
            }
            if (n > 0) { lost[v] /= n; shoved[v] /= n; } Say($"      {VehicleSpec.All[v].Id} hit {n} cars: it is thrown {lost[v]:0.0} m/s, the car by {shoved[v]:0.0} m/s");
        }
        Say($"      {spins} cars were left spinning"); Check(lost[0] < lost[1] && shoved[0] > shoved[1], "a daladala shoves a car, a boda bounces off it"); Check(falls == 0 && spins > 0, "the boda and the daladala stay up in a crash, and cars hit off centre spin");
    }

    /// <summary>Gas, letting go, brake and reverse.</summary>
    static void Pedals(World w)
    {
        // on the straightest 160 metres of the race: some races start in a roundabout
        var l = w.Routes[0].Ways[0].Line; double at = 0, best = -1; for (double q = 0; q < l.Length - 170; q += 20) { double worst = 1; l.Sample(q, out _, out _, out var ax, out var ay); for (double k = 10; k <= 160; k += 10) { l.Sample(q + k, out _, out _, out var bx, out var by); worst = Math.Min(worst, ax * bx + ay * by); } if (worst > best) { best = worst; at = q; } }
        l.Sample(at, out var sx, out var sy, out var hx, out var hy); for (int v = 0; v < 3; v++)
        {
            var r = new Race(w, 0, v, false) { X = sx, Y = sy, Hx = hx, Hy = hy }; int go = 0, roll = 0, stop = 0; while (r.Speed < 15 && go < 600) { r.Step(Input.Gas); go++; } double top = r.Speed; while (r.Speed > top / 2 && roll < 600) { r.Step(Input.None); roll++; } while (r.Speed > 0.1 && stop < 600) { r.Step(Input.Brake); stop++; }
            double x = r.X, y = r.Y; for (int t = 0; t < 20; t++) r.Step(Input.None); bool still = Math.Abs(r.Speed) < 0.01; for (int t = 0; t < 90; t++) r.Step(Input.Brake); double back = r.Speed; for (int t = 0; t < 90; t++) r.Step(Input.Gas);
            Say($"      {VehicleSpec.All[v].Id}: 54 km/h in {go / 60.0:0.0}s, half speed {roll / 60.0:0.0}s after letting go, stopped {stop / 60.0:0.0}s after braking, reverse {-back * 3.6:0} km/h"); Check(go < 300 && roll < 400 && stop < 60 && still && back < -4 && r.Speed > 2, VehicleSpec.All[v].Id + " goes, rolls out, stops, stays stopped, reverses and goes again");
        }
    }
    /// <summary>The town's cars roll on their wheels: the back ones never slide sideways, no car turns on the spot, few drive through each other, nobody runs a red light, and at a junction they let the player through.</summary>
    static void Steering(World w)
    {
        int turning = 0, slides = 0, spins = 0, red = 0, yields = 0, hits = 0; long pairs = 0, all = 0; var gaps = new List<double>(); for (int way = 0; way < 3; way++)
        {
            var r = new Race(w, 0, way); var bot = new Bot(r, way); var was = new Dictionary<TrafficCar, (double x, double y, double hx, double hy, double s, int strip)>(); var let = new Dictionary<TrafficCar, (int since, double gap)>();
            for (int t = 0; t < 60 * 120 && !r.Finished; t++)
            {
                r.Step(bot.Next()); var now = new Dictionary<TrafficCar, (double, double, double, double, double, int)>(); foreach (var c in r.Active)
                {
                    var k = TrafficKind.All[c.Kind]; now[c] = (c.X, c.Y, c.Hx, c.Hy, c.S, c.Strip); double a = Math.Max(0, Math.Abs((r.X - c.X) * c.Hx + (r.Y - c.Y) * c.Hy) - k.HalfL), b = Math.Max(0, Math.Abs(-(r.X - c.X) * c.Hy + (r.Y - c.Y) * c.Hx) - k.HalfW), gap = Math.Sqrt(a * a + b * b) - r.V.Radius;
                    if (c.Yields && !let.ContainsKey(c)) { let[c] = (t, 1e9); yields++; } if (let.TryGetValue(c, out var q)) { let[c] = (q.since, Math.Min(q.gap, gap)); if (c.Stun > 0 || t - q.since > 180) { if (c.Stun > 0) hits++; let.Remove(c); } else if (!c.Yields && (c.X - r.X) * r.Hx + (c.Y - r.Y) * r.Hy < -5) { gaps.Add(let[c].gap); let.Remove(c); } }
                    if (c.Stun > 0 || c.Loose || !was.TryGetValue(c, out var o) || Math.Abs(c.Push) > 0.1 || Math.Abs(c.OffX) + Math.Abs(c.OffY) > 0.3) continue;
                    if (o.strip == c.Strip && c.ActiveTick == r.Tick && c.Now > 1 && c.Far < 150 * 150) foreach (var l in w.LightsOn[c.Strip]) if (l.Dir == c.Dir && !c.Curving && World.Red(l, r.Tick) && World.Red(l, r.Tick - 60) && (l.S - o.s) * c.Dir > 0 && (l.S - c.S) * c.Dir <= 0) red++;
                    double turn = Math.Abs(o.hx * c.Hy - o.hy * c.Hx) * Race.Hz; if (turn < 0.2) continue; turning++; double back = 0.62 * k.HalfL, mx = c.X - c.Hx * back - o.x + o.hx * back, my = c.Y - c.Hy * back - o.y + o.hy * back; if (Math.Abs(-mx * c.Hy + my * c.Hx) * Race.Hz > 0.3) slides++; if ((c.X - o.x) * (c.X - o.x) + (c.Y - o.y) * (c.Y - o.y) < 1e-8) spins++;
                }
                was = now; if (t % 60 != 0) continue; all += r.Active.Count; for (int i = 0; i < r.Active.Count; i++) for (int j = i + 1; j < r.Active.Count; j++)
                { var a = r.Active[i]; var b = r.Active[j]; double dx = a.X - b.X, dy = a.Y - b.Y; if (dx * dx + dy * dy < 1.5 && !Race.Apart(a.Level, b.Level)) pairs++; }
            }
        }
        double close = gaps.Count(g => g < 5) * 100.0 / Math.Max(1, gaps.Count); Say($"      {turning} times a car was seen turning: {slides} slid sideways, {spins} turned on the spot; {pairs * 100.0 / all:0.0} in 100 cars inside another; {red} ran a red light; {yields} let the player through, {hits} were hit, {close:0} in 100 of the others passed within 5 m");
        Check(turning > 500 && slides < turning * 0.01 && spins == 0, "traffic steers with the front wheels"); Check(pairs < all * 0.02, "cars keep apart"); Check(red <= 2, "traffic stops at red"); Check(yields > 10 && hits < yields * 0.25 && close > 30, "traffic lets the player through, closely");
    }
    /// <summary>Cars never jump, and only ever come into view far away. Behind the player they may leave at the edge of the map.</summary>
    static void Cars(World w)
    {
        double jump = 0, near = 1e9; int links = 0, most = 0, seen = 0; for (int way = 0; way < 3; way++)
        {
            var r = new Race(w, 0, 1); var bot = new Bot(r, way); var was = new Dictionary<TrafficCar, (double, double, int)>();
            for (int t = 0; t < 60 * 150 && !r.Finished; t++)
            {
                double px = r.X, py = r.Y; r.Step(bot.Next()); if ((r.X - px) * (r.X - px) + (r.Y - py) * (r.Y - py) > 9) { was.Clear(); foreach (var c in r.Active) was[c] = (c.X, c.Y, c.Strip); continue; } // put back on the road
                most = Math.Max(most, r.Active.Count); var now = new Dictionary<TrafficCar, (double, double, int)>();
                foreach (var c in r.Active)
                {
                    now[c] = (c.X, c.Y, c.Strip); double d = Math.Sqrt((c.X - r.X) * (c.X - r.X) + (c.Y - r.Y) * (c.Y - r.Y)); if (t < 2) continue; if (!was.TryGetValue(c, out var o)) { near = Math.Min(near, d); seen++; continue; }
                    if (o.Item3 != c.Strip) links++; jump = Math.Max(jump, Math.Sqrt((c.X - o.Item1) * (c.X - o.Item1) + (c.Y - o.Item2) * (c.Y - o.Item2)));
                }
                foreach (var c in was) if (!now.ContainsKey(c.Key) && (c.Value.Item1 - r.X) * r.Hx + (c.Value.Item2 - r.Y) * r.Hy > -75) near = Math.Min(near, Math.Sqrt((c.Value.Item1 - r.X) * (c.Value.Item1 - r.X) + (c.Value.Item2 - r.Y) * (c.Value.Item2 - r.Y))); was = now;
            }
        }
        Say($"      {seen} cars came into view, none closer than {near:0} m; {links} drove on into another street; biggest step {jump:0.00} m; at most {most} around"); Check(near > 200 && jump < 1.2 && links > 20, "cars come and go far away and never jump");
    }
    /// <summary>Somebody stands beside the road for three minutes and watches: queues at red lights drive on, and no two cars wait for each other for ever.</summary>
    static void Jams(World w)
    {
        int stuck = 0, all = 0; string where = ""; for (int way = 0; way < 3; way++) for (int k = 1; k < 5; k++)
        {
            var l = w.Routes[0].Ways[way].Line; l.Sample(l.Length * k / 5, out var x, out var y, out _, out _); double bx = x, by = y; for (int a = 0; a < 900 && w.RoadGap(bx, by, out _) < 5; a++) { bx = x + (a % 30 - 15) * 3; by = y + (a / 30 - 15) * 3; }
            var r = new Race(w, 0, 2); var since = new Dictionary<TrafficCar, int>(); for (int t = 0; t < 180 * Race.Hz; t++) { r.X = bx; r.Y = by; r.Vx = r.Vy = 0; r.Step(Input.None); foreach (var c in r.Active) if (c.Now > 0.4 || !since.ContainsKey(c)) since[c] = t; }
            foreach (var c in r.Active) { all++; if (c.Edge || r.Tick - since[c] < 60 * Race.Hz || Math.Abs(c.X - bx) + Math.Abs(c.Y - by) < 14) continue; stuck++; where = $" at {c.X:0}, {c.Y:0}"; } // at the edge of the map they wait until nobody looks
        }
        Check(stuck <= all / 200, $"traffic does not lock up ({stuck} of {all} cars stood still for a minute{where})");
    }
    /// <summary>The guide leads along each road to the finish, and from anywhere in town.</summary>
    static void Guides(World w)
    {
        bool Follow(Guide g, int route, double x, double y, double hx, double hy, Polyline way, out double off, out double gone, double level = 0)
        {
            off = gone = 0; double fx = w.Routes[route].FinishX, fy = w.Routes[route].FinishY; for (int t = 0; t < 4500; t++)
            {
                if ((x - fx) * (x - fx) + (y - fy) * (y - fy) < 225) return true; w.Under(x, y, ref level, out _); g.Update(x, y, hx, hy, 160, level); if (g.Lost || g.X.Count < 2) return false; int k = 0; while (k < g.X.Count - 1 && (g.X[k] - x) * (g.X[k] - x) + (g.Y[k] - y) * (g.Y[k] - y) < 49) k++;
                double dx = g.X[k] - x, dy = g.Y[k] - y, d = Math.Sqrt(dx * dx + dy * dy); if (d < 0.1) return false; hx = dx / d; hy = dy / d; x += hx * 3; y += hy * 3; gone += 3; if (way == null || t % 4 != 0) continue;
                double m = 1e9; for (double s = 0; s < way.Length; s += 4) { way.Sample(s, out var px, out var py, out _, out _); m = Math.Min(m, (px - x) * (px - x) + (py - y) * (py - y)); } off = Math.Max(off, Math.Sqrt(m));
            }
            return false;
        }
        // thirty metres: the picked road is drawn round and cuts a hairpin by up to eleven, and at Msimbazi it goes round a block where the game lets you cross the road; a wrong street takes you much further off
        double worst = 0; int bad = 0, tried = 0, home = 0, cut = 0; for (int r = 0; r < w.Routes.Length; r++) for (int c = 0; c < w.Routes[r].Ways.Length; c++)
        {
            var l = w.Routes[r].Ways[c].Line; var g = new Guide(w, r, c); l.Sample(4, out var x, out var y, out var hx, out var hy); if (!Follow(g, r, x, y, hx, hy, l, out double off, out _)) bad++; worst = Math.Max(worst, off);
            for (int i = 7 * r + c; i < w.Strips.Length; i += 23) { var st = w.Strips[i]; if (st.Class == "busway" || st.Class == "service") continue; st.Line.Sample(st.Line.Length / 2, out x, out y, out hx, out hy); tried++; if (Follow(g, r, x, y, hx, hy, null, out _, out double went)) home++; else if (went == 0) cut++; }
        }
        Say($"      furthest from the picked road {worst:0.0} m; from {tried} other streets it found the finish {home} times, {cut} are cut off by the edge of the map"); Check(bad == 0 && worst < 30, "the guide leads along every road"); Check(home >= (tried - cut) * 0.96 && cut <= tried * 0.2, "the guide finds the way from other streets");
    }
    /// <summary>A straight road up a hill of six in a hundred and down again: the weight counts, and nobody rolls away.</summary>
    static void Slopes()
    {
        World Hill(double steep) => new World(new MapData { names = new[] { "Test" }, roads = new[] { new RoadData { c = "trunk", hw = 9000, one = 0, ln = 2, p = new[] { 0, 0, 40000, 0 } }, new RoadData { c = "service", hw = 10, ln = 1, p = new[] { -3000, -9500, -3000, 9500 } } }, buildings = new int[0], trees = new int[0], water = new[] { 90000, 90000, 90010, 90000, 90010, 90010 }, holes = new int[0], police = new int[0], left = new int[0], signs = new SignData[0], landmarks = new SpotData[0], stops = new SpotData[0], places = new PlaceData[0],
            ground = new GroundData { x = -10000, y = -10000, step = 10000, cols = 7, rows = 3, h = Enumerable.Range(0, 21).Select(k => (int)(k % 7 * 100000 * steep)).ToArray() }, routes = new[] { new RouteData { id = "t", from = "a", to = "b", ways = new[] { new WayData { name = "t", km = 4, secs = 99, p = new[] { 0, 0, 40000, 0 } } } } } });
        var up = Hill(0.06); var flat = Hill(0); var down = Hill(-0.06); for (int v = 0; v < 3; v++)
        {
            double Top(World w, out double stop, out double rest) { var r = new Race(w, 0, v, false) { X = 300, Vx = 15 }; for (int t = 0; t < 60 * 40; t++) r.Step(Input.Gas); double top = r.Speed; stop = r.X; while (r.Speed > 0.05) r.Step(Input.Brake); stop = r.X - stop; rest = r.X; for (int t = 0; t < 300; t++) r.Step(Input.None); rest = Math.Abs(r.X - rest); return top; }
            double a = Top(up, out double sa, out double ra), b = Top(flat, out double sb, out _), c = Top(down, out double sc, out double rc); Say($"      {VehicleSpec.All[v].Id}: top speed {a * 3.6:0} km/h uphill, {b * 3.6:0} on the flat, {c * 3.6:0} downhill"); Check(a < b - 0.5 && c > b + 0.2 && sa < sc && ra < 0.3 && rc < 0.3, VehicleSpec.All[v].Id + " climbs slower, runs down faster, stops later downhill and does not roll away");
        }
    }
    /// <summary>Morogoro Road climbs and drops where it does in life.</summary>
    static void Hills(World w)
    {
        double H(string stop) { foreach (var z in w.Data.stops) if (z.n == stop) return w.Ground(z.x / 10.0, z.y / 10.0); return double.NaN; }
        if (w.Routes[0].Id == "mlimani-kimara") { double u = H("Ubungo Maji"), k = H("Kibo"), t = H("Baruti"), b = H("Bucha"), g = H("Kimara Korogwe"); Say($"      above the sea: Ubungo Maji {u:0} m, Kibo {k:0}, Baruti {t:0}, Bucha {b:0}, Kimara Korogwe {g:0}"); Check(k > u + 10 && b < t - 3 && g > b + 5, "Morogoro Road climbs to Kibo, drops to Bucha and climbs to Kimara Korogwe"); }
    }
    /// <summary>Each flyover can be driven over the top, and each road below it underneath, without anyone falling through or being caught by the road above.</summary>
    static void Flyovers(World w)
    {
        int over = 0, under = 0, bad = 0; double highest = 0; for (int i = 0; i < w.Strips.Length; i++)
        {
            var s = w.Strips[i]; if (s.Class == "busway" || s.Up == null) continue; double top = s.Up.Max(); if (top < 4) continue; int k = Array.IndexOf(s.Up, top); double peak = s.Line.S[k];
            bool Drive(Strip st, double from, double to, double want, out double level)
            {
                int dir = to > from ? 1 : -1; st.Line.Sample(from, out var x, out var y, out var tx, out var ty); double lift = st.LiftAt(from); level = 0; double side = st.OneWay ? 0 : dir * st.LaneAt(0); var r = new Race(w, 0, 1, false) { X = x - ty * side, Y = y + tx * side, Hx = tx * dir, Hy = ty * dir, Vx = tx * dir * 12, Vy = ty * dir * 12, Level = lift };
                for (int t = 0; t < 60 * 40; t++) { if (r.Finished) return level > 4; /* the finish lies up there, a little before the top */ double near = w.Net.Nearest(Array.IndexOf(w.Strips, st), r.X, r.Y, out double now); if (near > st.Half + 2) return false; if ((now - to) * dir > -3) return Math.Abs(r.Level - want) < 0.6; level = r.Level; double q = Math.Max(0, Math.Min(st.Line.Length, now + dir * 9)); st.Line.Sample(q, out var gx, out var gy, out var ux, out var uy); gx -= uy * side; gy += ux * side; double c = r.Hx * (gy - r.Y) - r.Hy * (gx - r.X); double pace = r.Hx * ux * dir + r.Hy * uy * dir < 0.8 ? 6 : 13; r.Step((r.Speed < pace ? Input.Gas : r.Speed > pace + 2 ? Input.Brake : 0) | (c > 0.25 ? Input.Right : c < -0.25 ? Input.Left : 0)); }
                return false;
            }
            over++; highest = Math.Max(highest, top); if (!Drive(s, Math.Max(3, peak - 110), peak, top, out double got)) { bad++; Say($"      not over {s.Name} at {s.Line.X[k]:0}, {s.Line.Y[k]:0}: level {got:0.0} of {top:0.0}"); }
            // whatever passes below
            for (int j = 0; j < w.Strips.Length; j++)
            {
                var o = w.Strips[j]; if (j == i || o.Class == "busway") continue; double near = w.Net.Nearest(j, s.Line.X[k], s.Line.Y[k], out double q); double low = o.LiftAt(q); if (near > 3 || low > top - 4 || o.Line.Length < 40) continue; double a = Math.Max(2, q - 60), b = Math.Min(o.Line.Length - 2, q + 30); under++;
                if (!Drive(o, a, b, o.LiftAt(b), out got)) { bad++; Say($"      not under it on {o.Name} {o.Class} at {s.Line.X[k]:0}, {s.Line.Y[k]:0}: level {got:0.0}"); }
            }
        }
        double step = 0; if (over > 0) for (int way = 0; way < 3; way++)
        {   // along each road with a driver: the height never changes in a step
            var r = new Race(w, 0, 1, false); var bot = new Bot(r, way) { Care = 0.9 }; double was = 0, x = r.X, y = r.Y; while (!r.Finished && r.Tick < 60 * 900)
            { r.Step(bot.Next()); double h = w.Ground(r.X, r.Y) + r.Level, d = Math.Sqrt((r.X - x) * (r.X - x) + (r.Y - y) * (r.Y - y)); if (r.Tick > 2 && d < 2 && r.Ground == 0) step = Math.Max(step, Math.Abs(h - was) - d * 0.12); was = h; x = r.X; y = r.Y; }
        }
        Check(step < 0.03, $"no steps on the ramps (at most {step * 100:0.0} cm more than the slope)");
        if (over == 0) return; Say($"      {over} raised roads, the highest {highest:0.0} m; {under} roads below them"); Check(bad == 0, "flyovers can be driven over and under");
    }
    /// <summary>A vehicle can leave the road onto paving and grass, is turned back softly before the houses, never ends up in a wall, a tree or the sea, and can drive back.</summary>
    static void Beside(World w)
    {
        int left = 0, tries = 0, inside = 0, wet = 0, stuck = 0, hops = 0, hard = 0, fell = 0, put = 0; double far = 0; var steer = new[] { Input.Left, Input.Right };
        for (int way = 0; way < 3; way++) for (int v = 0; v < 3; v++)
        {
            var l = w.Routes[0].Ways[way].Line; for (double s = 60 + v * 23; s < l.Length - 60; s += 140) foreach (var turn in steer)
            {
                l.Sample(s, out var x, out var y, out var tx, out var ty); double level = 0; foreach (int q in w.RoadsNear(x, y)) level = Math.Max(level, w.Strips[q >> 12].Up == null ? 0 : w.LiftOn(q >> 12, x, y)); if (w.RoadGapAt(x, y, level, out _, out _) > -0.5) continue; bool high = level > 1; double go = 9 + (tries % 4) * 6; tries++;
                var r = new Race(w, 0, v, false) { X = x, Y = y, Hx = tx, Hy = ty, Vx = tx * go, Vy = ty * go, Level = level }; double most = 0, was = r.Level, speed = go;
                for (int t = 0; t < 300; t++)
                {
                    r.Step(Input.Gas | (t % 60 < 22 ? turn : 0)); double g = w.RoadGap(r.X, r.Y, out _); most = Math.Max(most, g); if (g > 0 && w.InWater(r.X, r.Y) && r.Level < 0.3) wet++; if (Math.Abs(r.Level - was) > 0.8 && !r.Events.Exists(e => e.Kind == EventKind.Rescue)) { hops++; Say($"      height {was:0.0} to {r.Level:0.0} at {r.X:0}, {r.Y:0} gap {g:0.0}"); } if (r.Level > 1 && w.RoadGapAt(r.X, r.Y, r.Level, out _, out _) > 1.5) fell++; was = r.Level;
                    if (r.Level < 0.3) foreach (int i in w.BuildingsNear(r.X, r.Y)) { var b = w.Buildings[i]; double dx = r.X - b.X, dy = r.Y - b.Y; if (Math.Abs(dx * b.Ux + dy * b.Uy) < b.W && Math.Abs(-dx * b.Uy + dy * b.Ux) < b.D) { inside++; break; } }
                    double now = Math.Sqrt(r.Vx * r.Vx + r.Vy * r.Vy); if (speed - now > 8) hard++; if (r.Events.Exists(e => e.Kind == EventKind.Rescue)) put++; speed = now;
                }
                if (most > 2) left++; far = Math.Max(far, most); double ox = r.X, oy = r.Y; double went = 0; for (int t = 0; t < 420; t++) { r.Step(Input.Gas); went = Math.Max(went, Math.Abs(r.X - ox) + Math.Abs(r.Y - oy)); } if (went < 3 && !r.Finished) stuck++;   // the farthest it got: being put back may bring it to where it was
            }
        }
        Say($"      off the road in {left} of {tries} tries, at most {far:0.0} m from it; {hard} hard knocks, {put} put back on the road, {stuck} stuck, {inside} ticks in a wall, {wet} in the sea, {hops} jumps in height, {fell} off a bridge");
        Check(left > tries * 0.3 && far < World.Verge + 0.6, "you can leave the road, but not get far from it"); Check(inside == 0 && wet == 0 && hops == 0 && fell == 0, "beside the road nobody ends up in a wall, in the sea or off a bridge"); Check(stuck <= tries / 50, "and nobody gets stuck there");
    }
    /// <summary>Where a road has mwendokasi, its two lanes run on without a gap, and there is a station every so often.</summary>
    /// <summary>No station platform lies on a road or a bus lane.</summary>
    static void Platforms(World w)
    {
        double least = 99; string where = ""; foreach (var z in w.Data.stops)
        {
            double l = Math.Sqrt((double)z.tx * z.tx + (double)z.ty * z.ty), tx = z.tx / l, ty = z.ty / l; for (double a = -z.w / 10.0; a <= z.w / 10.0; a += 0.5) for (int side = -1; side < 2; side++)
            { double b = side * z.d / 10.0, g = w.RoadGap(z.x / 10.0 + tx * a - ty * b, z.y / 10.0 + ty * a + tx * b, out _); if (g < least) { least = g; where = z.n; } }
        }
        Check(least > -0.2, $"no station stands on a road ({w.Data.stops.Length} stations, the closest {least:0.0} m: {where})");
    }
    static void Mwendokasi(World w)
    {
        var line = w.Routes[0].Ways.Select(q => new RouteTracker(q)).ToArray(); bool Near(double x, double y) { foreach (var q in line) { q.S = 0; q.Update(x, y); if (q.Off < 60) return true; } return false; } // the other roads end at the edge of the map
        var has = new[] { "Morogoro Road", "Kilwa Road", "Nyerere Road" }; double with = 0, all = 0, longest = 0; string where = ""; foreach (var s in w.Strips) if (has.Contains(s.Name) && s.Class == "trunk" && s.OneWay)
        {
            double gap = 0; for (double q = 0; q < s.Line.Length; q += 5) { s.Line.Sample(q, out var x, out var y, out _, out _); if (s.Name == "Morogoro Road" && x < -6330) continue; if (Math.Abs(x - w.Routes[0].FinishX) + Math.Abs(y - w.Routes[0].FinishY) < 60 || !Near(x, y)) continue; all += 5; bool lane = false; foreach (int v in w.RoadsNear(x, y)) if (w.Strips[v >> 12].Class == "busway") lane = true; if (!lane) for (int k = 0; k < 8 && !lane; k++) foreach (int v in w.RoadsNear(x + (k % 3 - 1) * 14, y + (k / 3 - 1) * 14)) if (w.Strips[v >> 12].Class == "busway") lane = true; if (lane) { with += 5; gap = 0; } else { gap += 5; if (gap > longest) { longest = gap; where = $"{s.Name} at {x:0}, {y:0}"; } } }
        }
        if (all < 300) return; Say($"      mwendokasi beside {with / all * 100:0}% of the roads that have it, {w.Data.stops.Length} stations, longest gap {longest:0} m {where}"); Check(with > all * 0.97 && longest < 60, "mwendokasi lanes have no gaps");
    }
    /// <summary>The sun over Dar on known days.</summary>
    static void Sky()
    {
        double Height(int month, int day, double dar) => Daylight.At(new DateTime(2026, month, day).AddHours(dar - 3)).SunHeight;
        double Sets(int month, int day) { double h = 17; while (Height(month, day, h) > -0.83) h += 1 / 60.0; return h; }
        double dec = Sets(12, 23), jun = Sets(6, 21); Say($"      Sunset in Dar: {(int)dec}:{(int)(dec % 1 * 60):00} in December, {(int)jun}:{(int)(jun % 1 * 60):00} in June");
        Check(Math.Abs(dec - 18.6) < 0.15 && Math.Abs(jun - 18.25) < 0.15 && Height(12, 23, 12) > 65, "the sun over Dar follows the clock");
        Check(Daylight.At(new DateTime(2026, 12, 23, 18, 0, 0)).Lamps == 1 && Daylight.At(new DateTime(2026, 12, 23, 9, 0, 0)).Lamps == 0, "lamps are on at nine at night and off at noon");
    }

    /// <summary>Each vehicle on one endless wide road: how it leans, drifts and bounces.</summary>
    static void Handling()
    {
        var w = new World(new MapData { names = new[] { "Test" }, roads = new[] { new RoadData { c = "trunk", hw = 9000, one = 0, ln = 2, p = new[] { 0, 0, 40000, 0 } }, new RoadData { c = "service", hw = 10, ln = 1, p = new[] { -3000, -9500, -3000, 9500 } } }, buildings = new int[0], trees = new int[0], water = new[] { 90000, 90000, 90010, 90000, 90010, 90010 }, holes = new[] { 6000, 0, 15 }, police = new int[0], left = new int[0], places = new PlaceData[0], landmarks = new SpotData[0], stops = new SpotData[0], named = new SpotData[0], signs = new SignData[0],
            routes = new[] { new RouteData { id = "t", from = "a", to = "b", ways = new[] { new WayData { name = "t", km = 4, secs = 99, p = new[] { 0, 0, 40000, 0 } } } } } });
        double[] Turn(int v, Func<int, Input> hands, int ticks, Action<Race> each = null)
        { var r = new Race(w, 0, v, false) { X = 1000, Vx = VehicleSpec.All[v].Top * 0.9 }; double hx = r.Hx, hy = r.Hy, sum = 0; for (int t = 0; t < ticks; t++) { r.Step(hands(t)); sum += (hx * r.Hy - hy * r.Hx) * 57.3; hx = r.Hx; hy = r.Hy; each?.Invoke(r); } return new[] { sum, r.Speed, r.Boost }; }
        var late = new double[3]; for (int v = 0; v < 3; v++)
        {
            double lean = 0, up = 0, slide = 0; int settle = 0; bool tip = false; var grip = Turn(v, t => Input.Gas | Input.Right, 90, r => lean = Math.Max(lean, r.Roll)); Turn(v, t => Input.Gas | (t < 40 ? Input.Right : Input.Left), 100, r => { tip |= r.Tipping; if (r.Roll > 0 && r.Tick > 40) settle++; }); late[v] = settle / 60.0;
            var drift = Turn(v, t => Input.Gas | (t < 90 ? Input.Right | (t >= 12 && t < 24 ? Input.Brake : 0) : 0), 105, r => slide = Math.Max(slide, Math.Abs(-r.Vx * r.Hy + r.Vy * r.Hx)));
            int calm = 0; var hole = new Race(w, 0, v, false) { X = 560, Vx = 25 }; for (int t = 0; t < 240; t++) { hole.Step(Input.Gas); up = Math.Max(up, Math.Abs(hole.Z)); if (Math.Abs(hole.Z) > 0.01) calm = t; }
            Say($"      {VehicleSpec.All[v].Id}: 1.5s turn {grip[0]:0} degrees at {grip[1]:0} m/s, drifting {drift[0]:0} degrees at {drift[1]:0} m/s sliding {slide:0.0} m/s, boost {drift[2]:0.0}. Lean {lean:0.00}, changes side in {late[v]:0.00}s{(tip ? ", lifts a wheel" : "")}. Pothole bounce {up * 100:0} cm, calm after {calm / 60.0:0.0}s");
            Check(drift[0] > grip[0] * 1.1 && drift[1] < grip[1] + 1 && drift[1] > 6 && slide > 4, VehicleSpec.All[v].Id + " drifts round tighter than it steers, slower, and does not spin"); Check(up > 0.02 && calm < 200, VehicleSpec.All[v].Id + " bounces and settles"); Check(tip == (v == 2), VehicleSpec.All[v].Id + (v == 2 ? " can lift a wheel" : " keeps its wheels down"));
        }
        for (int v = 0; v < 3; v++)
        {   // held at full lock at 70 km/h: only the bajaji goes over, and it gets up again
            var r = new Race(w, 0, v, false) { X = 1000, Vx = 20 }; int fell = 0, rose = 0, gear = 0; for (int t = 0; t < 900; t++) { r.Step(Input.Gas | (t < 240 ? Input.Right : 0)); gear = Math.Max(gear, r.Gear); foreach (var e in r.Events) { if (e.Kind == EventKind.Fall) fell++; if (e.Kind == EventKind.Rise) rose++; } }
            Check(fell == (v == 2 ? 1 : 0) && rose == fell && gear == VehicleSpec.All[v].Gears.Length - 1 && r.Speed > 15 && r.Tip == 0, VehicleSpec.All[v].Id + (v == 2 ? " tips over when held too hard, stands up and drives on" : " stays up at full lock") + ", and uses all its gears");
        }
        {   // fallen across the road: they stand it up along the road, facing the way it was going
            var r = new Race(w, 0, 2, false); for (int t = 0; t < 200; t++) r.Step(Input.Gas); r.Vx = r.Vy = 0; double hx = r.Hx, hy = r.Hy; w.Along(r.StripUnder, r.X, r.Y, out var tx, out var ty); r.Hx = -ty * 0.9 + tx * 0.436; r.Hy = tx * 0.9 + ty * 0.436; r.Vx = -ty * 20; r.Vy = tx * 20; r.Tip = 0.97; r.Roll = 1.2;
            int n = 0; while (r.Down <= 0 && n++ < 200) r.Step(Input.Gas); bool fell = r.Down > 0; while (r.Down > 0 && n++ < 2000) r.Step(Input.Gas); w.Along(r.StripUnder, r.X, r.Y, out tx, out ty); Check(fell && Math.Abs(r.Hx * tx + r.Hy * ty) > 0.98, "after a fall it stands along the road again, not against the kerb");
        }
        Check(late[1] < late[2] && late[2] < late[0], "weight moves over quickest on the boda and slowest in the daladala");
    }
}
