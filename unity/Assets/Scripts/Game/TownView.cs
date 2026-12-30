using System;
using System.Collections;
using System.Collections.Generic;
using Darace.Sim;
using UnityEngine;

namespace Darace
{
    /// <summary>Puts the whole town on screen: ground, sea, roads, buildings, trees, people, police posts, sky.</summary>
    public class TownView : MonoBehaviour
    {
        public const int MapLayer = 8;      // only the corner-map camera draws this layer
        class Sign { public bool Far, Over; public Vector3 At; public Transform T; public SpriteRenderer Back; public TextMesh Name; public MeshRenderer NameDraw; }
        Transform sky, root, walls, street; Dictionary<long, List<int>> blocks; readonly Dictionary<long, Transform> raised = new Dictionary<long, Transform>(); World world; Light key; float nextHour, clouds; readonly List<Sign> signs = new List<Sign>(); readonly List<GameObject> names = new List<GameObject>(); int nextName; Dictionary<long, List<HouseKit.Placed>> kits; readonly Dictionary<long, Transform> light = new Dictionary<long, Transform>(), whole = new Dictionary<long, Transform>(); Dictionary<long, List<Action<SurfaceSet>>> plans; readonly Dictionary<long, Transform> built = new Dictionary<long, Transform>();
        Dictionary<long, List<Action<SurfaceSet>>> riches; readonly Dictionary<long, Transform> rich = new Dictionary<long, Transform>();
        class Lamp { public TrafficLight Of; public GameObject On; public MeshFilter Shape; public Vector3 At; } readonly List<Lamp> lamps = new List<Lamp>(); readonly Mesh[] burning = new Mesh[3];
        /// <summary>How far away balconies, wires, trees and people are built (metres). Slow phones get less.</summary>
        float detail = 190; Lens lens; Mirror mirror; Grass grass; readonly Cover cover = new Cover(); Landmark landmarks;
        /// <summary>The same for the goods, washing, cables and stains of StreetKit on the streets where races start.</summary>
        float fine = 115;

        /// <summary>What stands behind buildings. RaceView asks it about cars.</summary>
        public Cover Cover => cover;

