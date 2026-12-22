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
        Check(Replay.Verify(w, 0, 0, new byte[] { 255, 255, 255, 255, 255, 255 }) == -1, "garbage replay is refused");
        Check(Replay.Verify(w, 0, 0, new byte[] { 80 }) == -1, "unfinished replay is refused");
        return bad == 0 ? 0 : 1;
    }
}
