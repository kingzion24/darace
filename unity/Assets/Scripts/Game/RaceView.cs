using System.Collections.Generic;
using Darace.Sim;
using UnityEngine;

namespace Darace
{
    /// <summary>Someone else on the road who cannot touch you: an earlier player's ghost, or a friend racing live.</summary>
    public class Rival
    {
        public string Name; public int Vehicle, Ms; public short[] Track; public int Id; /// <summary>The middle of the map, from where a recorded track counts.</summary>
        public Vector2 Middle;
        public Vector2 Pos, Dir = Vector2.up, From, To, ToDir = Vector2.up, Was; public float Rolled; public float Blend = 1, Left = 1e9f; public double Level; public bool Live, Done, Out;
        public MeshRenderer Body; public TextMesh Label;

        /// <summary>Where a recorded ghost is after t seconds.</summary>
        public void Play(float t, int hz)
        {
            int n = Track.Length / 2; float f = t * hz; int i = Mathf.Clamp((int)f, 0, n - 1), j = Mathf.Min(i + 1, n - 1); Done = t * 1000 >= Ms;
            var a = new Vector2(Track[2 * i], -Track[2 * i + 1]) / 4; var b = new Vector2(Track[2 * j], -Track[2 * j + 1]) / 4; Pos = Middle + Vector2.Lerp(a, b, f - i); if ((b - a).sqrMagnitude > 0.2f) Dir = Vector2.Lerp(Dir, (b - a).normalized, 0.2f);
        }
        public void Hear(float x, float y, float hx, float hy) { From = Pos == Vector2.zero ? new Vector2(x, -y) : Pos; To = new Vector2(x, -y); ToDir = new Vector2(hx, -hy); Blend = 0; }
        public void Glide(float dt, float every) { Blend = Mathf.Min(1.4f, Blend + dt / every); Pos = Vector2.LerpUnclamped(From, To, Blend); if (ToDir.sqrMagnitude > 0.1f) Dir = Vector2.Lerp(Dir, ToDir, dt * 8); }
    }

    /// <summary>Draws one race: the player, traffic, rivals, dust and skid marks, and moves the camera.</summary>
    public class RaceView : MonoBehaviour
    {
        class Puff { public SpriteRenderer R; public float Age, Life; public Vector3 V; public float Grow, Alpha, Spin; public bool Flat, Smoke; }
        Race race; Camera cam; Transform body; MeshFilter shape; MeshRenderer skin; SpriteRenderer shadow; TextMesh slogan; MaterialPropertyBlock tint; Vector2 prev, prevDir, now, dir; float shake, back, tip, duck; Vector4 sway, swayBefore; Vector2 flow; float level, levelBefore, height, grade; GameObject lamps, stopLamps; Transform crew; Vector3 loose, looseV; float shift, shiftWait, rolled, bent; int gear; // loose: how far the driver's body is thrown sideways, forward and up
        MeshFilter line; Crowd crowd; Vector2 camPos, camDir;
        readonly List<MeshFilter> cars = new List<MeshFilter>(); readonly List<SpriteRenderer> shades = new List<SpriteRenderer>(); readonly List<Puff> puffs = new List<Puff>(); readonly Dictionary<int, MeshFilter> police = new Dictionary<int, MeshFilter>(); Mesh watching, stopping; int nextPuff; float dustT, exhaustT;
        class CarLamps { public MeshFilter Glow, Beam, Air; } readonly List<CarLamps> carLamps = new List<CarLamps>(); static readonly Dictionary<string, Mesh> lampMeshes = new Dictionary<string, Mesh>();
        public readonly List<Rival> Rivals = new List<Rival>(); public Vector2 Position => now; public Vector2 Heading => dir; public bool Braking;

