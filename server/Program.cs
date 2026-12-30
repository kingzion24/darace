// Darace score server: serves the web build, keeps the leaderboards, hands out ghosts.
// Every score arrives with the player's inputs. The server drives the race again and only
// believes the time it gets itself, so nobody can post a time they did not drive.
using System.Collections.Concurrent;
using System.Text.Json;
using Darace.Sim;
using Input = Darace.Sim.Input;
using Microsoft.AspNetCore.StaticFiles;
using Microsoft.Data.Sqlite;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 256 * 1024);
builder.Services.AddResponseCompression(o => o.EnableForHttps = true);
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.IncludeFields = true);
var app = builder.Build(); app.UseResponseCompression();

string dataDir = Environment.GetEnvironmentVariable("DATA_DIR") ?? "data", web = Path.GetFullPath(Environment.GetEnvironmentVariable("WEB_DIR") ?? "web");
bool proxied = Environment.GetEnvironmentVariable("TRUST_PROXY") == "1";
Directory.CreateDirectory(dataDir);
// one town for each race, in the order of the menu, without the buildings that are only looked at
var maps = Path.Combine(AppContext.BaseDirectory, "Maps"); T Read<T>(string name) => JsonSerializer.Deserialize<T>(Unzip.Open(File.ReadAllBytes(Path.Combine(maps, name))), new JsonSerializerOptions { IncludeFields = true });
var worlds = Read<RaceList>("races.json").races.Select(r => new World(Read<MapData>(r.id + ".pack"), look: false)).ToArray();

