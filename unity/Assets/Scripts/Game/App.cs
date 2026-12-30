using System;
using System.Collections;
using System.Collections.Generic;
using Darace.Sim;
using UnityEngine;

namespace Darace
{
    /// <summary>Starts everything and moves between menu, briefing, race and results. Press Play in any scene.</summary>
    public class App : MonoBehaviour
    {
        enum Mode { Menu, Waiting, Racing, Done }
        /// <summary>All races, for the menu. Each has its own map in StreamingAssets/Maps, and only the one being driven is fetched.</summary>
        public RaceInfo[] Races { get; private set; } public World World { get; private set; } /// <summary>The race that is loaded.</summary>
        public Route Route => World.Routes[0]; int loaded = -1; TownView town; Street street;
         public Sound Sound { get; private set; } public int RouteIndex { get; private set; } public int VehicleIndex { get; private set; }
        /// <summary>Which of the three roads the player picked. The guide follows it.</summary>
        public int WayIndex { get; private set; } Guide guide; RouteTracker toGo; float guideT, idle;
        static App self; Mode mode; Race race; Replay replay; readonly List<int> driven = new List<int>(); Bot bot; RaceView view; Hud hud; Camera cam; float clock, startAt, tour; int lastBeep, shownPlace; float placeT; BoardReply board; int visit;
        // friends
        string room; int round, raced; RoomReply roomNow; bool wantStart, inRoom, lobbyOpen; string lobbyKey = ""; RunReply lastReply; int lastMs; byte[] card;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot() { if (!self) new GameObject("Darace").AddComponent<App>(); }

        void Awake()
        {
            if (self && self != this) { Destroy(gameObject); return; }
            self = this; name = "Darace"; Application.targetFrameRate = -1; Screen.sleepTimeout = SleepTimeout.NeverSleep; QualitySettings.vSyncCount = 1;
            Races = JsonUtility.FromJson<RaceList>(Resources.Load<TextAsset>("Maps/races").text).races; RouteIndex = Mathf.Clamp(PlayerPrefs.GetInt("route", 0), 0, Races.Length - 1); VehicleIndex = Mathf.Clamp(PlayerPrefs.GetInt("vehicle", 0), 0, 2);
            cam = Camera.main; if (!cam) { cam = new GameObject("Main Camera").AddComponent<Camera>(); cam.tag = "MainCamera"; } if (!cam.GetComponent<AudioListener>()) cam.gameObject.AddComponent<AudioListener>();
            cam.orthographic = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.grey; cam.nearClipPlane = 0.5f; cam.farClipPlane = 460; cam.allowHDR = false; cam.cullingMask = ~(1 << TownView.MapLayer | 1 << 9);
            StartCoroutine(Open());
        }
        /// <summary>Fetches the town of the first trip, builds it and shows the menu. The rest follows while the player looks at the menu.</summary>
        IEnumerator Open()
        {
            Web.Stage("Fetching your trip"); yield return Fetch(RouteIndex); if (map == null) { Web.Stage("Could not fetch the trip. Check your connection.", true); yield break; }
            Web.Stage("Building the town"); yield return null; yield return null; // so that the words are on screen first
            town = new GameObject("Town").AddComponent<TownView>(); view = new GameObject("Race").AddComponent<RaceView>(); view.Init(cam, town.Cover); Load(); Sound = gameObject.AddComponent<Sound>(); street = gameObject.AddComponent<Street>(); hud = gameObject.AddComponent<Hud>(); hud.Init(this); OpenMenu(); Web.Ready();
            foreach (var k in TrafficKind.All) { yield return null; Art.Model(k.Sprite); Art.Surface("model " + k.Sprite); Art.Model(k.Sprite + "_far"); } // load the traffic now, one kind in each picture, and not in the middle of a race
        }