        const int Names = 6; readonly List<float> names = new List<float>();
        Cover cover;
        public void Init(Camera c, Cover hides) { cam = c; cover = hides; }
        public void Begin(Race r)
        {
            race = r; if (crowd) crowd.Forget(); foreach (var g in Rivals) Drop(g); Rivals.Clear();
            if (!body) { tint = new MaterialPropertyBlock(); shadow = Art.Stamp(transform, "shadow", -10); shape = Solid(); body = shape.transform; skin = shape.GetComponent<MeshRenderer>(); slogan = TownView.Label(body, "", 0.075f, Config.Sun, -3.16f, 1.16f); }
            if (crew) Destroy(crew.gameObject); crew = null; rolled = bent = 0; if (r.V.Id == "daladala") crew = Art.Solid(body, "Crew", Art.Model("konda"), Art.Surface("model konda")).transform; loose = looseV = Vector3.zero; shift = 0; gear = 0; HideWay();
            Art.Wear(shape, r.V.Id); slogan.text = r.V.Id == "daladala" ? (r.Route.From + " - " + r.Route.To).ToUpper() : ""; slogan.characterSize = Mathf.Min(0.075f, 0.63f / Mathf.Max(1, slogan.text.Length)); back = Config.CameraBack[Kind]; ring = null; tip = 0; Snap(); prev = now; prevDir = dir; swayBefore = sway; levelBefore = level; flow = dir; grade = (float)race.Grade;
            if (lamps) Destroy(lamps); if (stopLamps) Destroy(stopLamps); var fit = Models.Fit(r.V.Id); lamps = Glow(body, LampMesh(r.V.Id + " lights", () => MapMesh.Lights(fit, false)), "glow").gameObject; Glow(lamps.transform, LampMesh(r.V.Id + " air", () => MapMesh.Air(fit)), "shaft"); stopLamps = Glow(body, LampMesh(r.V.Id + " brake", () => MapMesh.Lights(fit, true)), "glow").gameObject; stopLamps.SetActive(false); camPos = now; camDir = dir; shake = 0; foreach (var p in puffs) { p.Age = 99; p.R.enabled = false; }
        }
        int Kind => System.Array.IndexOf(VehicleSpec.All, race.V);
        MeshFilter Solid() => Art.Solid(transform, "Vehicle", null, Art.Surface("paint")).GetComponent<MeshFilter>();
        static Quaternion Facing(Vector2 d) => Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90);
        /// <summary>How high the ground is, in metres above the sea, at a point in Unity's directions.</summary>
        float Ground(Vector2 p) => (float)race.World.Ground(p.x, -p.y);
        /// <summary>How the ground slopes under something facing d: forwards (x) and to its right (y).</summary>
        Vector2 Lay(Vector2 p, Vector2 d, float reach) { var right = new Vector2(d.y, -d.x); return new Vector2(Ground(p + d * reach) - Ground(p - d * reach), Ground(p + right * reach) - Ground(p - right * reach)) / (2 * reach); }
        static Vector3 High(Vector2 p, float height) => new Vector3(p.x, p.y, -height);
        static Mesh LampMesh(string name, System.Func<MeshLists> make) => lampMeshes.TryGetValue(name, out var m) && m ? m : lampMeshes[name] = Art.ToMesh(make());
        static MeshFilter Glow(Transform on, Mesh m, string kind) => Art.Show(on, "Lights", m, Art.Surface(kind), 1).GetComponent<MeshFilter>();
        /// <summary>Head and tail lights, and the patch of light on the road ahead.</summary>
        static CarLamps Lamps(Transform on, string name, double halfL, double halfW, CarLamps old = null)
        {
            var glow = LampMesh(name + " lights", () => MapMesh.Lights(Models.Fit(name), false)); var beam = LampMesh(name + " beam", () => MapMesh.Beam(halfL, halfW)); var air = LampMesh(name + " air", () => MapMesh.Air(Models.Fit(name)));
            if (old == null) return new CarLamps { Glow = Glow(on, glow, "glow"), Beam = Glow(on, beam, "pool"), Air = Glow(on, air, "shaft") }; if (old.Glow.sharedMesh != glow) { old.Glow.sharedMesh = glow; old.Beam.sharedMesh = beam; old.Air.sharedMesh = air; } return old;
        }
        /// <summary>How far each body leans in a hard corner and dips when braking, as slopes: daladala, bodaboda, bajaji. The bodaboda leans over as a whole instead.</summary>
        static readonly float[] LeanBy = { 0.11f, 0, 0.13f }, DipBy = { 0.055f, 0.08f, 0.08f };
        void Snap() { int k = Kind; sway = new Vector4((float)race.Roll * LeanBy[k], (float)race.Pitch * DipBy[k], (float)race.Z, (float)race.Roll); level = (float)race.Level; flow = race.Speed > 4 ? new Vector2((float)race.Vx, (float)-race.Vy).normalized : new Vector2((float)race.Hx, (float)-race.Hy); now = new Vector2((float)race.X, (float)-race.Y); dir = new Vector2((float)race.Hx, (float)-race.Hy); }
        public void AfterStep()
        {
            prev = now; prevDir = dir; swayBefore = sway; levelBefore = level; Snap(); if ((now - prev).sqrMagnitude > 25) { prev = now; camPos = now; levelBefore = level; }
            if (race.Sliding) for (int s = -1; s <= 1; s += 2) { var side = new Vector2(-dir.y, dir.x) * (float)race.V.Radius * 0.75f * s - dir * (float)race.V.Reach; { Fx("skid", now + side, Vector2.zero, 6f, 0, 0.7f, -50, flow); if (race.Tick % 5 == 0) Fx("dust", now + side, Random.insideUnitCircle * 0.8f - dir * 1.5f, 1.1f, 2.4f, 0.28f, 4, Vector2.up, new Color(0.86f, 0.86f, 0.88f)); } }
            foreach (var e in race.Events)
            {
                var p = new Vector2((float)e.X, (float)-e.Y); float w = (float)e.Power;
                if (e.Kind == EventKind.Crash || e.Kind == EventKind.Fall) { shake = Mathf.Max(shake, w); for (int i = 0; i < 9; i++) { var fly = Random.insideUnitCircle * 9; Fx("spark", p, fly, Random.Range(0.2f, 0.45f), -0.6f, 1, 20, new Vector2(Vector2.Dot(fly, new Vector2(dir.y, -dir.x)), 3)); } for (int i = 0; i < 3; i++) Fx("dust", p, Random.insideUnitCircle * 2, 0.9f, 2.2f, 0.4f, 19, Vector2.up, new Color(0.72f, 0.66f, 0.58f)); }
                if (e.Kind == EventKind.Pothole) { shake = Mathf.Max(shake, w * 0.6f); for (int i = 0; i < 3; i++) Fx("dust", p, Random.insideUnitCircle * 3, 0.8f, 2, 0.6f, 5, Vector2.up, new Color(0.66f, 0.54f, 0.41f)); }
                if (e.Kind == EventKind.Bump) { shake = Mathf.Max(shake, w * 0.4f); for (int i = 0; i < 2; i++) Fx("dust", now - dir * (float)race.V.Reach, Random.insideUnitCircle * 2, 0.6f, 1.6f, 0.35f, 5, Vector2.up, new Color(0.66f, 0.54f, 0.41f)); }
            }
        }