        /// <summary>Clears away the town that was there and builds this one, seen from a starting point.</summary>
        public void Build(World w, Vector2 from)
        {
            if (!sky) { landmarks = new Landmark(this); Light(); Effects.Set(Effects.Full); if (Application.isMobilePlatform) { Effects.Set(Effects.Light); Less(1); } }
            else { StopAllCoroutines(); landmarks.Forget(); foreach (var f in root.GetComponentsInChildren<MeshFilter>(true)) if (f.sharedMesh) Destroy(f.sharedMesh); Destroy(root.gameObject); signs.Clear(); names.Clear(); lamps.Clear(); built.Clear(); rich.Clear(); light.Clear(); whole.Clear(); raised.Clear(); nextName = 0; }
            world = w; Art.Painted = Painted.Town(w); SetHour(); root = new GameObject("Town of " + w.Routes[0].To).transform; root.SetParent(transform, false);
            Vector3 On(double x, double y, float high = 0) => Art.At(x, y, (float)w.Ground(x, y) + high); var solid = new SurfaceSet(w);
            Add("Ground", MapMesh.Ground(w), -2, "grass", Color.white, "Earth"); Add("Banks and road works", MapMesh.Rivers(w, true), -1, "soil", Color.white); Add("Rivers", MapMesh.Rivers(w, false), 0, "", Color.white, "Sea"); Add("Bridges", MapMesh.Decks(w, solid), 1, "concrete", Color.white, "Earth"); foreach (var q in solid) foreach (var m in MapMesh.Split(q.Value)) Art.Solid(root, "Under the bridges", Art.ToMesh(m), Art.Surface(q.Key)); Add("Sea", MapMesh.Water(w), 1, "", Color.white, "Sea"); Add("Yards", MapMesh.Yards(w), 2, "concrete", Color.white); Add("Paving", MapMesh.Roads(w, 1.9, MapMesh.Paving, 4, true), 3, "slabs", Color.white); Add("Verges", MapMesh.Roads(w, 0.85, MapMesh.Grass, ends: false), 4, "grass", Color.white); Add("Roads", MapMesh.Roads(w, 0, MapMesh.Tarmac), 5, "road", Color.white); Add("Mwendokasi lanes", MapMesh.Roads(w, 0, MapMesh.Concrete), 6, "concrete", Color.white);
            Add("Markings", MapMesh.Markings(w), 7, "", Color.white); Add("Potholes", MapMesh.Holes(w), 8, "pothole", new Color(0.55f, 0.55f, 0.55f)); var pools = MapMesh.Pools(w); Add("Puddles", MapMesh.Puddles(w, pools), 9, "", Color.white, "Puddle");
            var eye = Camera.main; if (!lens) { lens = eye.gameObject.AddComponent<Lens>(); mirror = Mirror.On(eye); grass = gameObject.AddComponent<Grass>(); } mirror.Town(w, pools); grass.Town(w); foreach (var m in MapMesh.Split(MapMesh.Humps(w))) Art.Solid(root, "Speed humps", Art.ToMesh(m), Art.Surface("concrete")).shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

            cover.Town(w); walls = new GameObject("Buildings").transform; walls.SetParent(root, false); blocks = TownMesh.Plan(w); foreach (var k in blocks.Keys) if (Far(k, from) < Config.SeeTo) { var set = TownMesh.Raise(w, blocks[k]); var block = Block(raised, k, walls); foreach (var q in set) if (q.Value.Count > 0) Put(block, q.Key, q.Value); cover.Stand(blocks[k], true); }
            street = new GameObject("Close by").transform; street.SetParent(root, false); plans = TownMesh.Details(w); riches = StreetKit.Plan(w); kits = HouseKit.Plan(w); foreach (var k in kits.Keys) if (Away(k, from) < Config.SeeTo + HouseKit.Cell) Lay(k); // the ones you can see from the start; Model lays the others while you play
            StartCoroutine(Model()); StartCoroutine(Furnish()); StartCoroutine(Raise());

            foreach (var m in MapMesh.Split(MapMesh.Roads(w, 1.5, r => r.Class == "service" ? 0xFFFFFF60u : 0xFFFFFFFFu, flat: true))) Art.Show(root, "Corner map roads", Art.ToMesh(m), Art.Flat(""), 0, MapLayer);
            var blue = MapMesh.Water(w); for (int i = 0; i < blue.Col.Count; i += 4) { blue.Col[i] = 40; blue.Col[i + 1] = 150; blue.Col[i + 2] = 170; } Art.Show(root, "Corner map sea", Art.ToMesh(blue), Art.Flat(""), -1, MapLayer);

            var river = MapMesh.Rivers(w, false, true); for (int i = 0; i < river.Col.Count; i += 4) { river.Col[i] = 40; river.Col[i + 1] = 150; river.Col[i + 2] = 170; } if (river.Count > 0) foreach (var m in MapMesh.Split(river)) Art.Show(root, "Corner map rivers", Art.ToMesh(m), Art.Flat(""), -1, MapLayer);

            foreach (var z in w.Police)
            {
                w.Kerb(z, -40, 0.9, out var px, out var py); var r = Art.Stamp(root, "sign_50", 5); r.transform.localPosition = On(px, py, 2.4f); r.transform.localRotation = Art.Board(z.Tx, z.Ty); r.transform.localScale = Vector3.one * 0.7f;
            }
            // the lamps of the traffic lights; Signals lights them
            foreach (var q in w.Lights) foreach (var h in Models.Heads(w, q))
            {
                var r = Art.Show(root, "Traffic light", null, Art.Surface("glow"), 2); r.transform.localPosition = Art.At(h.X, h.Y, (float)(w.Ground(q.Px, q.Py) + h.Z)); r.transform.localRotation = Art.Facing(h.Tx, h.Ty); r.gameObject.SetActive(false); lamps.Add(new Lamp { Of = q, On = r.gameObject, Shape = r.GetComponent<MeshFilter>(), At = r.transform.position });
            }
            // street names on the corners, the way people remember turns
            foreach (var q in w.Data.signs)
            {
                var o = new GameObject("Sign " + q.n).transform; o.SetParent(root, false); o.localPosition = On(q.x / 10.0, q.y / 10.0, 3.5f); o.localScale = Vector3.one * 0.62f;
                var back = Art.Stamp(o, "sign_street", 12); back.transform.localScale = new Vector3(0.3f + q.n.Length * 0.135f, 1, 1); var name = Art.Words(o, q.n, 0.22f, Color.white, 13); signs.Add(new Sign { T = o, Back = back, Name = name, NameDraw = name.GetComponent<MeshRenderer>() });
            }
            // landmarks and parts of town: signs above the roofs that you can read from far off, and dots on the corner map
            void Pin(string n, double x, double y, float high, Color back, bool over = false)
            {
                var o = new GameObject("Place " + n).transform; o.SetParent(root, false); o.localPosition = On(x, y, high); var b = Art.Stamp(o, "sign_street", 12, back); b.transform.localScale = new Vector3(0.3f + n.Length * 0.135f, 1, 1); var t = Art.Words(o, n, 0.22f, Color.white, 13); signs.Add(new Sign { Far = true, Over = over, T = o, Back = b, Name = t, NameDraw = t.GetComponent<MeshRenderer>() });
            }
            foreach (var q in w.Data.landmarks) { if (Known(q.n) == "") continue; Pin(Known(q.n), q.x / 10.0, q.y / 10.0, High(q.n), new Color(1, 0.72f, 0.4f), true); var d = Art.Stamp(root, "ui_dot", 6, Config.Red); d.gameObject.layer = MapLayer; d.transform.localPosition = Art.At(q.x / 10.0, q.y / 10.0, 1); d.transform.localScale = Vector3.one * 9; }
            foreach (var q in w.Data.places) Pin(q.n, q.x, q.y, 10, Color.white);
            foreach (var q in signs) { q.At = q.T.position; foreach (var part in q.T.GetComponentsInChildren<Transform>(true)) part.gameObject.layer = Mirror.Hidden; } // names floating over the town are not in the water
            // the names of real buildings on their fronts, and of the mwendokasi stations at both ends
            void Fixed(string text, double x, double y, double z, double tx, double ty, double size) { // z counts from the sea
                var t = Art.Words(root, text, (float)size, Color.white, 11); t.transform.localPosition = Art.At(x, y, (float)z); t.transform.localRotation = Art.Board(tx, ty); t.gameObject.SetActive(false); names.Add(t.gameObject); }
            foreach (var q in w.Data.named) { Landmarks.Name(q, out var x, out var y, out var z, out var tx, out var ty, out var size, out _, out var high); Painted.Hang(w, q, high, ref x, ref y, ref z); Fixed(q.n, x, y, w.FloorAt(x + tx, y + ty) + z, tx, ty, size); }
            foreach (var q in w.Data.stops)
            {
                string text = (q.n == "" ? "Mwendokasi" : q.n).ToUpper(); double size = Math.Min(0.095, 2.7 / (2.7 * text.Length)); foreach (int e in new[] { -1, 1 }) { Stations.Board(q, e, out var x, out var y, out var tx, out var ty, out var z); Fixed(text, x, y, w.Ground(x, y) + z, tx, ty, size); }
            }
            foreach (var q in w.Data.waits ?? new SpotData[0])
            {   // on the front of the roof of a daladala stop
                if (q.d < 10) continue; double l = Math.Sqrt((double)q.tx * q.tx + (double)q.ty * q.ty), tx = q.tx / l, ty = q.ty / l, off = q.d > 40 ? -1.2 : 0, x = q.x / 10.0 + ty * off + tx * 1.22, y = q.y / 10.0 - tx * off + ty * 1.22; string text = (q.n == "" ? "Daladala" : q.n).ToUpper(); Fixed(text, x, y, w.Ground(x, y) + 2.57, -tx, -ty, Math.Min(0.09, 5 / (2.7 * text.Length)));
            }
            var seen = new HashSet<string>();
            foreach (var r in w.Routes)
            {
                r.Ways[0].Line.Sample(r.Ways[0].Line.Length, out var x, out var y, out var tx, out var ty); if (!seen.Add(r.To)) continue; w.RoadGap(x, y, out int on); double half = on < 0 ? 6.5 : w.Strips[on].Half + 1.2;
                var arch = Art.Solid(root, "Finish " + r.To, Art.ToMesh(Models.Finish(half)), Art.Surface("paint")).transform; arch.localPosition = On(x, y); arch.localRotation = Art.Facing(tx, ty); Label(arch, r.To.ToUpper(), 0.3f, Config.Sun, -0.3f, 6.25f);
            }
        }
        /// <summary>Words on the back of something, readable from behind it.</summary>
        public static TextMesh Label(Transform on, string text, float size, Color colour, float y, float height)
        { var t = Art.Words(on, text, size, colour, 14); t.transform.localPosition = new Vector3(0, y, -height); t.transform.localRotation = Quaternion.LookRotation(Vector3.up, Art.Up); return t; }