        // ---- menu ----
        public void OpenMenu()
        {
            visit++; room = null; inRoom = lobbyOpen = false; roomNow = null; Demo(); hud.Menu(board); LoadBoard(b => { if (mode == Mode.Menu && !lobbyOpen) hud.Menu(b); });
        }
        /// <summary>The drive behind the menu and the lobby, by a computer driver in the town that is loaded.</summary>
        void Demo() { mode = Mode.Menu; race = new Race(World, 0, VehicleIndex); bot = new Bot(race) { Care = 0.8 }; view.Begin(race); clock = 0; }
        void LoadBoard(Action<BoardReply> then) { int v = visit; StartCoroutine(Api.Get<BoardReply>($"api/board?route={RouteIndex}&player={Api.Player}", b => { if (v != visit) return; board = b; then(b); })); }
        public void Choose(int route, int vehicle) { if (route != RouteIndex) board = null; RouteIndex = route; VehicleIndex = vehicle; PlayerPrefs.SetInt("vehicle", vehicle); if (loaded == route) OpenMenu(); else StartCoroutine(Travel()); }
        IEnumerator Travel()
        {
            int v = ++visit; hud.Loading(Races[RouteIndex]); yield return null; yield return Fetch(RouteIndex); if (v != visit) yield break;
            if (map == null) { Back(); hud.Notice("Could not fetch that trip. Check your connection.", OpenMenu); yield break; } yield return null; Load(); OpenMenu();
        }
        /// <summary>The town that was chosen did not come: stay with the one that is there.</summary>
        void Back() { RouteIndex = loaded; board = null; }
        MapData map; int mapOf = -1;
        /// <summary>Gets the map of a race ready for Load. Null in map: it could not be fetched.</summary>
        IEnumerator Fetch(int route)
        {
            if (route == loaded || mapOf == route && map != null) yield break; map = null; mapOf = route; byte[] b = null; yield return Packs.Get("Maps/" + Races[route].id + ".pack", q => b = q); if (b != null && mapOf == route) map = JsonUtility.FromJson<MapData>(System.Text.Encoding.UTF8.GetString(b));
        }
        /// <summary>Puts the town of the chosen race in place of the one before. Fetch must have brought its map.</summary>
        void Load()
        {
            if (loaded == RouteIndex) return; loaded = RouteIndex; World = new World(map); map = null; mapOf = -1; PlayerPrefs.SetInt("route", RouteIndex); WayIndex = Array.IndexOf(Route.Ways, Route.Suggested); var l = Route.Ways[0].Line; view.Forget(); town.Build(World, new Vector2((float)l.X[0], (float)-l.Y[0])); Resources.UnloadUnusedAssets();
        }
        public void OpenBoard() { visit++; hud.Board(board, true); LoadBoard(b => hud.Board(b, true)); }
        public void Briefing()
        {
            int v = ++visit; void Show(RoadsReply r) => hud.Briefing(r, WayIndex, k => { WayIndex = k; Show(r); }, StartSolo); Show(null); StartCoroutine(Api.Get<RoadsReply>("api/roads?route=" + RouteIndex, r => { if (v == visit && r != null) Show(r); }));
        }
        /// <summary>Asks for a name when there is none yet. Without: what to do when the player closes the question; nothing if left out.</summary>
        public void WithName(Action then, Action without = null) { if (Api.Name != "") then(); else Web.Ask("What should we call you?", "", 14, false, n => { Api.Name = Tidy(n); then(); }, without); }
        public void ChangeName() => Web.Ask("What should we call you?", Api.Name, 14, false, n => { Api.Name = Tidy(n); if (mode == Mode.Done) Submit(); });
        static string Tidy(string n) { n = (n ?? "").Trim(); return n == "" ? "Dereva" : n.Length > 14 ? n.Substring(0, 14) : n; }