        void Fx(string sprite, Vector2 p, Vector2 v, float life, float grow, float alpha, int order, Vector2 face, Color? tint = null)
        {
            if (puffs.Count < 220) puffs.Add(new Puff { R = Art.Stamp(transform, sprite, order) });
            var q = puffs[nextPuff++ % puffs.Count]; q.R.enabled = true; q.R.sprite = Art.Get(sprite); q.R.sortingOrder = order; var c = tint ?? Color.white; float lit = sprite == "dust" ? 1 - 0.8f * TownView.Dark : 1; q.R.color = new Color(c.r * lit, c.g * lit, c.b * lit); q.Age = 0; q.Life = life; q.V = v; q.Grow = grow; q.Alpha = alpha;
            q.Flat = sprite == "skid"; q.Smoke = sprite == "dust"; q.Spin = sprite == "dust" ? Random.value * 360 : Mathf.Atan2(face.y, face.x) * Mathf.Rad2Deg - 90; q.R.transform.localPosition = High(p, Ground(p) + level + (q.Flat ? 0 : 0.3f)); if (!q.Flat) q.V.z = -v.magnitude * 0.35f; q.R.transform.localScale = Vector3.one * (sprite == "dust" ? 0.35f : 1); q.R.transform.localRotation = q.Flat ? Art.Slope(dir, grade, 0) * Quaternion.Euler(0, 0, q.Spin) : cam.transform.rotation;
        }