        void Add(string name, MeshLists m, int place, string surface, Color tint, string shader = "Layer") { if (m.Count == 0) return; var look = Art.Layer(place, surface, tint, shader); foreach (var part in name == "Sea" ? new List<MeshLists> { m } : MapMesh.Split(m)) Art.Show(root, name, Art.ToMesh(part), look, 0, name == "Bridges" || name == "Banks and road works" ? 0 : Mirror.Hidden).receiveShadows = true; }

        /// <summary>One sun with real shadows. Light from the sky and the mirror images in glass come from the same photo, coloured for the hour.</summary>
        void Light()
        {
            key = new GameObject("Sun").AddComponent<Light>(); key.transform.SetParent(transform, false); key.type = LightType.Directional; key.shadows = LightShadows.Soft; key.shadowStrength = 1; key.shadowBias = 0.04f; key.shadowNormalBias = 0.15f;
            QualitySettings.shadows = ShadowQuality.All; QualitySettings.shadowResolution = ShadowResolution.High; QualitySettings.shadowCascades = 2; QualitySettings.shadowProjection = ShadowProjection.StableFit; QualitySettings.shadowDistance = Config.Shadows; QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable;
            RenderSettings.skybox = null; RenderSettings.fog = false; RenderSettings.reflectionIntensity = 0;
            Shader.SetGlobalVector("_DaraceHazeRange", new Vector4(Config.SeeFrom, 1 / (Config.SeeTo - Config.SeeFrom), 0, 0)); Shader.SetGlobalFloat("_DaraceShadowEnd", Config.Shadows);
            SetHour(); var over = new Texture2D(128, 128, TextureFormat.R8, true, true) { name = "Clouds", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Trilinear }; over.SetPixelData(Daylight.CloudPicture(128), 0); over.Apply(true, true); Shader.SetGlobalTexture("_DaraceCloudMap", over);

            const int size = 64; var cube = new Cubemap(size, TextureFormat.RGBAHalf, true) { name = "Sky mirror", filterMode = FilterMode.Trilinear }; var data = Resources.Load<TextAsset>("Surfaces/sky").bytes; int at = 0;
            for (int m = 0; m < 7; m++) for (int f = 0; f < 6; f++) { cube.SetPixelData(data, m, (CubemapFace)f, at); at += (size >> m) * (size >> m) * 8; } cube.Apply(false, true); Shader.SetGlobalTexture("_DaraceSky", cube);

            var ball = new MeshLists(); const int seg = 32, rings = 16; for (int r = 0; r <= rings; r++) for (int i = 0; i <= seg; i++) { double a = r * Math.PI / rings, b = i * 2 * Math.PI / seg; ball.Vert(Math.Sin(a) * Math.Cos(b) * 400, Math.Sin(a) * Math.Sin(b) * 400, Math.Cos(a) * 400, 0, 0, 0xFFFFFFFF); }
            for (int r = 0; r < rings; r++) for (int i = 0; i < seg; i++) { int a = r * (seg + 1) + i; ball.Quad(a, a + 1, a + seg + 2, a + seg + 1); }
            var look = new Material(Resources.Load<Shader>("Shaders/Sky")) { mainTexture = Resources.Load<Texture2D>("Surfaces/skydome") }; sky = Art.Show(transform, "Sky", Art.ToMesh(ball), look, 0).transform;
        }