        // ---- race ----
        public void StartSolo()
        {
            inRoom = false; room = null; Begin(Config.Opening); int v = visit;
            StartCoroutine(Api.Get<GhostReply>($"api/ghosts?route={RouteIndex}&player={Api.Player}&max={Config.Ghosts}" + (board != null && board.allMs > 0 ? "&ms=" + board.allMs : ""), r =>
            {
                if (r == null || r.ghosts == null || v != visit) return; ghostHz = Mathf.Max(1, r.hz);
                foreach (var g in r.ghosts) { byte[] b; try { b = Convert.FromBase64String(g.track); } catch (FormatException) { continue; } if (b.Length < 8) continue; var t = new short[b.Length / 2]; for (int i = 0; i < t.Length; i++) t[i] = (short)(b[2 * i] | b[2 * i + 1] << 8); view.Rivals.Add(new Rival { Name = g.name, Vehicle = g.vehicle, Ms = g.ms, Track = t, Middle = new Vector2(World.MidX, -World.MidY) }); }
            }));
        }
        int ghostHz = 5;
        void Begin(float wait)
        {
            visit++; raced = round; lobbyOpen = false; race = new Race(World, 0, VehicleIndex); replay = new Replay(); driven.Clear(); bot = null; view.Begin(race); clock = 0; mode = Mode.Waiting; startAt = Time.unscaledTime + wait; tour = wait > 5 ? wait - 3 : 0; lastBeep = 99; lastReply = null; card = null; shownPlace = 1;
            behind = 0; isOut = false; hud.Racing(); guide = new Guide(World, 0, WayIndex); toGo = new RouteTracker(race.Route.Ways[WayIndex]); guideT = 0; idle = 0; Lead(); if (tour > 0) hud.Arrive(race, !inRoom);
        }
        /// <summary>Straight to the countdown, for people who know the place by now.</summary>
        public void SkipOpening() { if (mode == Mode.Waiting && !inRoom) { startAt = Mathf.Min(startAt, Time.unscaledTime + 3); tour = 0; } }

        void Update()
        {
            if (race == null) return; // the first town is still on its way
            float real = Time.unscaledDeltaTime, dt = Mathf.Min(real, 0.1f), shown = 1; var input = Sim.Input.None;
            if (mode == Mode.Waiting)
            {
                float left = startAt - Time.unscaledTime; int n = Mathf.CeilToInt(left); for (clock += dt; clock >= 1f / Race.Hz; clock -= 1f / Race.Hz) race.Idle(Mathf.CeilToInt(left * Race.Hz)); if (tour > 0) shown = Mathf.Clamp01(1 - (left - 3) / tour); hud.Touring(shown < 1, n); if (n != lastBeep) { lastBeep = n; if (n > 0 && n <= 3) { Sound.Beep(); hud.Say(n.ToString(), Hint, 1.1f); } }
                if (left <= 0) { mode = Mode.Racing; clock = inRoom ? -left - real : 0; /* friends have been driving since then */ Sound.Go(); hud.Say("TWENDE!", "", 1); }
            }
            if (mode == Mode.Menu || mode == Mode.Racing)
            {
                // The race keeps real time down to 2 frames a second. A player alone who looks at another tab stops the race; with friends it goes on, at most 10 seconds a frame.
                clock += mode == Mode.Menu ? dt : inRoom ? real : Mathf.Min(real, 0.5f); if (mode == Mode.Racing) input = Controls();
                for (int n = 0; clock >= 1f / Race.Hz && n < 10 * Race.Hz; clock -= 1f / Race.Hz, n++)
                {
                    if (mode == Mode.Menu) { race.Step(bot.Next()); if (race.Finished || race.Tick > 60 * 90) { Demo(); break; } }
                    else { bool late = clock > 0.5f; var press = late ? Sim.Input.None : input; replay.Add(press); race.Step(press); if (!late) React(); if (race.Tick % (Race.Hz / 5) == 0) { driven.Add((int)(race.X * 10)); driven.Add((int)(race.Y * 10)); } }
                    view.AfterStep(); if (mode == Mode.Racing && race.Finished) { Finish(); break; } if (mode == Mode.Racing && race.Tick >= Race.MaxTicks - 120 * Race.Hz && TooLong()) break;
                }
            }
            if (mode == Mode.Racing) { guideT += dt; if (guideT > 0.1f) { guideT = 0; Lead(); } idle = race.Speed < 1 && input == Sim.Input.None && race.Held <= 0 ? idle + dt : 0; if (idle > 2) { idle = 0; hud.Say("", Hint, 1.8f); } } else if (mode != Mode.Waiting) view.HideWay();
            float secs = race.Tick / (float)Race.Hz; foreach (var g in view.Rivals) if (g.Live) g.Glide(dt, 0.25f); else g.Play(mode == Mode.Racing ? secs + clock : secs, ghostHz);
            view.Braking = (input & Sim.Input.Brake) != 0; Sound.Skid(mode == Mode.Racing && race.Sliding ? Mathf.Clamp01((float)race.Speed / 25) : 0);
            town.Signals(race.Tick); view.Draw(mode == Mode.Waiting || mode == Mode.Done ? 1 : Mathf.Clamp01(clock * Race.Hz), dt, mode == Mode.Menu, shown); Sound.Engine((float)race.Rpm, Mathf.Clamp01((float)(Math.Abs(race.Speed) / race.V.Top)), VehicleIndex, mode == Mode.Racing || mode == Mode.Waiting);
            street.Listen(race, mode == Mode.Menu ? 0 : mode == Mode.Done ? 0.4f : 1, Sound.Muted, dt);
            if (mode == Mode.Waiting || mode == Mode.Racing) { placeT += dt; if (placeT > 1f / 3) { placeT = 0; shownPlace = Place(); if (mode == Mode.Racing) CheckOut(); } if (mode == Mode.Done) return; hud.Tick(race, view, input, shownPlace, view.Rivals.Count + 1); }
        }