        /// <summary>a is how far we are between the last two physics ticks (0..1).</summary>
        /// <param name="tour">Before the start the camera circles the vehicle: 0 at the beginning, 1 when it is back behind it.</param>
        public void Draw(float a, float dt, bool cinematic, float tour = 1)
        {
            if (race == null) return;
            Vector2 p = Vector2.Lerp(prev, now, a), d = Vector2.Lerp(prevDir, dir, a).normalized; float speed = (float)race.Speed; var s4 = Vector4.Lerp(swayBefore, sway, a);
            // the body moves on its springs over the wheels; the bodaboda leans into the turn as a whole, and a bajaji thrown about lifts a wheel
            height = Ground(p) + Mathf.Lerp(levelBefore, level, a); grade = Mathf.Lerp(grade, (float)race.Grade, 1 - Mathf.Exp(-dt * 12)); var lay = Art.Slope(d, grade, Lay(p, d, 1.5f).y);
            var rot = lay * Facing(d); tip = Mathf.MoveTowards(tip, race.Down > 0 && race.Down < 0.4 ? 0 : (float)race.Tip * 84, dt * (race.Down > 0 ? 260 : 150)); float lean = race.V.Id == "boda" ? -s4.w * 30 * Mathf.Clamp01(speed / 8) : tip;
            body.localPosition = High(p, height + Mathf.Abs(Mathf.Sin(tip * Mathf.Deg2Rad)) * (float)race.V.Radius); body.localRotation = rot * Quaternion.Euler(0, lean, 0);
            tint.Clear(); Jiggle(s4, speed, dt); tint.SetVector("_Sway", new Vector4(s4.x, s4.y, s4.z)); if (race.V.Id != "daladala") tint.SetVector("_Rider", new Vector4(loose.x, loose.y, loose.z, Mathf.Sin(shift * Mathf.PI))); Steer(speed, dt); tint.SetVector("_Wheels", new Vector4(rolled, bent, 1)); skin.SetPropertyBlock(tint); tint.Clear();
            var words = slogan.transform; float high = 1.16f - 0.45f; words.localPosition = new Vector3(-s4.x * high, -3.16f - s4.y * high, -(1.16f + s4.z - 3.16f * s4.y)); words.localRotation = Quaternion.AngleAxis(-Mathf.Atan(s4.x) * Mathf.Rad2Deg, Vector3.up) * Quaternion.LookRotation(Vector3.up, Art.Up);
            float dark = TownView.Dark; if (lamps.activeSelf != dark > 0.01f) lamps.SetActive(dark > 0.01f); bool stopping = Braking || race.Held > 0; if (stopLamps.activeSelf != stopping) stopLamps.SetActive(stopping);
            Shader.SetGlobalVector("_DaraceYou", new Vector4(p.x, p.y, -0.9f - height, (float)race.V.Half + 0.4f));
            Shader.SetGlobalVector("_DaraceBeam", new Vector4(p.x + d.x * (float)race.V.Half, p.y + d.y * (float)race.V.Half, -0.9f - height, dark * 2.4f)); Shader.SetGlobalVector("_DaraceBeamDir", new Vector3(d.x, d.y, 0.05f - grade).normalized);
            Shade(shadow, High(p, height), rot, (float)race.V.Half, (float)race.V.Radius);

            int n = 0;
            foreach (var c in race.Active)
            {
                if (c.Far > 20 * 20 && cover.Hides(new Vector2((float)c.X, (float)-c.Y), (float)TrafficKind.All[c.Kind].HalfL + (dark > 0.01f ? 14 : 4), (float)(race.World.Ground(c.X, c.Y) + c.Level) + 4)) continue; // round the corner; the room is for its shadow, and at night for its lights
                if (n == cars.Count) { cars.Add(Solid()); shades.Add(Art.Stamp(transform, "shadow", -10)); }
                var k = TrafficKind.All[c.Kind]; var r = cars[n]; var s = shades[n]; if (!r.gameObject.activeSelf) r.gameObject.SetActive(true); s.enabled = true; float late = (float)(c.Now + c.Push) * (1 - a) / Race.Hz;
                var q = new Vector2((float)(c.X - c.Hx * late), (float)-(c.Y - c.Hy * late)); string look = k.Look(c.Id); bool light = c.Far > (r.sharedMesh == Art.Model(look) ? 62 * 62 : 55 * 55); Art.Wear(r, light ? look + "_far" : look); var ahead = new Vector2((float)c.Hx, (float)-c.Hy); var lie = Lay(q, ahead, 2); if (c.Level > 0) { var road = race.World.Strips[c.Strip]; lie.x += (float)(road.LiftAt(c.S + 2 * c.Dir) - road.LiftAt(c.S - 2 * c.Dir)) / 4; } var place = High(q, Ground(q) + (float)c.Level); r.transform.localPosition = place; bool boda = k.Sprite == "traffic_boda"; float roll = Mathf.Clamp((float)c.Lean, -5, 5); r.transform.localRotation = Art.Slope(ahead, lie.x, lie.y) * Art.Facing(c.Hx, c.Hy) * Quaternion.Euler(0, boda ? roll * -5 : 0, 0);
                tint.Clear(); tint.SetVector("_Sway", new Vector4(boda ? 0 : roll * 0.0157f, Mathf.Clamp((float)c.Dip * 0.007f, -0.07f, 0.035f), 0)); if (!light) tint.SetVector("_Wheels", new Vector4((float)c.Rolled - late, Mathf.Clamp(Mathf.Atan((float)(c.Bent * k.HalfL) * 1.25f), -0.7f, 0.7f), 1)); r.GetComponent<MeshRenderer>().SetPropertyBlock(tint); tint.Clear(); // the body leans out of a corner and dips when braking, over wheels that stay on the road; a boda leans into it
                if (dark > 0.01f) { if (carLamps.Count <= n) carLamps.Add(null); carLamps[n] = Lamps(r.transform, look, k.HalfL, k.HalfW, carLamps[n]); bool close = Effects.Level > Effects.None && c.Far < 60 * 60; var shaft = carLamps[n].Air.gameObject; if (shaft.activeSelf != close) shaft.SetActive(close); }
                Shade(s, place, r.transform.localRotation, (float)k.HalfL, (float)k.HalfW); n++;
            }
            for (int i = n; i < cars.Count; i++) { cars[i].gameObject.SetActive(false); shades[i].enabled = false; }

            if (!crowd) crowd = new GameObject("Crowd").AddComponent<Crowd>(); crowd.Draw(race, cam, p, dt); Watchers(p, dt);
            var eye = (Vector2)cam.transform.position; var sight = p - eye; float reach = sight.magnitude; if (reach > 0.1f) sight /= reach; else sight = d;
            names.Clear(); foreach (var g in Rivals) if (!g.Live && !g.Done) names.Add((g.Pos - p).sqrMagnitude); names.Sort(); float named = names.Count > Names ? names[Names - 1] : 1e9f; // only the nearest ghosts carry a name
            foreach (var g in Rivals)
            {
                bool seen = (g.Pos - p).sqrMagnitude < 150 * 150; if (g.Body) { g.Body.enabled = seen; g.Label.gameObject.SetActive(seen); } if (!seen) continue;
                if (!g.Body)
                {
                    string v = VehicleSpec.All[Mathf.Clamp(g.Vehicle, 0, 2)].Id; g.Body = Art.Show(transform, "Rival", Art.Model(v), Art.Ghost(v), 7); g.Label = Art.Words(transform, g.Name, 0.12f, Color.white, 700, TextAnchor.LowerCenter);
                }
                float near = Mathf.Clamp01((Vector2.Distance(g.Pos, p) - 1.5f) / 5), alpha = g.Done || g.Out ? 0 : g.Live ? 0.5f + 0.5f * near : 0.55f * near; // fade when right on top of you
                var from = g.Pos - eye; float along = from.x * sight.x + from.y * sight.y, aside = Mathf.Abs(from.x * sight.y - from.y * sight.x), open = along > reach + 3 ? 1 : Mathf.Clamp01((aside - 1.5f) / 2); alpha *= g.Live ? 0.3f + 0.7f * open : open; // and when it stands between the camera and you
                bool tag = alpha > 0.05f && (g.Live || (g.Pos - p).sqrMagnitude <= named);
                tint.SetColor("_Tint", g.Live ? new Color(1, 1, 1, alpha) : new Color(0.75f, 0.9f, 1, alpha)); float gone = (g.Pos - g.Was).magnitude; g.Was = g.Pos; if (gone < 5) g.Rolled += gone; tint.SetVector("_Wheels", new Vector4(g.Rolled, 0, 1)); g.Body.SetPropertyBlock(tint); g.Body.enabled = alpha > 0; g.Label.color = new Color(1, 1, 1, tag ? Mathf.Min(1, alpha * 1.6f) : 0);
                race.World.Under(g.Pos.x, -g.Pos.y, ref g.Level, out _); float up = Ground(g.Pos) + (float)g.Level; var gd = g.Dir.normalized; var gl = Lay(g.Pos, gd, 2); g.Body.transform.localPosition = High(g.Pos, up); g.Body.transform.localRotation = Art.Slope(gd, gl.x, gl.y) * Facing(g.Dir); g.Label.transform.position = High(g.Pos, up + (g.Vehicle == 0 ? 3.1f : 2.2f)); g.Label.transform.rotation = cam.transform.rotation;
            }

            dustT += dt * speed; if (race.Dusty && speed > 6 && dustT > 2.5f) { dustT = 0; Fx("dust", p - d * (float)race.V.Reach, Random.insideUnitCircle - d, 1.2f, 2.4f, 0.4f, 3, Vector2.up, new Color(0.8f, 0.64f, 0.45f)); } // sand at the edge of the road
            // exhaust, when pulling away
            if (speed > 0.5f && speed < 9) { exhaustT += dt; if (exhaustT > 0.09f) { exhaustT = 0; float side = race.V.Id == "daladala" ? 0.62f : 0.25f; Fx("dust", p - d * ((float)race.V.Half + 0.1f) + new Vector2(d.y, -d.x) * side, -d * 0.8f + Random.insideUnitCircle * 0.2f, 0.8f, 1.6f, 0.2f, 3, Vector2.up, new Color(0.3f, 0.3f, 0.31f)); } }
            if (race.Boost > 0 && dustT > 2) { dustT = 0; Fx("dust", p - d * (float)race.V.Half, -d * 4, 0.4f, 1, 0.8f, 3, Vector2.up, Config.Sun); }
            foreach (var q in puffs)
            {
                if (!q.R.enabled) continue; q.Age += dt; if (q.Age >= q.Life) { q.R.enabled = false; continue; }
                float k = q.Age / q.Life; q.R.transform.localPosition += q.V * dt; q.R.transform.localScale = Vector3.one * (q.Smoke ? 0.35f + q.Grow * 0.5f * Mathf.Sqrt(k) : 1 + q.Grow * k); if (!q.Flat) q.R.transform.localRotation = cam.transform.rotation * Quaternion.Euler(0, 0, q.Spin); var c = q.R.color; c.a = q.Alpha * (1 - k); q.R.color = c;
            }
            MoveCamera(p, d, speed, dt, cinematic); if (tour < 1) Circle(p, d, tour); else ring = null;
        }
        /// <summary>The wheels roll with the road, and the front ones, the bars and the hands on them turn as far as the driver steers: far when slow, little when fast, and against a slide.</summary>
        void Steer(float speed, float dt)
        {
            rolled += speed * dt; float slip = speed > 4 ? Mathf.Atan2((float)(race.Vy * race.Hx - race.Vx * race.Hy), speed) : 0, most = Mathf.Lerp(0.55f, 0.1f, Mathf.Abs(speed) / 22); // both to the right
            bent = Mathf.Lerp(bent, Mathf.Clamp((float)race.Steer * most + (race.Sliding ? slip : 0), -0.6f, 0.6f), 1 - Mathf.Exp(-dt * 14));
        }
        /// <summary>The driver is not bolted on: his body follows the ride late and wobbles, potholes lift him off the seat, and the boda rider's left foot kicks each gear in.</summary>
        void Jiggle(Vector4 s, float speed, float dt)
        {
            dt = Mathf.Min(dt, 0.04f); var want = new Vector3(-s.w * 0.16f, -(float)race.Pitch * 0.2f, -s.z * 0.9f); looseV += ((want - loose) * 130 - looseV * 6.5f) * dt; loose += looseV * dt; loose = new Vector3(Mathf.Clamp(loose.x, -0.4f, 0.4f), Mathf.Clamp(loose.y, -0.3f, 0.4f), Mathf.Clamp(loose.z, -0.05f, 0.22f));
            int g = race.Gear; shiftWait -= dt; shift = Mathf.Max(0, shift - dt * 3.2f); if (g != gear && shiftWait <= 0) { gear = g; shift = 1; shiftWait = 0.45f; looseV += new Vector3(0, 0.9f, 0.25f); }
            if (crew) { crew.localPosition = new Vector3(-1.16f - s.x * 0.6f, 1.02f, -0.42f - s.z); crew.localRotation = Quaternion.Euler(-loose.y * 25, 0, 0) * Quaternion.Euler(0, 5 + loose.x * 30, 14); } // he stands on the step of the open door and holds on with his right hand
        }