        /// <summary>What people call a landmark.</summary>
        public static string Known(string n)
        {
            switch (n) { case "campus_udsm": return "University of Dar es Salaam"; case "campus_coict": return "UDSM CoICT"; case "campus_isw": return "Institute of Social Work"; case "campus_dit": return "DIT"; case "campus_cbe": return "CBE"; case "campus_mzumbe": return "Mzumbe University"; case "campus_duce": return "DUCE"; case "campus_tia": return "TIA Uhasibu"; case "campus_muhas": return "Muhimbili University"; case "campus_ifm": return "IFM"; case "campus_out": return "Open University"; case "campus_veta": return "VETA"; case "campus_police": return "Police College"; case "campus_dmi": return "Maritime Institute"; }
            switch (n) { case "landmark_askari": return "Askari Monument"; case "landmark_clocktower": return "Clock Tower"; case "landmark_stjoseph": return "St Joseph"; case "landmark_azania": return "Azania Front"; case "landmark_uhuru": return "Uhuru Torch"; case "landmark_kariakoo": return "Kariakoo Market"; case "landmark_stadium": return "Mkapa Stadium"; case "landmark_askaricentre": return "Askari Centre"; case "landmark_mkapatowers": return "Mkapa Towers"; case "landmark_pssf": return "PSSSF Towers"; case "landmark_tpa": return "TPA Tower"; case "landmark_jubilee": return "Golden Jubilee Towers"; case "landmark_sgr": return "SGR Station"; case "landmark_tazara": return "TAZARA Station"; case "landmark_airport": return "Julius Nyerere Airport";
                case "landmark_millennium": return "Millennium Towers"; case "landmark_magufuli": return "Magufuli Bus Terminal"; case "landmark_stpeter": return "St Peter"; case "landmark_nyerere": return "Nyerere Bridge"; case "landmark_eaclc": return "EACLC Ubungo"; case "landmark_mlimani": return "Mlimani City"; case "landmark_mwenge": return "Mwenge Terminal"; case "landmark_oldstation": return "Central Railway Station"; case "landmark_tanzanite": return "Tanzanite Bridge"; case "landmark_oceanroad": return "Ocean Road Hospital"; case "landmark_agakhan": return "Aga Khan Hospital"; case "landmark_seacliff": return "Sea Cliff"; case "landmark_slipway": return "The Slipway"; case "landmark_coco": return "Coco Beach"; case "landmark_ferry": return "Kigamboni Ferry"; case "landmark_fishmarket": return "Fish Market"; case "landmark_ikulu": return "State House"; case "landmark_jnicc": return "Convention Centre"; case "landmark_hyatt": return "Hyatt Kilimanjaro"; case "landmark_harbourtower": return "Harbour Tower";
                case "landmark_boma": return "Old Boma"; case "landmark_cityhall": return "City Hall"; case "landmark_oldpost": return "Old Post Office"; case "landmark_atiman": return "Atiman House"; case "landmark_rita": return "RITA Tower"; case "landmark_rotana": return "Johari Rotana"; case "landmark_harbourview": return "Harbour View"; case "landmark_zanzibar": return "Zanzibar Ferry"; case "landmark_nbc": return "NBC House"; case "landmark_newafrica": return "New Africa Hotel"; default: return ""; } // petrol stations, cranes and the toll gate say what they are themselves
        }
        /// <summary>How high above the ground the sign of a landmark hangs.</summary>
        static float High(string n)
        {
            switch (n) { case "landmark_stadium": return 26; case "landmark_stjoseph": case "landmark_azania": case "landmark_sgr": case "landmark_eaclc": return 23; case "landmark_mkapatowers": case "landmark_pssf": case "landmark_tpa": case "landmark_jubilee": case "landmark_millennium": return 30; case "landmark_nyerere": case "landmark_tanzanite": case "landmark_seacliff": case "landmark_slipway": return 20; case "landmark_oceanroad": return 21; case "landmark_agakhan": return 23; case "landmark_ferry": return 9; case "landmark_fishmarket": return 9; case "landmark_ikulu": return 18; case "landmark_jnicc": return 18; case "landmark_hyatt": return 26; case "landmark_harbourtower": return 35; case "landmark_coco": return 9; case "landmark_airport": case "landmark_mlimani": case "landmark_magufuli": case "landmark_tazara": return 18; case "landmark_boma": return 10; case "landmark_cityhall": return 18; case "landmark_oldpost": return 12; case "landmark_atiman": return 12; case "landmark_rita": return 30; case "landmark_rotana": return 30; case "landmark_harbourview": return 28; case "landmark_zanzibar": return 14; case "landmark_nbc": return 26; case "landmark_newafrica": return 26; default: return 13; }
        }
        /// <summary>What the clock in Dar says, or the hour set in Config.</summary>
        public static DateTime Now { get { var utc = DateTime.UtcNow; return Config.Hour < 0 ? utc : utc.Date.AddHours(Config.Hour - 3); } }
        /// <summary>How dark it is: 0 by day, 1 when the lamps are on.</summary>
        public static float Dark { get; private set; }
        /// <summary>Puts the sun, the sky and the lamps where they are in Dar right now. Everybody in a live race sees the same sky.</summary>
        void SetHour()
        {
            var o = Daylight.At(Now); if (Art.Painted) o.Paint(); float turn = (float)o.KeyTurn * Mathf.Deg2Rad, height = (float)o.KeyHeight * Mathf.Deg2Rad, moved = (float)(o.SunTurn - Config.SunTurn) * Mathf.Deg2Rad; var to = new Vector3(Mathf.Sin(turn) * Mathf.Cos(height), Mathf.Cos(turn) * Mathf.Cos(height), -Mathf.Sin(height)); Dark = (float)o.Lamps;
            key.transform.rotation = Quaternion.LookRotation(-to, Vector3.up); void Set(string name, double[] c, float w = 0) => Shader.SetGlobalVector(name, new Vector4((float)c[0], (float)c[1], (float)c[2], w));
            Set("_DaraceSun", o.Key); Set("_DaraceHaze", o.Haze); Set("_DaraceFromSky", o.FromSky); Set("_DaraceFromSide", o.FromSide); Set("_DaraceFromGround", o.FromGround); Set("_DaraceSkyTint", o.Sky); Set("_DaraceDarks", o.Darks, (float)o.Darks[3]); Set("_DaraceLights", o.Lights, (float)o.Lights[3]); Lens.Sun = to; Lens.SunLight = Mathf.Clamp01((float)(o.Key[0] + o.Key[1] + o.Key[2]) / 2);
            Shader.SetGlobalVector("_DaraceSunDir", new Vector4(to.x, to.y, to.z, Mathf.Sin(height))); Shader.SetGlobalVector("_DaraceNight", new Vector4(Dark, (float)o.Stars, Mathf.Cos(moved), Mathf.Sin(moved))); clouds = (float)o.Clouds; nextHour = Time.unscaledTime + 15;
        }