        static string Hint => Application.isMobilePlatform ? "Hold GAS to go. BRAKE slows down, then reverses" : "Up: go    Down: slow down, reverse    Left, Right: turn";
        /// <summary>Shows the way on from here, whichever road the player is on.</summary>
        void Lead()
        {
            guide.Update(race.X, race.Y, race.Hx, race.Hy, 300, race.Level); toGo.Update(race.X, race.Y); view.ShowWay(guide); hud.Lead(guide, race.Route.To, (float)(toGo.Remaining / toGo.Length * race.Route.Ways[WayIndex].Km));
        }

        /// <summary>Seconds of driving left by the best road, so positions are fair whichever way people go.</summary>
        float Remaining(double x, double y, float last) { double v = World.SecondsLeft(0, x, y); return v < 0 ? last : (float)v; }
        int Place() { mine = Remaining(race.X, race.Y, mine); int p = 1; foreach (var g in view.Rivals) { g.Left = g.Done ? 0 : Remaining(g.Pos.x, -g.Pos.y, g.Left); if (!g.Out && g.Left < mine - 0.5f) p++; } return p; }

        /// <summary>Live races only: a driver who is far behind the leader, whatever road they chose, is out.</summary>
        void CheckOut()
        {
            if (!inRoom || race.Tick < 25 * Race.Hz) return; float lead = 1e9f; foreach (var g in view.Rivals) if (!g.Out) lead = Mathf.Min(lead, g.Left); if (lead > 1e8f) return;
            float allowed = Mathf.Max(18, Route.Suggested.Seconds * 0.2f); behind = mine - lead > allowed ? behind + 1f / 3 : 0;
            if (behind > 3) { mode = Mode.Done; isOut = true; Sound.Whistle(); hud.GameOver("You took the long way and lost the group.", true); }
        }
        float mine = 1e9f, behind; bool isOut;

        /// <summary>Keys: arrows or WASD, Space also brakes. On the screen: the left half turns, the right half has brake and gas.</summary>
        Sim.Input Controls()
        {
            bool Key(KeyCode a, KeyCode k) => UnityEngine.Input.GetKey(a) || UnityEngine.Input.GetKey(k);
            bool l = Key(KeyCode.LeftArrow, KeyCode.A), r = Key(KeyCode.RightArrow, KeyCode.D), b = Key(KeyCode.DownArrow, KeyCode.S) || UnityEngine.Input.GetKey(KeyCode.Space), g = Key(KeyCode.UpArrow, KeyCode.W);
            void Touch(Vector2 p) { if (p.y > Screen.height * 0.6f) return; float w = Screen.width, split = Mathf.Min(w * 0.25f, hud.Pixels(290)); if (p.x < split) l = true; else if (p.x < w / 2) r = true; else if (p.x < w - split) b = true; else g = true; }
            if (UnityEngine.Input.touchCount > 0) for (int i = 0; i < UnityEngine.Input.touchCount; i++) Touch(UnityEngine.Input.GetTouch(i).position); else if (UnityEngine.Input.GetMouseButton(0)) Touch(UnityEngine.Input.mousePosition);
            if (l && r) l = r = false; return (l ? Sim.Input.Left : 0) | (r ? Sim.Input.Right : 0) | (b ? Sim.Input.Brake : 0) | (g ? Sim.Input.Gas : 0);
        }

