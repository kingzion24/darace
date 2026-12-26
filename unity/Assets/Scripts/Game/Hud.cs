using System;
using System.Collections.Generic;
using Darace.Sim;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Darace
{
    /// <summary>Every screen in the game. App decides which one to show.</summary>
    public class Hud : MonoBehaviour
    {
        static Hud self; App app; RectTransform root, screen; Canvas canvas; CanvasScaler scaler; Texture2D mapTexture; RenderTexture corner; Camera cornerCam;
        static readonly Vector2 Mid = new Vector2(0.5f, 0.5f), Top = new Vector2(0.5f, 1), TL = new Vector2(0, 1), TR = new Vector2(1, 1), Low = new Vector2(0.5f, 0), BL = Vector2.zero, BR = new Vector2(1, 0);
        static readonly Color Ink = Config.Ink, Cream = Config.Cream, Dim = new Color(0.08f, 0.09f, 0.17f, 0.62f), Soft = new Color(0.08f, 0.09f, 0.17f, 0.65f);
        // race screen
        Text clock, street, speed, gear, place, banner, sub; Image left, right, brake, gas, warn; RectTransform turnArrow, dials, arrive; Text startsIn; Text turnText, turnStreet, goText; Text warnText; RectTransform goal, me; float bannerUntil; readonly List<RectTransform> dots = new List<RectTransform>();

        public void Init(App a)
        {
            self = this; app = a; var g = new GameObject("Interface"); g.transform.SetParent(transform, false); canvas = g.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            scaler = g.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1080, 1920); g.AddComponent<GraphicRaycaster>(); root = (RectTransform)g.transform;
            if (!EventSystem.current) { var e = new GameObject("Events"); e.transform.SetParent(transform, false); e.AddComponent<EventSystem>(); e.AddComponent<StandaloneInputModule>(); }
            corner = new RenderTexture(256, 256, 16) { name = "Corner map" }; var c = new GameObject("Corner map camera"); c.transform.SetParent(transform, false); cornerCam = c.AddComponent<Camera>(); cornerCam.enabled = false; cornerCam.orthographic = true; cornerCam.orthographicSize = 170; cornerCam.cullingMask = 1 << TownView.MapLayer; cornerCam.targetTexture = corner; cornerCam.clearFlags = CameraClearFlags.SolidColor; cornerCam.backgroundColor = new Color(0.14f, 0.16f, 0.26f, 1); cornerCam.nearClipPlane = 1; cornerCam.farClipPlane = 100;
        }
        /// <summary>Interface units as dots on this screen.</summary>
        public float Pixels(float units) => units * canvas.scaleFactor;
        void Update() { scaler.matchWidthOrHeight = Screen.width > Screen.height * 0.5625f ? 1 : 0; }

        RectTransform Clear(string name, bool dim)
        {
            if (screen) Destroy(screen.gameObject); clock = null; screen = Ui.Fill(root, name); if (dim) Ui.Paint(screen, Dim, null); return Column(screen);
        }
        static RectTransform Column(RectTransform p) { var r = Ui.Fill(p, "Column"); r.anchorMin = new Vector2(0.5f, 0); r.anchorMax = new Vector2(0.5f, 1); r.sizeDelta = new Vector2(1080, 0); return r; }

        // ------------------------------------------------------------------ menu
        string area; int areaOf = -1; // the part of town whose trips are open in the menu, and the trip that was picked when it was opened
        public void Menu(BoardReply board)
        {
            var p = Clear("Menu", false); Ui.Picture(p, "logo", Top, 0, -110, 800, 431); var by = Ui.Label(p, "Powered by " + Config.Studio, 40, Cream, Top, 0, -545, 900, 56); Ui.Shadow(by);
            Ui.Button(p, app.Sound.Muted ? "Sound off" : "Sound on", 24, Cream, Ink, TR, -30, -30, 170, 74, () => { app.Sound.Toggle(); Menu(board); });
            Ui.Button(p, Effects.Rich ? "Rich look" : "Fast look", 24, Cream, Ink, TR, -30, -114, 170, 74, () => { Effects.Rich = !Effects.Rich; Menu(board); });

            var time = Ui.Label(p, Daylight.Clock(TownView.Now).ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture) + " in Dar", 34, Cream, TL, 34, -38, 260, 60, TextAnchor.MiddleLeft); Ui.Shadow(time);
            string leader = board == null ? "Scores are offline right now" : board.today.Length > 0 ? $"Leader today: {board.today[0].name}  {Config.Clock(board.today[0].ms)}" : "No leader yet today. Be the first!";
            // the trips by part of town: a row of areas, and under it the trips of the open one. Every area gets the height of the longest, so that nothing jumps
            var races = app.Races; var areas = new List<string>(); foreach (var q in races) if (!areas.Contains(q.area)) areas.Add(q.area); int longest = 0; foreach (var n in areas) longest = Mathf.Max(longest, Array.FindAll(races, q => q.area == n).Length);
            if (areaOf != app.RouteIndex) { areaOf = app.RouteIndex; area = races[areaOf].area; } const int row = 82, tabs = 92; int more = tabs + longest * row - 312;
            var lead = Ui.Panel(p, Low, 0, 1010 + more, 1000, 92, Config.Sun); Ui.Label(lead.transform, leader, 42, Ink, Mid, -70, 0, 780, 70, TextAnchor.MiddleLeft); Ui.Label(lead.transform, "See all", 36, Ink, new Vector2(1, 0.5f), -34, 0, 150, 60, TextAnchor.MiddleRight); Ui.Click(lead.rectTransform, app.OpenBoard);

            var sheet = Ui.Panel(p, Low, 0, 24, 1032, 966 + more, Cream).transform; float wide = 980f / areas.Count;
            for (int i = 0; i < areas.Count; i++) { string n = areas[i]; bool on = n == area; var r = Ui.Panel(sheet, TL, 26 + i * wide, -22, wide - 8, tabs - 14, on ? Config.Sea : new Color(0, 0, 0, 0.07f)); Ui.Label(r.transform, n, 34, on ? Color.white : Ink, Mid, 0, 0, wide - 24, 60); Ui.Click(r.rectTransform, () => { area = n; Menu(board); }); }
            for (int i = 0, line = 0; i < races.Length; i++)
            {
                if (races[i].area != area) continue; int k = i; bool on = i == app.RouteIndex; var r = Ui.Panel(sheet, TL, 26, -26 - tabs - line++ * row, 980, row - 8, on ? Ink : new Color(0, 0, 0, 0.07f)); double a = races[i].near / 10.0, b = races[i].far / 10.0;
                Ui.Label(r.transform, races[i].from + " to " + races[i].to, 42, on ? Config.Sun : Ink, new Vector2(0, 0.5f), 34, 0, 660, 68, TextAnchor.MiddleLeft); Ui.Label(r.transform, b - a < 1 ? $"{b:0.#} km" : $"{a:0} to {b:0} km", 34, on ? Cream : Ink, new Vector2(1, 0.5f), -34, 0, 230, 60, TextAnchor.MiddleRight, Art.Text);
                Ui.Click(r.rectTransform, () => app.Choose(k, app.VehicleIndex));
            }
            for (int i = 0; i < 3; i++)
            {
                int k = i; bool on = i == app.VehicleIndex; var r = Ui.Panel(sheet, TL, 26 + i * 332, -346 - more, 316, 262, on ? Config.Sea : new Color(0, 0, 0, 0.07f)); var v = Ui.Picture(r.transform, VehicleSpec.All[i].Id, Mid, 0, 30, i == 0 ? 110 : i == 1 ? 78 : 104, i == 0 ? 256 : i == 1 ? 130 : 170); v.rectTransform.localRotation = Quaternion.Euler(0, 0, -90);
                Ui.Label(r.transform, VehicleSpec.All[i].Name, 42, on ? Color.white : Ink, Low, 0, 14, 300, 56); Ui.Click(r.rectTransform, () => app.Choose(app.RouteIndex, k));
            }
            Ui.Label(sheet, VehicleSpec.All[app.VehicleIndex].Blurb, 36, Ink, TL, 40, -622 - more, 952, 60, TextAnchor.MiddleCenter, Art.Text);
            var drive = Ui.Button(sheet, "DRIVE", 74, Config.Red, Color.white, TL, 26, -700 - more, 980, 140, app.Briefing); if (races[app.RouteIndex].area != area) Ui.Label(drive.transform, app.Route.From + " to " + app.Route.To, 28, Cream, Low, 0, 8, 900, 36); // another part of town is open than the picked trip's
            Ui.Button(sheet, "Race a friend", 40, Ink, Cream, TL, 26, -850 - more, 980, 92, FriendMenu);
        }

        // ------------------------------------------------------------------ briefing: three ways to get there
        public void Briefing(RoadsReply roads, int picked, Action<int> pick, Action go)
        {
            var p = Clear("Briefing", true); var r = app.Route; Ui.Label(p, Config.GameName, 58, Config.Sun, Top, 0, -40, 1000, 80, TextAnchor.MiddleCenter, Art.Display); Ui.Label(p, $"Get from {r.From} to {r.To}. Earliest one there wins.", 44, Cream, Top, 0, -122, 1000, 64);
            var pic = new MapPicture(app.World, r, 720, 620, r.Ways[picked].Line); if (mapTexture) Destroy(mapTexture); mapTexture = new Texture2D(pic.W, pic.H, TextureFormat.RGBA32, false); mapTexture.LoadRawTextureData(pic.Pixels); mapTexture.Apply(false, true);
            var frame = Ui.Panel(p, Top, 0, -205, 1000, 866, Cream); var raw = Ui.Box(frame.transform, "Map", Mid, 0, 0, 964, 830).gameObject.AddComponent<RawImage>(); raw.texture = mapTexture; raw.raycastTarget = false;
            var l = r.Ways[0].Line; var used = new List<Vector2> { Spot(pic, l.X[0], l.Y[0]), Spot(pic, r.FinishX, r.FinishY) }; // names to steer by, where there is room
            void Name(string n, double x, double y, Color c) { var a = Spot(pic, x, y); if (a.x < 0.04f || a.x > 0.8f || a.y < 0.03f || a.y > 0.97f) return; foreach (var o in used) if (Mathf.Abs(o.y - a.y) < 0.045f && Mathf.Abs(o.x - a.x) < 0.3f) return; used.Add(a); var dot = Ui.Box(raw.transform, "Place", a, 0, 0, 16, 16); dot.pivot = Mid; Ui.Paint(dot, c, "ui_dot", false); var t = Ui.Label(raw.transform, n, 27, Ink, a, 0, 0, 300, 34, TextAnchor.MiddleLeft); t.rectTransform.pivot = new Vector2(-0.05f, 0.5f); }
            foreach (var q in app.World.Data.landmarks) if (TownView.Known(q.n) != "") Name(TownView.Known(q.n), q.x / 10.0, q.y / 10.0, Config.Red); foreach (var q in app.World.Data.places) Name(q.n, q.x, q.y, Ink);
            Pin(raw.rectTransform, pic, l.X[0], l.Y[0], r.From); Pin(raw.rectTransform, pic, r.FinishX, r.FinishY, r.To); Ui.Label(p, "Pick your road. We guide you all the way.", 46, Config.Sun, Top, 0, -1080, 1000, 62);
            for (int i = 0; i < r.Ways.Length; i++)
            {
                int k = i, drivers = 0; if (roads != null) foreach (var q in roads.roads) if (q.way == i) drivers = q.drivers; bool on = i == picked; var row = Ui.Panel(p, Top, 0, -1152 - i * 112, 1000, 102, on ? Config.Red : Soft); Ui.Click(row.rectTransform, () => pick(k)); var w = r.Ways[i];
                Ui.Label(row.transform, w.Name, 42, Color.white, new Vector2(0, 1), 30, -6, 700, 54, TextAnchor.MiddleLeft); Ui.Label(row.transform, (w == r.Suggested ? "We suggest this one" : "") + (drivers > 0 ? (w == r.Suggested ? ", " : "") + (drivers == 1 ? "1 driver took it" : drivers + " drivers took it") : ""), 28, Cream, new Vector2(0, 0), 30, 6, 700, 38, TextAnchor.MiddleLeft, Art.Text);
                Ui.Label(row.transform, $"{w.Km:0.0} km", 42, Color.white, new Vector2(1, 0.5f), -30, 0, 190, 70, TextAnchor.MiddleRight);
            }
            Ui.Label(p, "One of the others is faster. Do you know which?", 38, Cream, Top, 0, -1494, 1000, 54, TextAnchor.MiddleCenter, Art.Text);
            Ui.Label(p, "Map © OpenStreetMap contributors, Overture Maps", 26, Cream, Low, 0, 8, 1000, 36, TextAnchor.MiddleCenter, Art.Text); Ui.Label(p, "Lost? The arrow at the top brings you back.", 34, Cream, Low, 0, 200, 1000, 50, TextAnchor.MiddleCenter, Art.Text);
            Ui.Button(p, "GO!", 70, Config.Red, Color.white, Low, 135, 40, 730, 150, go); Ui.Button(p, "Back", 36, Cream, Ink, BL, 40, 40, 250, 150, app.OpenMenu);
        }
        static Vector2 Spot(MapPicture pic, double x, double y) { pic.Find(x, y, out float u, out float v); return new Vector2(u, v); }
        static void Pin(RectTransform map, MapPicture pic, double x, double y, string name)
        {
            pic.Find(x, y, out float u, out float v); var a = new Vector2(u, v); var dot = Ui.Box(map, "Pin", a, 0, 0, 44, 44); dot.pivot = Mid; Ui.Paint(dot, Ink, "ui_dot", false); var tag = Ui.Panel(map, a, 0, 0, 230, 62, Ink); tag.rectTransform.pivot = new Vector2(u > 0.65f ? 1.12f : -0.12f, 0.5f); tag.raycastTarget = false; Ui.Label(tag.transform, name, 40, Config.Sun, Mid, 0, 0, 210, 54);
        }

        // ------------------------------------------------------------------ friends
        void FriendMenu()
        {
            var p = Clear("Friends", true); var box = Ui.Panel(p, Mid, 0, 0, 960, 760, Cream).transform; Ui.Label(box, "Race a friend", 66, Ink, Top, 0, -40, 860, 90, TextAnchor.MiddleCenter, Art.Display); var r = app.Route;
            Ui.Label(box, $"Make a code for {r.From} to {r.To} and send it to a friend. You both start at the same moment, wherever you are.", 38, Ink, Top, 0, -140, 840, 130, TextAnchor.MiddleCenter, Art.Text);
            Ui.Button(box, "Make a code", 50, Config.Red, Color.white, Top, 0, -300, 840, 130, () => app.WithName(() => app.JoinRoom(null))); Ui.Button(box, "I have a code", 50, Config.Sea, Color.white, Top, 0, -446, 840, 130, () => app.WithName(() => Web.Ask("Type your friend's code", "", 4, true, app.JoinRoom))); Ui.Button(box, "Back", 38, Ink, Cream, Top, 0, -600, 840, 100, app.OpenMenu);
        }
        public void Lobby(RoomReply room, bool host)
        {
            var p = Clear("Lobby", true); var box = Ui.Panel(p, Mid, 0, 0, 980, 1420, Cream).transform; var r = app.Route; Ui.Label(box, r.From + " to " + r.To, 50, Ink, Top, 0, -36, 900, 70); Ui.Label(box, "Your code", 38, Ink, Top, 0, -116, 900, 50, TextAnchor.MiddleCenter, Art.Text);
            var code = Ui.Panel(box, Top, 0, -170, 860, 190, Ink); Ui.Label(code.transform, string.Join(" ", room.code.ToCharArray()), 130, Config.Sun, Mid, 0, 0, 800, 170, TextAnchor.MiddleCenter, Art.Display);
            for (int i = 0; i < room.players.Length && i < 4; i++)
            {
                var q = room.players[i]; var row = Ui.Panel(box, Top, 0, -390 - i * 82, 860, 74, new Color(0, 0, 0, 0.07f)); Ui.Label(row.transform, q.name + (q.id == room.you ? " (you)" : ""), 42, Ink, new Vector2(0, 0.5f), 30, 0, 480, 64, TextAnchor.MiddleLeft); Ui.Label(row.transform, q.driving ? "still driving" : VehicleSpec.All[q.vehicle].Name, 36, Ink, new Vector2(1, 0.5f), -30, 0, 280, 60, TextAnchor.MiddleRight, Art.Text);
            }
            for (int i = 0; i < 3; i++) { int k = i; Ui.Button(box, VehicleSpec.All[i].Name, 30, i == app.VehicleIndex ? Config.Sea : new Color(0.85f, 0.8f, 0.7f), i == app.VehicleIndex ? Color.white : Ink, Low, -290 + i * 290, 300, 280, 90, () => app.LobbyVehicle(k)); }
            bool alone = room.players.Length < 2, busy = Array.Exists(room.players, q => q.driving), go = !alone && !busy; // the next race waits until everybody is back from the last one
            if (host) Ui.Button(box, go ? "START RACE" : alone ? "Waiting for a friend" : "A friend is still driving", go ? 56 : 40, go ? Config.Red : new Color(0.6f, 0.55f, 0.5f), Color.white, Low, 0, 150, 860, 136, app.StartRoom); else Ui.Label(box, "Waiting for the host to start", 42, Ink, Low, 0, 170, 860, 90);
            Ui.Button(box, "Leave", 34, Ink, Cream, Low, 0, 40, 860, 90, app.OpenMenu);
        }

        // ------------------------------------------------------------------ racing
        public void Racing()
        {
            Clear("Race", false); dials = Ui.Fill(screen, "Dials"); var p = dials; dots.Clear(); var tl = Ui.Panel(p, TL, 28, -28, 400, 118, Soft); clock = Ui.Label(tl.transform, "0:00.00", 84, Color.white, Mid, 0, 2, 370, 110);
            var st = Ui.Panel(p, TL, 28, -156, 400, 62, Config.Green); street = Ui.Label(st.transform, "", 38, Color.white, Mid, 0, 0, 370, 54); var pl = Ui.Panel(p, TL, 28, -228, 200, 62, Soft); place = Ui.Label(pl.transform, "", 38, Config.Sun, Mid, 0, 0, 180, 54);
            var map = Ui.Panel(p, TR, -28, -28, 292, 292, Cream); map.raycastTarget = false; var hold = Ui.Box(map.transform, "Corner map", Mid, 0, 0, 270, 270); var raw = hold.gameObject.AddComponent<RawImage>(); raw.texture = corner; raw.raycastTarget = false; goal = Ui.Box(hold, "Goal", Mid, 0, 0, 40, 40); Ui.Paint(goal, Config.Red, "ui_dot", false); me = Ui.Box(hold, "Me", Mid, 0, 0, 40, 40); Ui.Paint(me, Config.Sun, "ui_arrow", false);
            Ui.Button(screen, "Quit", 26, Cream, Ink, TR, -28, -334, 140, 66, app.OpenMenu);
            warn = Ui.Panel(p, Top, 0, -330, 520, 110, Config.Red); warnText = Ui.Label(warn.transform, "POLISI! Under 50", 54, Color.white, Mid, 0, 0, 490, 100); warn.gameObject.SetActive(false);
            banner = Ui.Label(p, "", 170, Color.white, Mid, 0, 250, 1000, 230, TextAnchor.MiddleCenter, Art.Display); Ui.Shadow(banner); sub = Ui.Label(p, "", 48, Cream, Mid, 0, 100, 1000, 80); Ui.Shadow(sub);
            left = Pad(p, BL, 40, "ui_steer", false); right = Pad(p, BL, 292, "ui_steer", true); brake = Pad(p, BR, -292, "", false, "BRAKE"); gas = Pad(p, BR, -40, "", false, "GAS"); speed = Ui.Label(p, "0", 76, Color.white, Low, 0, 310, 300, 90); Ui.Shadow(speed); gear = Ui.Label(p, "", 38, Config.Sun, Low, 0, 392, 300, 50); Ui.Shadow(gear);
            var way = Ui.Panel(p, Top, 54, -28, 300, 292, Soft); turnArrow = Ui.Picture(way.transform, "ui_arrow", Mid, 0, 62, 118, 118).rectTransform; turnText = Ui.Label(way.transform, "", 46, Config.Sun, Low, 0, 92, 284, 54); turnStreet = Ui.Label(way.transform, "", 30, Color.white, Low, 0, 52, 284, 40); goText = Ui.Label(way.transform, "", 28, Cream, Low, 0, 12, 284, 38, TextAnchor.MiddleCenter, Art.Text);
        }
        /// <summary>While the camera circles the starting point: where you are, and where you are going.</summary>
        public void Arrive(Race race, bool skip)
        {
            var w = race.World; string at = "", by = ""; w.RoadGap(race.X, race.Y, out int on); if (on >= 0) at = w.Strips[on].Name; double best = 200;
            foreach (var q in w.Data.landmarks) { if (TownView.Known(q.n) == "") continue; double dx = q.x / 10.0 - race.X, dy = q.y / 10.0 - race.Y, d = Math.Sqrt(dx * dx + dy * dy); if (d < best) { best = d; by = (d < 60 ? "next to " : "near ") + TownView.Known(q.n); } }
            string line = at != "" ? "On " + at + (by != "" ? ", " + by : "") : by != "" ? char.ToUpper(by[0]) + by.Substring(1) : "";
            arrive = Ui.Fill(screen, "Arrive"); var p = Ui.Panel(arrive, Low, 0, 60, 1000, 330, Soft).transform; Ui.Label(p, "You are here", 44, Cream, Top, 0, -14, 940, 54); Ui.Label(p, race.Route.From.ToUpper(), 120, Config.Sun, Top, 0, -64, 940, 130, TextAnchor.MiddleCenter, Art.Display); Ui.Label(p, line, 44, Color.white, Top, 0, -196, 940, 56); startsIn = Ui.Label(p, "", 40, Cream, Top, 0, -258, 940, 54);
            if (skip) Ui.Button(arrive, "Skip", 34, Config.Red, Color.white, TR, -180, -334, 180, 66, app.SkipOpening); heading = "Drive to " + race.Route.To + ". Starts in ";
        }
        string heading = "";
        public void Touring(bool on, int seconds)
        {
            if (dials && dials.gameObject.activeSelf == on) dials.gameObject.SetActive(!on); if (!arrive) return; if (arrive.gameObject.activeSelf != on) arrive.gameObject.SetActive(on); if (on) startsIn.text = heading + seconds;
        }
        static Image Pad(Transform p, Vector2 a, float x, string icon, bool flip, string word = null) { var r = Ui.Box(p, word ?? icon, a, x, 60, 236, 236); var i = Ui.Paint(r, Color.white, "ui_round", false); if (word != null) { Ui.Shadow(Ui.Label(r, word, 46, Color.white, Mid, 0, 0, 200, 80)); return i; } var g = Ui.Picture(r, icon, Mid, 0, 0, 130, 130); if (flip) g.rectTransform.localScale = new Vector3(-1, 1, 1); return i; }
        /// <summary>The next turn, big enough to read at speed.</summary>
        public void Lead(Guide g, string to, float km)
        {
            if (!turnArrow) return; bool back = g.Back || g.Lost; turnArrow.localRotation = Quaternion.Euler(0, 0, g.Back ? 180 : g.Turn < 0 ? 90 : g.Turn > 0 ? -90 : 0); int m = Mathf.Max(10, Mathf.RoundToInt((float)g.TurnIn / 10) * 10);
            turnText.text = g.Lost ? "Find a road" : g.Back ? "Turn round" : g.Turn == 0 ? "Straight on" : (g.Turn < 0 ? "Left" : "Right") + (g.TurnIn < 15 ? " now" : $" in {m} m"); turnText.color = back && Time.time % 0.6f < 0.3f ? Config.Red : Config.Sun; turnStreet.text = g.Lost || g.Back ? "" : g.Street; goText.text = $"{to} {km:0.0} km";
        }
        /// <summary>The part of town you are in.</summary>
        static string Area(Race race) { string n = ""; double best = 330 * 330; foreach (var q in race.World.Data.places) { double dx = q.x - race.X, dy = q.y - race.Y, d = dx * dx + dy * dy; if (d < best) { best = d; n = q.n; } } return n; }
        public void Say(string big, string small, float seconds) { if (!banner) return; banner.text = big; sub.text = small; bannerUntil = Time.time + seconds; }

        public void Tick(Race race, RaceView view, Sim.Input input, int position, int of)
        {
            if (!clock) return; clock.text = Config.Clock((int)(race.Tick * 1000L / Race.Hz)); speed.text = Mathf.RoundToInt((float)Math.Abs(race.Speed) * 3.6f) + " km/h"; gear.text = race.Down > 0 ? "" : race.Speed < -0.3 ? "Reverse" : "Gear " + (race.Gear + 1); place.text = of > 1 ? $"{position} of {of}" : ""; place.transform.parent.gameObject.SetActive(of > 1);
            string s = race.StripUnder >= 0 ? race.World.Strips[race.StripUnder].Name : ""; string area = Area(race); if (area != "") s = s == "" ? area : s + ", " + area; if (s != "") street.text = s; street.transform.parent.gameObject.SetActive(street.text != "");
            Lit(left, (input & Sim.Input.Left) != 0); Lit(right, (input & Sim.Input.Right) != 0); Lit(gas, (input & Sim.Input.Gas) != 0); Lit(brake, (input & Sim.Input.Brake) != 0); if (Time.time > bannerUntil && banner.text != "") banner.text = sub.text = "";
            // the nearest policeman ahead or close by, and whether he is looking your way
            int cop = -1; double close = 80 * 80; for (int i = 0; i < race.World.Police.Length; i++) { var z = race.World.Police[i]; double dx = z.Px - race.X, dy = z.Py - race.Y, d = dx * dx + dy * dy; if (d < close && (d < 144 || dx * race.Hx + dy * race.Hy > 0)) { close = d; cop = i; } }
            bool eyes = cop >= 0 && race.Watched(cop), bad = race.Doing != Offence.None || race.Speed > Race.SpeedLimit + 0.8; warn.gameObject.SetActive(cop >= 0 && race.Held <= 0); warn.color = !eyes ? Config.Green : bad && Time.time % 0.4f < 0.2f ? Config.Blue : Config.Red;
            warnText.text = !eyes ? "Polisi looks away" : race.Doing == Offence.WrongWay ? "POLISI! Wrong way" : race.Doing == Offence.BusLane ? "POLISI! Bus lane" : bad ? "POLISI! Under 50" : "POLISI is watching";

            var at = view.Position; var up = view.Heading; if (Time.frameCount % 2 == 0) { cornerCam.transform.position = new Vector3(at.x, at.y, -50) + (Vector3)(up * 40); cornerCam.transform.rotation = Quaternion.LookRotation(Vector3.forward, up); cornerCam.Render(); }
            me.anchoredPosition = OnMap(at, at, up); goal.anchoredPosition = OnMap(new Vector2((float)race.Route.FinishX, (float)-race.Route.FinishY), at, up);
            for (int i = 0; i < view.Rivals.Count; i++) { if (i == dots.Count) { var d = Ui.Box(me.parent, "Rival", Mid, 0, 0, 20, 20); Ui.Paint(d, Color.white, "ui_dot", false); dots.Add(d); } var g = view.Rivals[i]; dots[i].gameObject.SetActive(!g.Done && !g.Out && (g.Pos - at).magnitude < 160); dots[i].anchoredPosition = OnMap(g.Pos, at, up); }
        }
        static Vector2 OnMap(Vector2 p, Vector2 at, Vector2 up) { p -= at + up * 40; var q = new Vector2(p.x * up.y - p.y * up.x, p.x * up.x + p.y * up.y) * (135f / 170f); float m = Mathf.Max(Mathf.Abs(q.x), Mathf.Abs(q.y)); return m > 118 ? q * 118 / m : q; }
        static void Lit(Image i, bool on) { i.color = on ? Config.Sun : Color.white; i.rectTransform.localScale = Vector3.one * (on ? 0.92f : 1); }

        // ------------------------------------------------------------------ results
        public void Results(int ms, RunReply reply, bool waiting, RoomReply room, Action share)
        {
            var p = Clear("Results", true); var r = app.Route; Ui.Label(p, $"You reached {r.To}", 60, Cream, Top, 0, -90, 1000, 90, TextAnchor.MiddleCenter, Art.Display); Ui.Label(p, Config.Clock(ms), 200, Config.Sun, Top, 0, -190, 1000, 230, TextAnchor.MiddleCenter, Art.Display);
            string line = waiting ? "Checking your run..." : reply == null ? "Not saved yet. Check your connection and send it again." : !string.IsNullOrEmpty(reply.error) ? reply.error : reply.todayRank == 1 ? "You lead Dar today!" : $"Number {reply.todayRank} today, {reply.allRank} of all time" + (reply.best ? ". Your best yet!" : ""); Ui.Label(p, line, 50, Cream, Top, 0, -430, 1000, 74);
            var box = Ui.Panel(p, Top, 0, -540, 1000, 660, Cream).transform; bool live = room != null; Ui.Label(box, live ? "This race" : "Fastest today", 46, Ink, Top, 0, -24, 900, 64);
            if (live) { var list = new List<RoomPlayer>(room.players); foreach (var q in list) if (q.@out) q.ms = -1; list.Sort((a, b) => (a.ms > 0 ? a.ms : a.ms == 0 ? int.MaxValue - 1 : int.MaxValue).CompareTo(b.ms > 0 ? b.ms : b.ms == 0 ? int.MaxValue - 1 : int.MaxValue)); for (int i = 0; i < list.Count && i < 6; i++) Row(box, i, i + 1, list[i].name, list[i].vehicle, list[i].ms, list[i].id == room.you); }
            else if (reply != null && reply.today != null) for (int i = 0; i < reply.today.Length && i < 5; i++) { var e = reply.today[i]; Row(box, i, e.rank, e.name, e.vehicle, e.ms, e.me); }
            Ui.Button(p, "Share my time", 52, Config.Sea, Color.white, Low, 0, 390, 1000, 140, share); if (live) Ui.Button(p, "Back to our code", 52, Config.Red, Color.white, Low, 0, 230, 1000, 140, app.BackToLobby); else Ui.Button(p, "Again", 60, Config.Red, Color.white, Low, 0, 230, 1000, 140, app.StartSolo);
            Ui.Button(p, "Menu", 38, Cream, Ink, Low, -255, 90, 490, 116, app.OpenMenu); if (!waiting && reply == null) Ui.Button(p, "Send again", 38, Config.Sun, Ink, Low, 255, 90, 490, 116, app.Submit); else Ui.Button(p, "Change name", 38, Cream, Ink, Low, 255, 90, 490, 116, app.ChangeName);
        }
        static void Row(Transform box, int i, int rank, string name, int vehicle, int ms, bool mine)
        {
            var row = Ui.Panel(box, Top, 0, -100 - i * 90, 940, 82, mine ? Config.Sun : new Color(0, 0, 0, i % 2 == 0 ? 0.07f : 0.03f)); var t = row.transform; Ui.Label(t, rank.ToString(), 44, Ink, new Vector2(0, 0.5f), 16, 0, 90, 70); Ui.Label(t, name, 44, Ink, new Vector2(0, 0.5f), 120, 0, 380, 70, TextAnchor.MiddleLeft);
            Ui.Label(t, VehicleSpec.All[Mathf.Clamp(vehicle, 0, 2)].Name, 34, Ink, new Vector2(1, 0.5f), -230, 0, 200, 60, TextAnchor.MiddleRight, Art.Text); Ui.Label(t, ms > 0 ? Config.Clock(ms) : ms < 0 ? "out" : "driving", 44, Ink, new Vector2(1, 0.5f), -24, 0, 190, 70, TextAnchor.MiddleRight);
        }

        // ------------------------------------------------------------------ leaderboard
        public void Board(BoardReply b, bool today)
        {
            var p = Clear("Leaderboard", true); var r = app.Route; Ui.Label(p, today ? "Leader of the day" : "All time", 64, Config.Sun, Top, 0, -60, 1000, 90, TextAnchor.MiddleCenter, Art.Display); Ui.Label(p, r.From + " to " + r.To, 46, Cream, Top, 0, -150, 1000, 64);
            Ui.Button(p, "Today", 40, today ? Config.Sun : Cream, Ink, Top, -255, -230, 490, 100, () => Board(b, true)); Ui.Button(p, "All time", 40, today ? Cream : Config.Sun, Ink, Top, 255, -230, 490, 100, () => Board(b, false));
            var box = Ui.Panel(p, Top, 0, -350, 1000, 1140, Cream).transform; var list = b == null ? null : today ? b.today : b.all; int mine = b == null ? 0 : today ? b.todayRank : b.allRank;
            Ui.Label(box, b == null ? "No connection to the scores." : list.Length == 0 ? "Nobody has driven this one yet today." : today ? "A new day starts at midnight, Dar time" : "The fastest ever", 38, Ink, Top, 0, -26, 900, 60, TextAnchor.MiddleCenter, Art.Text);
            if (list != null) { for (int i = 0; i < list.Length && i < 10; i++) Row(box, i, list[i].rank, list[i].name, list[i].vehicle, list[i].ms, list[i].me); if (mine > 10) Row(box, 10, mine, Api.Name, app.VehicleIndex, today ? b.todayMs : b.allMs, true); }
            if (b != null && b.yesterday.Length > 0) Ui.Label(p, $"Yesterday: {b.yesterday[0].name}  {Config.Clock(b.yesterday[0].ms)}", 44, Cream, Top, 0, -1510, 1000, 70); Ui.Button(p, "Back", 50, Config.Red, Color.white, Low, 0, 60, 1000, 130, app.OpenMenu);
        }
        public void GameOver(string why, bool live) { var p = Clear("Game over", true); Ui.Label(p, "GAME OVER", 130, Config.Sun, Mid, 0, 330, 1000, 170, TextAnchor.MiddleCenter, Art.Display); Ui.Label(p, why, 50, Cream, Mid, 0, 170, 940, 150); if (live) Ui.Button(p, "Back to our code", 52, Config.Red, Color.white, Mid, 0, -20, 900, 140, app.BackToLobby); Ui.Button(p, "Try this road alone", 46, Config.Sea, Color.white, Mid, 0, -180, 900, 130, app.StartSolo); Ui.Button(p, "Menu", 42, Cream, Ink, Mid, 0, -330, 900, 120, app.OpenMenu); }
        /// <summary>While the town of another race is put together.</summary>
        public void Loading(RaceInfo to) { var p = Clear("Loading", true); Ui.Label(p, to.from + " to " + to.to, 64, Config.Sun, Mid, 0, 60, 1000, 90, TextAnchor.MiddleCenter, Art.Display); Ui.Label(p, "Building the town...", 46, Cream, Mid, 0, -40, 1000, 70); }
        public void Notice(string text, Action then) { var p = Clear("Notice", true); var box = Ui.Panel(p, Mid, 0, 0, 900, 420, Cream).transform; Ui.Label(box, text, 48, Ink, Top, 0, -40, 800, 200); Ui.Button(box, "OK", 50, Config.Red, Color.white, Low, 0, 40, 800, 120, then); }

        /// <summary>A plain text box, only used while playing inside the Unity editor.</summary>
        public static void AskInEditor(string title, string value, int max, Action<string> done)
        {
            var veil = Ui.Fill(self.root, "Ask"); Ui.Paint(veil, Dim, null); var box = Ui.Panel(veil, Mid, 0, 0, 900, 460, Cream).transform; Ui.Label(box, title, 50, Ink, Top, 0, -30, 820, 80); var f = Ui.Panel(box, Top, 0, -130, 800, 120, Color.white); var t = Ui.Label(f.transform, "", 60, Ink, Mid, 0, 0, 760, 100, TextAnchor.MiddleLeft);
            t.resizeTextForBestFit = false; var i = f.gameObject.AddComponent<InputField>(); i.textComponent = t; i.characterLimit = max; i.text = value; i.ActivateInputField(); Ui.Button(box, "OK", 50, Config.Red, Color.white, Low, 0, 40, 800, 120, () => { string v = i.text; Destroy(veil.gameObject); done(v); });
        }
    }
}