        /// <summary>Shows on every traffic light in sight what it says at this tick of the race.</summary>
        public void Signals(int tick)
        {
            var c = Camera.main; if (!c) return; var p = c.transform.position; for (int i = 0; i < 3; i++) if (!burning[i]) burning[i] = Art.ToMesh(MapMesh.Lamp(i));
            foreach (var l in lamps) { bool near = (l.At - p).sqrMagnitude < 260 * 260; if (l.On.activeSelf != near) l.On.SetActive(near); if (!near) continue; var m = burning[World.Shows(l.Of, tick)]; if (l.Shape.sharedMesh != m) l.Shape.sharedMesh = m; }
        }

        /// <summary>Puts one mesh of a block on screen, as long as no building stands before it.</summary>
        void Put(Transform block, string surface, MeshLists shape) { cover.Add(block, Art.Solid(block, surface, Art.ToMesh(shape), Art.Surface(surface)), shape); }
        static double Far(long block, Vector2 p) { Models.Middle(block, out var x, out var y, TownMesh.Block); return Math.Sqrt((x - p.x) * (x - p.x) + (y + p.y) * (y + p.y)); }
        static Transform Block(Dictionary<long, Transform> into, long key, Transform on) { var b = new GameObject("Block").transform; b.SetParent(on, false); into[key] = b; return b; }
        void Clear(Dictionary<long, Transform> from, long key) { cover.Remove(from[key]); foreach (var f in from[key].GetComponentsInChildren<MeshFilter>()) Destroy(f.sharedMesh); Destroy(from[key].gameObject); from.Remove(key); }
        /// <summary>Puts up the walls and roofs of the next block before it comes out of the haze, and takes down the ones far behind.</summary>
        IEnumerator Raise()
        {
            const double see = Config.SeeTo + TownMesh.Block * 0.75; var clock = new System.Diagnostics.Stopwatch();
            while (true)
            {
                // several small blocks in one frame, as long as they take no time
                if (!clock.IsRunning || clock.ElapsedMilliseconds >= 2) { yield return null; clock.Restart(); } var c = Camera.main; if (!c) { clock.Reset(); continue; } Vector2 p = c.transform.position; long best = 0; double near = see; foreach (var k in blocks.Keys) if (!raised.ContainsKey(k)) { double d = Far(k, p); if (d < near) { near = d; best = k; } }
                foreach (var k in raised.Keys) if (Far(k, p) > see + 120) { cover.Stand(blocks[k], false); Clear(raised, k); break; }
                if (near >= see) { clock.Reset(); continue; } var all = blocks[best]; var set = new SurfaceSet(world); var block = Block(raised, best, walls);
                for (int i = 0; i < all.Count; i += 40) { TownMesh.Raise(world, all.GetRange(i, Math.Min(40, all.Count - i)), set); if (near > 260 && clock.ElapsedMilliseconds >= 2) { yield return null; clock.Restart(); } } // no hurry while it is still in the haze
                foreach (var k in set) if (k.Value.Count > 0) { Put(block, k.Key, k.Value); if (near > 260 && clock.ElapsedMilliseconds >= 2) { yield return null; clock.Restart(); } } cover.Stand(all, true);
            }
        }