string cs = new SqliteConnectionStringBuilder { DataSource = Path.Combine(dataDir, "darace.db") }.ToString();
SqliteConnection Open() { var c = new SqliteConnection(cs); c.Open(); return c; }
SqliteCommand Cmd(SqliteConnection c, string sql, params (string, object)[] p) { var q = c.CreateCommand(); q.CommandText = sql; foreach (var (k, v) in p) q.Parameters.AddWithValue(k, v); return q; }
using (var c = Open()) Cmd(c, @"PRAGMA journal_mode=WAL;
  CREATE TABLE IF NOT EXISTS runs(id INTEGER PRIMARY KEY, version INT, route INT, vehicle INT, player TEXT, name TEXT, ms INT, day TEXT, at INT, track BLOB);
  CREATE UNIQUE INDEX IF NOT EXISTS one_per_day ON runs(version, route, vehicle, player, day);
  CREATE TABLE IF NOT EXISTS roads(version INT, route INT, way INT, player TEXT, PRIMARY KEY(version, route, way, player));
  CREATE INDEX IF NOT EXISTS best ON runs(version, route, ms);").ExecuteNonQuery();

// The day turns over at midnight in Dar es Salaam (UTC+3, no daylight saving).
string Day(int back = 0) => DateTime.UtcNow.AddHours(3).AddDays(-back).ToString("yyyy-MM-dd");
bool RouteOk(int r) => r >= 0 && r < worlds.Length;

List<object> Board(SqliteConnection c, int route, int vehicle, string day, string me, int limit, out int myRank, out int myMs)
{
    // best run per player, whatever they drove, unless one vehicle is asked for
    var list = new List<object>(); myRank = 0; myMs = 0; int rank = 0;
    using var q = Cmd(c, @"SELECT player, name, vehicle, ms FROM (SELECT *, ROW_NUMBER() OVER (PARTITION BY player ORDER BY ms, at, id) nth FROM runs WHERE version=$v AND route=$r AND ($k<0 OR vehicle=$k) AND ($d='' OR day=$d)) WHERE nth=1 ORDER BY ms, at, id",
        ("$v", Race.Version), ("$r", route), ("$k", vehicle), ("$d", day));
    using var rd = q.ExecuteReader();
    while (rd.Read())
    {
        rank++; bool mine = rd.GetString(0) == me; if (mine) { myRank = rank; myMs = rd.GetInt32(3); }
        if (rank <= limit) list.Add(new { rank, name = rd.GetString(1), vehicle = rd.GetInt32(2), ms = rd.GetInt32(3), me = mine });
    }
    return list;
}

// Slows down abuse without punishing the many people who share one mobile network address.
var hits = new ConcurrentDictionary<string, (long minute, int n)>(); var referee = new Referee(Math.Max(2, Environment.ProcessorCount - 1)); // races driven again at the same time; one core stays free for everything else
string Address(HttpContext x)
{
    string ip = proxied && x.Request.Headers.TryGetValue("X-Forwarded-For", out var f) && f.Count > 0 ? f.ToString().Split(',')[^1].Trim() : x.Connection.RemoteIpAddress?.ToString() ?? "";
    return System.Net.IPAddress.TryParse(ip, out var a) && a.AddressFamily == System.Net.Sockets.AddressFamily.InterNetworkV6 && !a.IsIPv4MappedToIPv6 ? Convert.ToHexString(a.GetAddressBytes(), 0, 8) : ip; // one home or phone has a whole block of the long addresses
}
bool TooMany(HttpContext x)
{
    long m = Environment.TickCount64 / 60000; if (hits.Count > 20000) hits.Clear();
    return hits.AddOrUpdate(Address(x), (m, 1), (_, o) => o.minute == m ? (m, o.n + 1) : (m, 1)).n > 60;
}
string CleanName(string s)
{
    s = new string((s ?? "").Where(ch => char.IsLetterOrDigit(ch) || " _-.'".Contains(ch)).ToArray()).Trim(); while (s.Contains("  ")) s = s.Replace("  ", " ");
    return s.Length == 0 ? "Dereva" : s.Length > 14 ? s[..14].Trim() : s;
}

app.MapGet("/api/board", (int route, int? vehicle, string player) =>
{
    if (!RouteOk(route)) return Results.BadRequest(); using var c = Open(); int k = vehicle ?? -1;
    var today = Board(c, route, k, Day(), player ?? "", 20, out int tr, out int tm); var all = Board(c, route, k, "", player ?? "", 20, out int ar, out int am);
    var y = Board(c, route, k, Day(1), "", 1, out _, out _);
    return Results.Ok(new { version = Race.Version, today, todayRank = tr, todayMs = tm, all, allRank = ar, allMs = am, yesterday = y });
});

// How many people have finished on each road (each person counts once per road), most popular first. way -1 is "their own road".
app.MapGet("/api/roads", (int route) =>
{
    if (!RouteOk(route)) return Results.BadRequest(); using var c = Open(); var n = new Dictionary<int, int>(); using var q = Cmd(c, "SELECT way, COUNT(*) FROM roads WHERE version=$v AND route=$r GROUP BY way", ("$v", Race.Version), ("$r", route)); using var rd = q.ExecuteReader(); while (rd.Read()) n[rd.GetInt32(0)] = rd.GetInt32(1);
    return Results.Ok(new { roads = Enumerable.Range(-1, worlds[route].Routes[0].Ways.Length + 1).Select(w => new { way = w, drivers = n.GetValueOrDefault(w) }).OrderByDescending(x => x.drivers).ThenBy(x => x.way < 0 ? "~" : worlds[route].Routes[0].Ways[x.way].Name) });
});

// Ghosts: today's fastest, then the drivers just ahead of you, then the most recent. Positions only.
app.MapGet("/api/ghosts", (int route, int? ms, string player, int? max) =>
{
    if (!RouteOk(route)) return Results.BadRequest(); using var c = Open(); int n = Math.Clamp(max ?? 10, 1, 200); var got = new Dictionary<long, object>(); var who = new HashSet<string> { player ?? "" };
    void Take(string where, int limit)
    {
        using var q = Cmd(c, "SELECT id, name, vehicle, ms, track, player FROM runs WHERE version=$v AND route=$r AND " + where + " LIMIT 600", ("$v", Race.Version), ("$r", route), ("$d", Day()), ("$ms", ms ?? int.MaxValue));
        using var rd = q.ExecuteReader();
        while (rd.Read() && limit > 0 && got.Count < n) if (who.Add(rd.GetString(5))) { got[rd.GetInt64(0)] = new { name = rd.GetString(1), vehicle = rd.GetInt32(2), ms = rd.GetInt32(3), track = Convert.ToBase64String((byte[])rd["track"]) }; limit--; }
    }
    Take("day=$d ORDER BY ms", Math.Max(1, n / 3)); Take("ms < $ms ORDER BY ms DESC", n / 3); Take("1=1 ORDER BY at DESC", n);
    return Results.Ok(new { hz = Track.Hz, ghosts = got.Values });
});

var rooms = new ConcurrentDictionary<string, Room>();
app.MapPost("/api/run", async (HttpContext x, RunIn b) =>
{
    if (TooMany(x)) return Results.StatusCode(429);
    if (b == null || b.version != Race.Version) return Results.Json(new { error = "Reload the page to get the new version." }, statusCode: 409);
    if (!RouteOk(b.route) || b.vehicle < 0 || b.vehicle >= VehicleSpec.All.Length || b.player == null || b.player.Length < 16 || b.player.Length > 64 || b.replay == null) return Results.BadRequest();
    byte[] inputs; try { inputs = Convert.FromBase64String(b.replay); } catch (FormatException) { return Results.BadRequest(); }
    (int ticks, byte[] track) v; try { v = await referee.Check(Address(x), worlds[b.route], b.route, b.vehicle, inputs, x.RequestAborted); } catch (OperationCanceledException) { return Results.StatusCode(499); } // the phone hung up while it waited
    if (v.ticks == Referee.Busy) return Results.StatusCode(503); if (v.ticks < 0) return Results.Json(new { error = "That race could not be checked." }, statusCode: 422);
    int ms = (int)(v.ticks * 1000L / Race.Hz); string name = CleanName(b.name); using var c = Open();
    int before; using (var q = Cmd(c, "SELECT COALESCE(MIN(ms),0) FROM runs WHERE version=$v AND route=$r AND player=$p", ("$v", Race.Version), ("$r", b.route), ("$p", b.player))) before = Convert.ToInt32(q.ExecuteScalar());
    Cmd(c, @"INSERT INTO runs(version,route,vehicle,player,name,ms,day,at,track) VALUES($v,$r,$k,$p,$n,$ms,$d,$at,$t)
        ON CONFLICT(version,route,vehicle,player,day) DO UPDATE SET name=$n, ms=$ms, at=$at, track=$t WHERE $ms < ms",
        ("$v", Race.Version), ("$r", b.route), ("$k", b.vehicle), ("$p", b.player), ("$n", name), ("$ms", ms), ("$d", Day()), ("$at", DateTimeOffset.UtcNow.ToUnixTimeSeconds()), ("$t", v.track)).ExecuteNonQuery();
    Cmd(c, "INSERT OR IGNORE INTO roads VALUES($v,$r,$w,$p)", ("$p", b.player), ("$v", Race.Version), ("$r", b.route), ("$w", Track.Road(worlds[b.route], v.track))).ExecuteNonQuery();
    Cmd(c, "UPDATE runs SET name=$n WHERE player=$p", ("$n", name), ("$p", b.player)).ExecuteNonQuery();
    if (b.room != null && rooms.TryGetValue(b.room.ToUpperInvariant(), out var room) && room.Route == b.route) lock (room) if (room.Round == b.round && room.Players.TryGetValue(b.player, out var me)) me.ms = ms; // a time from the race before does not count in this one
    var today = Board(c, b.route, -1, Day(), b.player, 5, out int tr, out _); Board(c, b.route, -1, "", b.player, 0, out int ar, out _);
    return Results.Ok(new { ms, todayRank = tr, allRank = ar, best = before == 0 || ms < before, today });
});
// Friend rooms: one player makes a code, others join, the host starts everybody together.
// Players post where they are a few times a second and get everyone else's position back.
app.MapPost("/api/room/new", (HttpContext x, RoomIn b) =>
{
    if (TooMany(x)) return Results.StatusCode(429); if (b == null || !RouteOk(b.route) || !b.Ok) return Results.BadRequest();
    foreach (var old in rooms.Where(r => r.Value.Idle > 20 * 60).ToList()) rooms.TryRemove(old.Key, out _); if (rooms.Count > 2000) return Results.StatusCode(503);
    const string letters = "ABCDEFGHJKLMNPRSTUVWXYZ"; string code; var room = new Room { Route = b.route, Host = b.player };
    do code = new string(Enumerable.Range(0, 4).Select(_ => letters[Random.Shared.Next(letters.Length)]).ToArray()); while (!rooms.TryAdd(code, room));
    return Results.Ok(room.Say(code, b, CleanName(b.name)));
});
app.MapPost("/api/room", (RoomIn b) =>
{
    if (b == null || !b.Ok || b.code == null) return Results.BadRequest(); string code = b.code.Trim().ToUpperInvariant();
    if (!rooms.TryGetValue(code, out var room)) return Results.Json(new { error = "No race with that code." }, statusCode: 404);
    var said = room.Say(code, b, CleanName(b.name)); return said == null ? Results.Json(new { error = "That race is full." }, statusCode: 409) : Results.Ok(said);
});
app.MapGet("/api/health", () => "ok");

// The Unity web build. Its .br/.gz files need the right headers or browsers refuse them.
if (Directory.Exists(web))
{
    var files = new Microsoft.Extensions.FileProviders.PhysicalFileProvider(web); var types = new FileExtensionContentTypeProvider(); types.Mappings[".data"] = types.Mappings[".unityweb"] = "application/octet-stream";
    types.Mappings[".br"] = types.Mappings[".gz"] = types.Mappings[".pack"] = "application/octet-stream"; app.UseDefaultFiles(new DefaultFilesOptions { FileProvider = files });
    app.UseStaticFiles(new StaticFileOptions { FileProvider = files, ContentTypeProvider = types, OnPrepareResponse = r =>
    {
        string f = r.File.Name, e = Path.GetExtension(f); var h = r.Context.Response.Headers;
        if (e is ".br" or ".gz") { h.ContentEncoding = e == ".br" ? "br" : "gzip"; string inner = Path.GetFileNameWithoutExtension(f); h.ContentType = inner.EndsWith(".wasm") ? "application/wasm" : inner.EndsWith(".js") ? "application/javascript" : "application/octet-stream"; }
        h.CacheControl = f == "index.html" || e == ".pack" ? "no-cache" /* the phone keeps them but asks if they changed: a map must fit the game */ : r.Context.Request.Path.StartsWithSegments("/Build") && Path.GetFileNameWithoutExtension(f).Split('.')[0].Length >= 32 ? "public, max-age=31536000, immutable" : "public, max-age=600";
    } });
}
app.Run();

class RunIn { public int version, route, vehicle, round; public string player, name, replay, room; }

class RoomIn
{
    public string code, player, name; public int route, vehicle; public float x, y, hx, hy; public bool start, @out, driving;
    public bool Ok => player != null && player.Length is >= 16 and <= 64 && vehicle >= 0 && vehicle < VehicleSpec.All.Length && float.IsFinite(x + y + hx + hy);
}
class RoomPlayer { public int id; public string name; public int vehicle, ms; public float x, y, hx, hy; public bool host, @out, driving; internal long Seen; }
class Room
{
    const int OpeningMs = 10500; // the look round the starting point and the countdown; half a second more than Config.Opening, so that every phone hears of it in time
    public int Route; public string Host; public Dictionary<string, RoomPlayer> Players = new(); long startAt, touched = Environment.TickCount64; int ids; public int Round;
    public double Idle => (Environment.TickCount64 - touched) / 1000.0;
    /// <summary>Records what a player sent and answers with everybody else. Null when the room is full.</summary>
    public object Say(string code, RoomIn b, string name)
    {
        lock (this)
        {
            long now = Environment.TickCount64; touched = now; foreach (var k in Players.Where(p => now - p.Value.Seen > 15000).Select(p => p.Key).ToList()) Players.Remove(k);
            if (!Players.TryGetValue(b.player, out var me)) { if (Players.Count >= 4) return null; Players[b.player] = me = new RoomPlayer { id = ++ids }; }
            if (!Players.ContainsKey(Host)) Host = b.player;
            me.name = name; me.vehicle = b.vehicle; me.x = b.x; me.y = b.y; me.hx = b.hx; me.hy = b.hy; me.@out = b.@out; me.driving = b.driving; me.Seen = now; foreach (var p in Players) p.Value.host = p.Key == Host;
            if (b.start && b.player == Host && now > startAt + 5000 && !Players.Values.Any(p => p.driving)) { startAt = now + OpeningMs; Round++; foreach (var p in Players.Values) p.ms = 0; }
            return new { code, route = Route, you = me.id, round = Round, startsIn = Round == 0 ? 0 : startAt - now, players = Players.Values.ToArray() };
        }
    }
}

/// <summary>Drives uploaded races again, a few at a time, so that nobody can keep the server busy with races that were never driven. The game never sends a race that fails, so an address that keeps sending them is up to something.</summary>
class Referee
{
    /// <summary>Failed races an address may send in an hour before it has to queue with the others who do that, and how many of one address may wait at once.</summary>
    const int Strikes = 3, Waiting = 40, Hour = 3600 * 1000; public const int Busy = -2;
    readonly SemaphoreSlim all, doubtful = new(1); readonly int each; readonly Dictionary<string, Sender> senders = new(); readonly Dictionary<string, Task<(int, byte[])>> known = new();
    class Sender { public SemaphoreSlim Turn; public int Here, Failed; public long Last; }
    public Referee(int places) { all = new(places); each = places - 1; }

    public async Task<(int ticks, byte[] track)> Check(string from, World w, int route, int vehicle, byte[] inputs, CancellationToken gone)
    {
        if (!Track.CanArrive(w, vehicle, inputs)) return (-1, null);
        string race = route + "/" + vehicle + "/" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(inputs)); Sender s; Task<(int, byte[])> before; bool bad; long now = Environment.TickCount64;
        lock (senders)
        {
            if (senders.Count > 5000) foreach (var k in senders.Where(q => q.Value.Here == 0 && now - q.Value.Last > Hour).Select(q => q.Key).ToList()) senders.Remove(k);
            if (!senders.TryGetValue(from, out s)) senders[from] = s = new Sender { Turn = new(each) }; if (now - s.Last > Hour) s.Failed = 0; bad = s.Failed >= Strikes;
            if (!known.TryGetValue(race, out before)) { if (s.Here >= Waiting) return (Busy, null); s.Here++; }
        }
        if (before != null) return await before.WaitAsync(gone); // the same race again, such as "Send again": no need to drive it twice
        var turn = bad ? doubtful : s.Turn; bool mine = false, place = false;
        try
        {
            await turn.WaitAsync(gone); mine = true; if (!bad) lock (senders) bad = s.Failed >= Strikes; if (bad && turn != doubtful) { turn.Release(); mine = false; turn = doubtful; await turn.WaitAsync(gone); mine = true; } // it failed too often while this one waited
            await all.WaitAsync(gone); place = true; Task<(int, byte[])> drive;
            lock (senders) if (!known.TryGetValue(race, out drive)) { if (known.Count >= 1000) known.Clear(); known[race] = drive = Task.Run(() => Track.Verify(w, 0, vehicle, inputs)); }
            var v = await drive; if (v.Item1 < 0) lock (senders) { s.Failed++; s.Last = Environment.TickCount64; } return v;
        }
        finally { if (place) all.Release(); if (mine) turn.Release(); lock (senders) s.Here--; }
    }
}