        void React()
        {
            foreach (var e in race.Events)
                switch (e.Kind)
                {
                    case EventKind.Crash: Sound.Crash((float)e.Power); Web.Buzz(20 + (int)(e.Power * 60)); break;
                    case EventKind.Pothole: Sound.Thud(); Web.Buzz(25); break;
                    case EventKind.Fall: Sound.Crash(1); Web.Buzz(250); hud.Say("UMEANGUKA!", "You turned too hard. They help you up", 2.6f); break;
                    case EventKind.Bump: Sound.Bump((float)e.Power); Web.Buzz(12); break;
                    case EventKind.Drift: Sound.Whoosh(); break;
                    case EventKind.Slip: Sound.Whoosh(); break;
                    case EventKind.Busted: Sound.Whistle(); Web.Buzz(200); hud.Say("SIMAMA!", race.Caught == Offence.WrongWay ? "He saw you go the wrong way" : race.Caught == Offence.BusLane ? "He saw you in the mwendokasi lane" : race.Caught == Offence.Crash ? "He saw you hit that car" : "He saw you speeding", 3.2f); break;
                    case EventKind.Person: Sound.Thud(); Web.Buzz(200); hud.Say("UMEMGONGA MTU!", "You stop and help them up", 4.2f); break;
                    case EventKind.Unseen: hud.Say("UMEPONA!", "The police did not see you", 1.6f); break;
                }
        }

        /// <summary>The longest a race can last: a warning two minutes before, then it is over, because the score server would not take it.</summary>
        bool TooLong()
        {
            if (race.Tick == Race.MaxTicks - 120 * Race.Hz) hud.Say("2 MINUTES LEFT", "Then the race ends without a time", 4); if (race.Tick < Race.MaxTicks) return false;
            mode = Mode.Done; isOut = inRoom; Sound.Whistle(); hud.GameOver($"You did not get there within {Race.MaxTicks / Race.Hz / 60} minutes.", inRoom); return true;
        }
        void Finish()
        {
            mode = Mode.Done; lastMs = (int)(race.Tick * 1000L / Race.Hz); Sound.Go(); int v = visit; hud.Results(lastMs, null, true, inRoom ? roomNow : null, Share); void Send() { if (v == visit) Submit(); } WithName(Send, Send); // without a name the score server writes "Dereva"
        }
        /// <summary>Sends the race to the score server. Also the button "Send again" when that did not work.</summary>
        public void Submit()
        {
            int v = visit; hud.Results(lastMs, lastReply, lastReply == null, inRoom ? roomNow : null, Share); var send = new RunSend { version = Race.Version, route = RouteIndex, vehicle = VehicleIndex, player = Api.Player, name = Api.Name, replay = Convert.ToBase64String(replay.ToBytes()), room = inRoom ? room : null, round = raced };
            StartCoroutine(Api.Post<RunReply>("api/run", send, r => { if (v != visit) return; lastReply = r; card = null; board = null; hud.Results(lastMs, r, false, inRoom ? roomNow : null, Share); }, 60)); // the server drives the whole race again, and others may be waiting for that too
        }
        void Share()
        {
            var r = Route; string line = lastReply != null && lastReply.todayRank > 0 ? lastReply.todayRank == 1 ? "Leading Dar today!" : $"Number {lastReply.todayRank} today" : "Do you know Dar?"; if (card == null) card = ShareCard.Make(World, r, new Polyline(driven.ToArray()), VehicleIndex, lastMs, Tidy(Api.Name), line);
            string at = ShareCard.Address(); Web.Share(card, $"{r.From} to {r.To} in {Config.Clock(lastMs)}. Do you know Dar better than me?" + (at == "" ? "" : " https://" + at));
        }