        /// <summary>Builds what is close to the camera a little at a time, nearest first, and clears away what is far behind.</summary>
        IEnumerator Furnish()
        {
            var clock = new System.Diagnostics.Stopwatch();
            while (true)
            {
                yield return null; var c = Camera.main; if (!c) continue; var p = c.transform.position; long best = 0; double near = 0;
                bool Next(Dictionary<long, List<Action<SurfaceSet>>> from, Dictionary<long, Transform> done, double size, float reach)
                {
                    double Away(long k) { Models.Middle(k, out var x, out var y, size); return Math.Sqrt((x - p.x) * (x - p.x) + (y + p.y) * (y + p.y)); }
                    near = reach; foreach (var k in from.Keys) if (!done.ContainsKey(k)) { double d = Away(k); if (d < near) { near = d; best = k; } }
                    foreach (var k in done.Keys) if (Away(k) > reach + size * 0.55) { Clear(done, k); break; }
                    return near < reach;
                }
                bool usual = Next(plans, built, TownMesh.Near, detail); if (!usual && !Next(riches, rich, StreetKit.Cell, fine)) continue; // the ordinary things first
                var set = new SurfaceSet(world); clock.Restart(); foreach (var make in (usual ? plans : riches)[best]) { make(set); if (clock.ElapsedMilliseconds > (near < 100 && usual ? 8 : 3)) { yield return null; clock.Restart(); } }
                var block = Block(usual ? built : rich, best, street); foreach (var k in set) if (k.Value.Count > 0) { if (clock.ElapsedMilliseconds >= 2) { yield return null; clock.Restart(); } Put(block, k.Key, k.Value); }
            }
        }