static class Track
{
    public const int Hz = 5;
    /// <summary>Whether somebody could reach the finish at all with these buttons: they must hold a pedal for at least a quarter of the time that the straight line takes at top speed. An empty race costs nothing this way.</summary>
    public static bool CanArrive(World w, int vehicle, byte[] inputs)
    {
        var runs = Replay.Decode(inputs); if (runs == null) return false; long pedal = 0; foreach (var k in runs) if ((k.Key & (Input.Gas | Input.Brake)) != 0) pedal += k.Value;
        var r = w.Routes[0]; var l = r.Ways[0].Line; double dx = r.FinishX - l.X[0], dy = r.FinishY - l.Y[0]; return pedal * 4.0 / Race.Hz >= Math.Sqrt(dx * dx + dy * dy) / VehicleSpec.All[vehicle].Top;
    }
    /// <summary>Which suggested road a drive followed: at least 85% of it within 30 m. -1 when they found their own way.</summary>
    public static int Road(World w, byte[] t)
    {
        var r = w.Routes[0]; int best = -1; double most = 0.85;
        for (int k = 0; k < r.Ways.Length; k++)
        {
            var g = new RouteTracker(r.Ways[k]); int on = 0, n = t.Length / 4; for (int i = 0; i < n; i++) { g.Update(w.MidX + BitConverter.ToInt16(t, 4 * i) / 4.0, w.MidY + BitConverter.ToInt16(t, 4 * i + 2) / 4.0); if (g.Off < 30) on++; }
            if ((double)on / n > most) { most = (double)on / n; best = k; }
        }
        return best;
    }
    /// <summary>Drives the race again. Returns the finishing tick and where the vehicle was, 5 times a second, as int16 x,y in quarter metres from the middle of the map (World.MidX, MidY).</summary>
    public static (int, byte[]) Verify(World w, int route, int vehicle, byte[] inputs)
    {
        var runs = Replay.Decode(inputs); if (runs == null) return (-1, null); var r = new Race(w, route, vehicle); var o = new List<byte>();
        void Put() { foreach (double v in new[] { r.X - w.MidX, r.Y - w.MidY }) { short s = (short)Math.Clamp(Math.Round(v * 4), -32768, 32767); o.Add((byte)s); o.Add((byte)(s >> 8)); } }
        Put(); foreach (var k in runs) for (int i = 0; i < k.Value; i++) { r.Step(k.Key); if (r.Finished) { Put(); return (r.Tick, o.ToArray()); } if (r.Tick % (Race.Hz / Hz) == 0) Put(); }
        return (-1, null);
    }
}