        // ---- the way: a line on the corner map. The turn panel is in Hud.Lead ----
        public void HideWay() { if (line) line.gameObject.SetActive(false); }
        public void ShowWay(Guide g)
        {
            if (!line) line = Art.Show(transform, "Way on the corner map", new Mesh(), Art.Flat(""), 5, TownView.MapLayer).GetComponent<MeshFilter>(); var l = new MeshLists();
            for (int i = 1; i < g.X.Count; i++)
            {
                double dx = g.X[i] - g.X[i - 1], dy = g.Y[i] - g.Y[i - 1], d = System.Math.Sqrt(dx * dx + dy * dy); if (d < 0.01) continue; dx /= d; dy /= d; l.Rect((g.X[i] + g.X[i - 1]) / 2, (g.Y[i] + g.Y[i - 1]) / 2, dx, dy, d / 2 + 2, 4.5, 1, 0xFFC52EFF);
            }
            Destroy(line.sharedMesh); line.sharedMesh = Art.ToMesh(l); line.gameObject.SetActive(l.Count > 0);
        }

        /// <summary>Another town: its policemen stand somewhere else.</summary>
        public void Forget() { foreach (var o in police.Values) if (o) Destroy(o.gameObject); police.Clear(); }
        /// <summary>The traffic police close by. They look up and down the road; whoever caught you turns to you with a hand up.</summary>
        void Watchers(Vector2 p, float dt)
        {
            for (int i = 0; i < race.World.Police.Length; i++)
            {
                var z = race.World.Police[i]; var at = new Vector2((float)z.Px, (float)-z.Py); bool near = (at - p).sqrMagnitude < 160 * 160; police.TryGetValue(i, out var o); if (o && o.gameObject.activeSelf != near) o.gameObject.SetActive(near); if (!near) continue;
                if (!o) { if (!watching) { watching = Art.ToMesh(Passers.Officer(false)); stopping = Art.ToMesh(Passers.Officer(true)); } police[i] = o = Art.Solid(transform, "Traffic police", watching, Art.Surface("folk")).GetComponent<MeshFilter>(); o.transform.localPosition = High(at, Ground(at)); }
                bool stop = race.Cop == i; var pose = stop ? stopping : watching; if (o.sharedMesh != pose) o.sharedMesh = pose; race.Look(i, out var lx, out var ly); var to = stop ? p - at : new Vector2((float)lx, (float)-ly);
                o.transform.localRotation = Quaternion.Slerp(o.transform.localRotation, Facing(to), 1 - Mathf.Exp(-dt * 10));
            }
        }
        static void Shade(SpriteRenderer s, Vector3 p, Quaternion r, float hl, float hw) { s.transform.localPosition = p; s.transform.localRotation = r; s.transform.localScale = new Vector3(hw * 1.35f, hl * 1.3f, 1); s.color = new Color(1, 1, 1, 0.8f); }