        float tidy; const double Ahead = 220; // so many metres before a landmark is built in full, its file is asked for
        /// <summary>How far a square of modelled houses is. A big building is seen in full from further away.</summary>
        double Away(long k, Vector2 p) { Models.Middle(k, out var x, out var y, HouseKit.Cell); double more = 0; foreach (var h in kits[k]) more = Math.Max(more, h.More); return Math.Max(0.01, Math.Sqrt((x - p.x) * (x - p.x) + (y + p.y) * (y + p.y)) - more); }
        /// <summary>Puts up the light version of a square of modelled houses.</summary>
        void Lay(long k) { var set = new SurfaceSet(world); foreach (var h in kits[k]) HouseKit.Build(world, set, h, false); var block = Block(light, k, street); foreach (var q in set) if (q.Value.Count > 0) Put(block, q.Key, q.Value); }

        /// <summary>The houses modelled in Blender (Sim/Houses.cs): all stand there in their light version, and the squares near the camera change to the full one.</summary>
        IEnumerator Model()
        {
            var clock = new System.Diagnostics.Stopwatch(); var rest = new List<long>(); foreach (var k in kits.Keys) if (!light.ContainsKey(k)) rest.Add(k);
            while (true)
            {
                yield return null; var c = Camera.main; if (!c || kits.Count == 0) continue; Vector2 p = c.transform.position;
                for (clock.Restart(); rest.Count > 0 && clock.ElapsedMilliseconds < 2;) { int next = 0; double least = 1e9; for (int i = 0; i < rest.Count; i++) { double d = Away(rest[i], p); if (d < least) { least = d; next = i; } } long k = rest[next]; rest[next] = rest[rest.Count - 1]; rest.RemoveAt(rest.Count - 1); Lay(k); if (least < Config.SeeTo + HouseKit.Cell) clock.Restart(); } // the nearest first; what could be seen already does not wait
                double reach = level == 0 ? 100 : level == 1 ? 62 : level == 2 ? 48 : 0; long best = 0, want = 0; double near = reach, first = 1e9; foreach (var k in kits.Keys) if (reach > 0 && !whole.ContainsKey(k)) { double d = Away(k, p); if (d > reach + Ahead) continue; if (!landmarks.Ready(kits[k], out bool ask)) { if (ask && d < first) { first = d; want = k; } } else if (d < near) { near = d; best = k; } }
                if (first < 1e9) landmarks.Ask(kits[want]);
                if (Time.unscaledTime > tidy) { tidy = Time.unscaledTime + 5; var keep = new HashSet<string>(); foreach (var q in kits) if (whole.ContainsKey(q.Key) || Away(q.Key, p) < reach + Ahead * 2) foreach (var h in q.Value) if (h.Station) keep.Add(Stations.File(h)); landmarks.Keep(keep); }
                foreach (var k in whole.Keys) if (Away(k, p) > reach + 14) { Clear(whole, k); light[k].gameObject.SetActive(true); break; }
                if (near >= reach) continue; var set = new SurfaceSet(world); clock.Restart(); foreach (var h in kits[best]) { HouseKit.Build(world, set, h, true); if (clock.ElapsedMilliseconds >= 3) { yield return null; clock.Restart(); } }
                var block = Block(whole, best, street); foreach (var q in set) if (q.Value.Count > 0) Put(block, q.Key, q.Value); light[best].gameObject.SetActive(false);
            }
        }