        // ---- friends ----
        public void JoinRoom(string code)
        {
            int v = ++visit; var s = Me(); s.code = code; s.route = RouteIndex; hud.Notice("Connecting...", OpenMenu);
            StartCoroutine(Api.Post<RoomReply>(code == null ? "api/room/new" : "api/room", s, r =>
            {
                if (v != visit) return; if (r == null || !string.IsNullOrEmpty(r.error)) { hud.Notice(r == null ? "Cannot reach the game server." : r.error, OpenMenu); return; }
                StartCoroutine(Enter(r, v));
            }));
        }
        /// <summary>Into the lobby, once the town of that race is here.</summary>
        IEnumerator Enter(RoomReply r, int v)
        {
            RouteIndex = Mathf.Clamp(r.route, 0, Races.Length - 1); if (RouteIndex != loaded) { hud.Loading(Races[RouteIndex]); yield return null; yield return Fetch(RouteIndex); if (v != visit) yield break; if (map == null) { Back(); hud.Notice("Could not fetch the town of that race. Check your connection.", OpenMenu); yield break; } yield return null; }
            room = r.code; round = r.round; inRoom = lobbyOpen = true; Load(); Demo(); lobbyKey = ""; Heard(r); StartCoroutine(Talk(room));
        }
        RoomSend Me() => new RoomSend { player = Api.Player, name = Tidy(Api.Name), vehicle = VehicleIndex, code = room, x = (float)race.X, y = (float)race.Y, hx = (float)race.Hx, hy = (float)race.Hy, @out = isOut, driving = mode == Mode.Waiting || mode == Mode.Racing };
        IEnumerator Talk(string code)
        {
            while (room == code)
            {
                var s = Me(); s.start = wantStart; wantStart = false; yield return Api.Post<RoomReply>("api/room", s, r => { if (room == code && r != null && string.IsNullOrEmpty(r.error)) Heard(r); });
                yield return new WaitForSecondsRealtime(mode == Mode.Racing || mode == Mode.Waiting ? 0.2f : 0.6f);
            }
        }
        void Heard(RoomReply r)
        {
            roomNow = r; if (r.round > round) { round = r.round; if (r.startsIn > -2000) { Begin(Mathf.Max(0.1f, r.startsIn / 1000f)); } }
            string key = lobbyOpen ? "L" : "R"; foreach (var p in r.players) key += p.id + p.name + p.vehicle + "," + p.ms + p.host + p.@out + p.driving + ";";
            if (mode == Mode.Waiting || mode == Mode.Racing)
            {
                foreach (var p in r.players) { if (p.id == r.you) continue; var g = view.Rivals.Find(q => q.Id == p.id); if (g == null) view.Rivals.Add(g = new Rival { Id = p.id, Name = p.name, Vehicle = p.vehicle, Live = true }); g.Done = p.ms > 0; g.Out = p.@out; g.Hear(p.x, p.y, p.hx, p.hy); }
                for (int i = view.Rivals.Count - 1; i >= 0; i--) { var g = view.Rivals[i]; if (g.Live && Array.FindIndex(r.players, p => p.id == g.Id) < 0) view.Remove(g); }
            }
            else if (key != lobbyKey) { if (lobbyOpen) hud.Lobby(r, Array.Exists(r.players, p => p.id == r.you && p.host)); else if (mode == Mode.Done && !isOut && Api.Name != "") hud.Results(lastMs, lastReply, lastReply == null, r, Share); }
            lobbyKey = key;
        }
        public void StartRoom() { if (roomNow != null && roomNow.players.Length > 1 && !Array.Exists(roomNow.players, p => p.driving)) wantStart = true; }
        public void LobbyVehicle(int k) { VehicleIndex = k; PlayerPrefs.SetInt("vehicle", k); lobbyKey = ""; if (roomNow != null) Heard(roomNow); }
        public void BackToLobby() { visit++; lobbyOpen = true; isOut = false; Demo(); lobbyKey = ""; if (roomNow != null) Heard(roomNow); }

        /// <summary>The web page calls this with what the player typed.</summary>
        public void OnAsked(string v) => Web.Asked(v);
    }
}