        /// <summary>The camera rides low behind the vehicle and swings round after it.</summary>
        void MoveCamera(Vector2 p, Vector2 d, float speed, float dt, bool cinematic)
        {
            camPos = Vector2.Lerp(camPos, p, 1 - Mathf.Exp(-dt * 18)); if (race.Drifting) d = Vector2.Lerp(d, flow, 0.55f).normalized; // look where it is going, so you see it slide
            camDir = Vector2.Lerp(camDir, d, 1 - Mathf.Exp(-dt * (cinematic ? 1.5f : 5f))); camDir = camDir.sqrMagnitude < 0.01f ? d : camDir.normalized;
            float want = Config.CameraBack[Kind], up = Config.CameraUp[Kind]; if (cinematic) { want *= 1.3f; up *= 1.5f; }
            float free = 0; while (free < want && !Inside(camPos - camDir * (free + 1), up - Mathf.Max(0, duck))) free += 0.5f; free = Mathf.Min(free, want); // come closer rather than go through a wall
            back = free < back ? Mathf.Lerp(back, free, 1 - Mathf.Exp(-dt * 20)) : Mathf.Lerp(back, free, 1 - Mathf.Exp(-dt * 3)); if (back > free + 1) back = free + 1; // never behind the wall, not even for a moment
            float close = Mathf.Clamp01(1.2f - back / 4); up += close * 2.6f; // with a wall right behind, it looks down on you from above
            shake = Mathf.Max(0, shake - dt * 2.4f); var jog = Random.insideUnitSphere * shake * shake * 0.5f; var at = camPos - camDir * back; float far = Mathf.Lerp(9, 2.8f, close); var see = camPos + camDir * far;
            // the camera takes only half of the slope, so that you see the road rise or fall away in front of you
            float under = Mathf.Max(height - grade * back * 0.5f, Ground(at) - up + 1.2f); float over = 0; for (float t = -3; t <= back; t += 1.5f) { var q = camPos - camDir * t; over = Mathf.Max(over, under + up - (Ground(q) + (float)race.World.RoofAt(q.x, -q.y, race.Level) - 0.5f)); }
            duck = Mathf.Lerp(duck, over, 1 - Mathf.Exp(-dt * (over > duck ? 14 : 4))); var pos = High(at, under + up - duck) + jog; // stoop under a flyover instead of going through it
            var look = High(see, height + grade * far * 0.5f + 1.6f - close * 0.8f) - pos; if (close < 1) { var ahead = new Vector3(camDir.x, camDir.y, 0) * Mathf.Cos(Config.CameraDown * Mathf.Deg2Rad) - new Vector3(0, 0, -1) * (Mathf.Sin(Config.CameraDown * Mathf.Deg2Rad) - grade * 0.5f); look = Vector3.Lerp(ahead, look.normalized, close); }
            cam.transform.position = pos; cam.transform.rotation = Quaternion.LookRotation(look, Art.Up);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Clamp(2 * Mathf.Atan(0.36f / cam.aspect) * Mathf.Rad2Deg, 52, Config.CameraWide) + speed / 40 * 9 + (race.Boost > 0 ? 5 : 0), 1 - Mathf.Exp(-dt * 4));
        }
        // ---- the look round before the start ----
        const int Steps = 72; float[] ring; // how far out the camera can go in each direction before a building is in the way
        static float RingHeight(float far) => 5.8f + far * 0.2f;
        void Circle(Vector2 p, Vector2 d, float t)
        {
            if (ring == null) ring = Clear(p, d); float turn = Mathf.SmoothStep(0, 1, t) * Steps, part = turn - Mathf.Floor(turn); int i = (int)turn % Steps; float far = Mathf.Lerp(ring[i], ring[(i + 1) % Steps], part);
            var way = Way(d, turn); var at = p + way * far; var pos = High(at, Mathf.Max(height, Ground(at)) + RingHeight(far)); var turned = Quaternion.LookRotation(High(p, height + 1.6f + far * 0.115f) - pos, Art.Up);
            float home = Mathf.SmoothStep(0, 1, (t - 0.85f) / 0.15f); var c = cam.transform; c.position = Vector3.Lerp(pos, c.position, home); c.rotation = Quaternion.Slerp(turned, c.rotation, home);
        }
        /// <summary>Directions round the vehicle, from right behind it.</summary>
        static Vector2 Way(Vector2 d, float step) { float a = step * 2 * Mathf.PI / Steps, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(-d.x * c + d.y * s, -d.y * c - d.x * s); }
        float[] Clear(Vector2 p, Vector2 d)
        {
            var near = new List<int>(); for (int i = 0; i < race.World.Buildings.Length; i++) { var b = race.World.Buildings[i]; if (System.Math.Abs(b.X - p.x) < 70 && System.Math.Abs(b.Y + p.y) < 70) near.Add(i); } // all rows, also the ones you cannot bump into
            var round = new List<Vector3>(); void Round(double x, double y, float r) { var q = new Vector3((float)x, (float)-y, r); if (((Vector2)q - p).sqrMagnitude < 70 * 70) round.Add(q); } // tree crowns and landmarks, with their size
            var t = race.World.Data.trees; for (int i = 0; i + 3 < t.Length; i += 4) if (t[i + 3] < 2) Round(t[i] / 10.0, t[i + 1] / 10.0, t[i + 2] / 10f + 0.8f); foreach (var q in race.World.Data.landmarks) Round(q.x / 10.0, q.y / 10.0, q.n == "landmark_askari" || q.n == "landmark_clocktower" || q.n == "landmark_uhuru" ? 4 : q.n == "landmark_stadium" ? 60 : 13);
            bool Blocked(Vector2 q, float height) => near.Exists(b => Covers(b, q, height)) || round.Exists(c => ((Vector2)c - q).sqrMagnitude < c.z * c.z);
            var free = new float[Steps]; for (int i = 0; i < Steps; i++) { var way = Way(d, i); float far = 5; while (far < 26 && !Blocked(p + way * (far + 2), RingHeight(far))) far += 0.5f; free[i] = far; }
            var low = new float[Steps]; for (int i = 0; i < Steps; i++) { low[i] = 99; for (int k = -3; k <= 3; k++) low[i] = Mathf.Min(low[i], free[(i + k + Steps) % Steps]); }
            var even = new float[Steps]; for (int i = 0; i < Steps; i++) for (int k = -3; k <= 3; k++) even[i] += low[(i + k + Steps) % Steps] / 7; return even; // an even path that never goes further out than it can
        }
        /// <summary>Does this building stand over the point q and reach up to about this height? A house of the painted streets counts as high as it is drawn.</summary>
        bool Covers(int i, Vector2 q, float height, float less = 1) { var b = race.World.Buildings[i]; double x = q.x - b.X, y = -q.y - b.Y; return System.Math.Abs(x * b.Ux + y * b.Uy) < b.W + 0.6 && System.Math.Abs(-x * b.Uy + y * b.Ux) < b.D + 0.6 && Painted.Height(race.World, b, i + 1) > height - less; }
        bool Inside(Vector2 q, float height)
        {
            var near = race.World.BuildingsNear(q.x, -q.y); if (near == null) return false;
            foreach (int i in near) if (Covers(i, q, height, 0.5f)) return true;
            return false;
        }
        void Drop(Rival g) { if (g.Body) Destroy(g.Body.gameObject); if (g.Label) Destroy(g.Label.gameObject); }
        public void Remove(Rival g) { Drop(g); Rivals.Remove(g); }
    }
}
