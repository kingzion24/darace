// dotnet run --project sim-tests : drives every route with every vehicle and checks the score rules.
using System; using System.IO; using System.Linq; using System.Text.Json; using System.Diagnostics; using Darace.Sim;
class Program
{
    static int bad; static void Check(bool ok, string what) { Console.WriteLine((ok ? "ok    " : "FAIL  ") + what); if (!ok) bad++; }
    static int Main(string[] a)
    {
        string dir = AppContext.BaseDirectory; while (!File.Exists(Path.Combine(dir, "unity/Assets/Resources/map.json"))) dir = Path.GetDirectoryName(dir);
        var w = new World(JsonSerializer.Deserialize<MapData>(File.ReadAllText(Path.Combine(dir, "unity/Assets/Resources/map.json")), new JsonSerializerOptions { IncludeFields = true }));
        for (int route = 0; route < w.Routes.Length; route++) for (int v = 0; v < 3; v++)
        {
            var best = (t: int.MaxValue, b: new byte[0], crash: 0, slip: 0, resc: 0, top: 0.0);
            foreach (double care in new[] { 0.8, 0.9, 1.0, 1.1 })
            {
                var r = new Race(w, route, v); var bot = new Bot(r) { Care = care }; var rec = new Replay(); int crash = 0, slip = 0, resc = 0; double top = 0;
                while (!r.Finished && r.Tick < Race.MaxTicks) { var i = bot.Next(); rec.Add(i); r.Step(i); top = Math.Max(top, r.Speed); foreach (var e in r.Events) { if (e.Kind == EventKind.Crash) crash++; if (e.Kind == EventKind.Slip) slip++; if (e.Kind == EventKind.Rescue) { resc++; if (a.Length > 0) Console.WriteLine($"   rescue t={r.Tick} at {e.X:0},{e.Y:0}"); } } }
                if (r.Finished && r.Tick < best.t) best = (r.Tick, rec.ToBytes(), crash, slip, resc, top);
            }
            string id = w.Routes[route].Id + "/" + VehicleSpec.All[v].Id;
            Check(best.t < Race.MaxTicks, $"{id} finishes: {best.t / 60.0:0.00}s, {best.crash} crashes, {best.slip} slips, {best.resc} rescues, top {best.top:0} m/s, replay {best.b.Length} bytes");
            for (int way = 1; way < 3; way++) { var r = new Race(w, route, v); var bot = new Bot(r, way) { Care = 0.9 }; while (!r.Finished && r.Tick < Race.MaxTicks) r.Step(bot.Next()); Check(r.Finished, $"{id} via {w.Routes[route].Ways[way].Name}: {r.Tick / 60.0:0.0}s"); }
            var free = new Race(w, route, v, false); var fb = new Bot(free); while (!free.Finished && free.Tick < Race.MaxTicks) free.Step(fb.Next());
            Console.WriteLine($"      empty road: {free.Tick / 60.0:0.00}s");
            if (best.b.Length == 0) continue;
            var sw = Stopwatch.StartNew(); int again = Replay.Verify(w, route, v, best.b); Check(again == best.t, $"{id} replays to the same tick ({sw.ElapsedMilliseconds} ms)");
            Check(Replay.Verify(w, route, (v + 1) % 3, best.b) != best.t, id + " replay does not count for another vehicle");
        }
        Police(w);
        Check(Replay.Verify(w, 0, 0, new byte[] { 255, 255, 255, 255, 255, 255 }) == -1, "garbage replay is refused");
        Check(Replay.Verify(w, 0, 0, new byte[] { 80 }) == -1, "unfinished replay is refused");
        return bad == 0 ? 0 : 1;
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
                int stops = 0, still = 0; bool missed = false; for (int t = 0; t < 12 * Race.Hz; t++)
                { r.Step(r.Speed > v ? Input.Brake : Input.None); if (r.Held > 0 && r.Speed < 1) still++; foreach (var e in r.Events) { if (e.Kind == EventKind.Busted && r.Cop == i) stops++; if (e.Kind == EventKind.Unseen) missed = true; } double dx = r.X - z.X, dy = r.Y - z.Y; if (dx * dx + dy * dy > 75 * 75) break; }
                if (stops > 1) twice++; if (stops > 0 && still > 0) { longest = Math.Max(longest, still / 60.0); shortest = Math.Min(shortest, still / 60.0); }
                if (way == 0) { if (stops > 0) wrongSeen++; else if (missed) wrongMissed++; } else if (way == 1) { if (stops > 0) fastSeen++; else fastMissed++; } else if (stops > 0 && r.Caught == Offence.Speeding) politeStopped++;
            }
        }
        Console.WriteLine($"      {w.Police.Length} police, {oneWay} on one-way roads. Wrong way: seen {wrongSeen}, got away {wrongMissed}. Fast: seen {fastSeen}, got away {fastMissed}. Stop {shortest:0.00} to {longest:0.00}s");
        Check(wrongSeen > 0 && wrongMissed > 0, "wrong way is stopped when seen and not when unseen"); Check(fastSeen > 0 && fastMissed > 0, "speeding is stopped when seen and not when unseen");
        Check(politeStopped == 0, "driving under 50 is never stopped for speeding"); Check(twice == 0, "nobody is stopped twice in one go"); Check(shortest > 2.9 && longest < 3.1, "a stop takes 3 seconds");
    }
}