        // ---- keeps the game smooth on slower phones: if it drops frames for a while, it draws less ----
        int level; float slow, watched;
        void Watch(float dt)
        {
            if (dt > 0.25f || level > 2 && Effects.Level == 0) return; bool extras = Effects.Level > Effects.None; watched += dt; if (dt > (extras ? 1f / 40 : 1f / 27)) slow += dt; if (watched < 5) return; bool struggling = slow > watched * 0.5f; watched = slow = 0; if (!struggling) return;
            if (extras) Effects.Set(Effects.Level - 1); else Less(level + 1); // the extras go first, and already below 40 pictures a second: a smooth race matters more
        }
        /// <summary>0 draws everything. Phones start at 1. Each step has nearer shadows, less detail far away and then fewer dots on the screen.</summary>
        void Less(int to)
        {
            level = to; StreetKit.Light = to > 0; float shadows = level == 1 ? 55 : level == 2 ? 30 : 0; detail = level == 1 ? 140 : level == 2 ? 110 : 90; fine = level == 1 ? 62 : level == 2 ? 45 : 0; Web.Sharpness(level == 1 ? 2 : level == 2 ? 1.5f : 1.1f);
            QualitySettings.shadowDistance = shadows; QualitySettings.shadowCascades = 1; QualitySettings.shadows = shadows > 0 ? ShadowQuality.HardOnly : ShadowQuality.Disable; Shader.SetGlobalFloat("_DaraceShadowEnd", Mathf.Max(1, shadows));
        }

        void LateUpdate()
        {
            var c = Camera.main; if (!c || !sky) return; var p = c.transform.position; sky.position = p; cover.Look(p);
            foreach (var s in signs)
            {   // always readable, whichever way you come
                float d = Vector3.Distance(p, s.At); float reach = s.Far ? 300 : 130; bool on = d < reach; if (s.T.gameObject.activeSelf != on) s.T.gameObject.SetActive(on); if (!on) continue;
                s.T.rotation = c.transform.rotation; int order = 600 - (int)(d * 4); s.Back.sortingOrder = order; s.NameDraw.sortingOrder = order + 1; float a = Mathf.Clamp01((reach - d) / 40); if (s.Far) { s.T.localScale = Vector3.one * Mathf.Clamp(d / 42, 1, 5); a *= Mathf.Clamp01((d - 14) / 12); } else a *= Mathf.Clamp01((d - (Art.Painted ? 24 : 7)) / 6); // and none fills the screen when you pass it
                if (s.Over) { float k = Mathf.Min(1, 6 / d); s.T.position = Vector3.Lerp(p, s.At, k); s.T.localScale *= k; } // a landmark's sign is drawn close by at the same size on screen, so no building hides it
                var c0 = s.Back.color; c0.a = a; s.Back.color = c0; s.Name.color = new Color(1, 1, 1, a);
            }
            for (int k = 0; k < 40 && names.Count > 0; k++) { var g = names[nextName++ % names.Count]; bool on = (p - g.transform.position).sqrMagnitude < 120 * 120; if (g.activeSelf != on) g.SetActive(on); } // a few at a time is enough
            // the clouds follow the clock, so everybody in a live race drives through the same shade
            double blown = DateTime.UtcNow.TimeOfDay.TotalSeconds; Shader.SetGlobalVector("_DaraceClouds", new Vector4((float)(blown * Config.Wind.x % Config.CloudWide), (float)(blown * Config.Wind.y % Config.CloudWide), 1 / Config.CloudWide, clouds));
            if (Time.unscaledTime > nextHour) SetHour(); Watch(Time.unscaledDeltaTime); lens.Wanted();
        }
    }
}
