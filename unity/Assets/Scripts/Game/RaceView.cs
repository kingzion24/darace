using System.Collections.Generic;
using Darace.Sim;
using UnityEngine;

namespace Darace
{
    /// <summary>Someone else on the road who cannot touch you: an earlier player's ghost, or a friend racing live.</summary>
    public class Rival
    {
        public string Name; public int Vehicle, Ms; public short[] Track; public int Id;
        public Vector2 Pos, Dir = Vector2.up, From, To, ToDir = Vector2.up; public float Blend = 1, Left = 1e9f; public bool Live, Done, Out;
        public MeshRenderer Body; public TextMesh Label;

        /// <summary>Where a recorded ghost is after t seconds.</summary>
        public void Play(float t, int hz)
        {
            int n = Track.Length / 2; float f = t * hz; int i = Mathf.Clamp((int)f, 0, n - 1), j = Mathf.Min(i + 1, n - 1); Done = t * 1000 >= Ms;
            var a = new Vector2(Track[2 * i], -Track[2 * i + 1]) / 4; var b = new Vector2(Track[2 * j], -Track[2 * j + 1]) / 4; Pos = Vector2.Lerp(a, b, f - i); if ((b - a).sqrMagnitude > 0.2f) Dir = Vector2.Lerp(Dir, (b - a).normalized, 0.2f);
        }
        public void Hear(float x, float y, float hx, float hy) { From = Pos == Vector2.zero ? new Vector2(x, -y) : Pos; To = new Vector2(x, -y); ToDir = new Vector2(hx, -hy); Blend = 0; }
        public void Glide(float dt, float every) { Blend = Mathf.Min(1.4f, Blend + dt / every); Pos = Vector2.LerpUnclamped(From, To, Blend); if (ToDir.sqrMagnitude > 0.1f) Dir = Vector2.Lerp(Dir, ToDir, dt * 8); }
    }

    /// <summary>Draws one race: the player, traffic, rivals, dust and skid marks, and moves the camera.</summary>
    public class RaceView : MonoBehaviour
    {
        class Puff { public SpriteRenderer R; public float Age, Life; public Vector3 V; public float Grow, Alpha, Spin; public bool Flat, Smoke; }
        Race race; Camera cam; Transform body; MeshFilter shape; MeshRenderer skin; SpriteRenderer shadow; TextMesh slogan; MaterialPropertyBlock tint; Vector2 prev, prevDir, now, dir; float shake, back, tip; Vector4 sway, swayBefore; Vector2 flow; GameObject lamps, stopLamps; Transform crew; Vector3 loose, looseV; float shift, shiftWait; int gear; // loose: how far the driver's body is thrown sideways, forward and up
        MeshFilter line; Vector2 camPos, camDir;
        readonly List<MeshFilter> cars = new List<MeshFilter>(); readonly List<SpriteRenderer> shades = new List<SpriteRenderer>(); readonly List<Puff> puffs = new List<Puff>(); readonly Dictionary<int, MeshFilter> police = new Dictionary<int, MeshFilter>(); Mesh watching, stopping; int nextPuff; float dustT, exhaustT;
        class CarLamps { public MeshFilter Glow, Beam; } readonly List<CarLamps> carLamps = new List<CarLamps>(); static readonly Dictionary<string, Mesh> lampMeshes = new Dictionary<string, Mesh>();
        public readonly List<Rival> Rivals = new List<Rival>(); public Vector2 Position => now; public Vector2 Heading => dir; public bool Braking;

        // the bodaboda rider after a hard crash: he flies on at the speed they had, slides, gets up and walks back
        MeshFilter rider; bool thrown; Vector2 carried, flyV, landed, face; Vector3 fly; float rise, airborne, scrape; bool walking; static readonly Vector3 Hip = new Vector3(0, -0.15f, -1.1f);

        public void Init(Camera c) { cam = c; }
        public void Begin(Race r)
        {
            race = r; foreach (var g in Rivals) Drop(g); Rivals.Clear();
            if (!body) { tint = new MaterialPropertyBlock(); shadow = Art.Stamp(transform, "shadow", -10); shape = Solid(); body = shape.transform; skin = shape.GetComponent<MeshRenderer>(); slogan = TownView.Label(body, "", 0.075f, Config.Sun, -3.13f, 1.21f); }
            if (crew) Destroy(crew.gameObject); crew = null; if (r.V.Id != "boda") { crew = Art.Solid(body, "Crew", LampMesh(r.V.Id + " crew", () => Models.Crew(r.V.Id)), Art.Surface("paint")).transform; } loose = looseV = Vector3.zero; shift = 0; gear = 0; HideWay();
            Art.Wear(shape, r.V.Id); slogan.text = r.V.Id == "daladala" ? (r.Route.From + " - " + r.Route.To).ToUpper() : ""; slogan.characterSize = Mathf.Min(0.075f, 0.63f / Mathf.Max(1, slogan.text.Length)); back = Config.CameraBack[Kind]; ring = null; tip = 0; Snap(); prev = now; prevDir = dir; swayBefore = sway; flow = dir;
            Mount(); carried = Vector2.zero; if (lamps) Destroy(lamps); if (stopLamps) Destroy(stopLamps); double hl = r.V.Half, hw = r.V.Radius; bool one = r.V.Id == "boda"; lamps = Glow(body, LampMesh(r.V.Id + " lights", () => MapMesh.Lights(hl, hw, one, false)), "glow").gameObject; stopLamps = Glow(body, LampMesh(r.V.Id + " brake", () => MapMesh.Lights(hl, hw, one, true)), "glow").gameObject; stopLamps.SetActive(false); camPos = now; camDir = dir; shake = 0; foreach (var p in puffs) { p.Age = 99; p.R.enabled = false; }
        }
        int Kind => System.Array.IndexOf(VehicleSpec.All, race.V);
        MeshFilter Solid() => Art.Solid(transform, "Vehicle", null, Art.Surface("paint")).GetComponent<MeshFilter>();
        static Quaternion Facing(Vector2 d) => Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg - 90);
        static Mesh LampMesh(string name, System.Func<MeshLists> make) => lampMeshes.TryGetValue(name, out var m) && m ? m : lampMeshes[name] = Art.ToMesh(make());
        static MeshFilter Glow(Transform on, Mesh m, string kind) => Art.Show(on, "Lights", m, Art.Surface(kind), 1).GetComponent<MeshFilter>();
        /// <summary>Head and tail lights, and the patch of light on the road ahead.</summary>
        static CarLamps Lamps(Transform on, string name, double halfL, double halfW, bool one, CarLamps old = null)
        {
            var glow = LampMesh(name + " lights", () => MapMesh.Lights(halfL, halfW, one, false)); var beam = LampMesh(name + " beam", () => MapMesh.Beam(halfL, one ? 0.5 : halfW));
            if (old == null) return new CarLamps { Glow = Glow(on, glow, "glow"), Beam = Glow(on, beam, "pool") }; if (old.Glow.sharedMesh != glow) { old.Glow.sharedMesh = glow; old.Beam.sharedMesh = beam; } return old;
        }
        /// <summary>How far each body leans in a hard corner and dips when braking, as slopes: daladala, bodaboda, bajaji. The bodaboda leans over as a whole instead.</summary>
        static readonly float[] LeanBy = { 0.11f, 0, 0.13f }, DipBy = { 0.055f, 0.08f, 0.08f };
        void Snap() { int k = Kind; sway = new Vector4((float)race.Roll * LeanBy[k], (float)race.Pitch * DipBy[k], (float)race.Z, (float)race.Roll); flow = race.Speed > 4 ? new Vector2((float)race.Vx, (float)-race.Vy).normalized : new Vector2((float)race.Hx, (float)-race.Hy); now = new Vector2((float)race.X, (float)-race.Y); dir = new Vector2((float)race.Hx, (float)-race.Hy); }
        public void AfterStep()
        {
            var was = carried; carried = new Vector2((float)race.Vx, (float)-race.Vy); prev = now; prevDir = dir; swayBefore = sway; Snap(); if ((now - prev).sqrMagnitude > 25) { prev = now; camPos = now; }
            if (race.Sliding) for (int s = -1; s <= 1; s += 2) { var side = new Vector2(-dir.y, dir.x) * (float)race.V.Radius * 0.75f * s - dir * (float)race.V.Reach; { Fx("skid", now + side, Vector2.zero, 6f, 0, 0.7f, -50, flow); if (race.Tick % 5 == 0) Fx("dust", now + side, Random.insideUnitCircle * 0.8f - dir * 1.5f, 1.1f, 2.4f, 0.28f, 4, Vector2.up, new Color(0.86f, 0.86f, 0.88f)); } }
            foreach (var e in race.Events)
            {
                var p = new Vector2((float)e.X, (float)-e.Y); float w = (float)e.Power;
                if (e.Kind == EventKind.Crash || e.Kind == EventKind.Fall) { shake = Mathf.Max(shake, w); for (int i = 0; i < 9; i++) { var fly = Random.insideUnitCircle * 9; Fx("spark", p, fly, Random.Range(0.2f, 0.45f), -0.6f, 1, 20, new Vector2(Vector2.Dot(fly, new Vector2(dir.y, -dir.x)), 3)); } for (int i = 0; i < 3; i++) Fx("dust", p, Random.insideUnitCircle * 2, 0.9f, 2.2f, 0.4f, 19, Vector2.up, new Color(0.72f, 0.66f, 0.58f)); }
                if (e.Kind == EventKind.Fall && race.V.Falls) Throw(was);
                if (e.Kind == EventKind.Pothole) { shake = Mathf.Max(shake, w * 0.6f); for (int i = 0; i < 3; i++) Fx("dust", p, Random.insideUnitCircle * 3, 0.8f, 2, 0.6f, 5, Vector2.up, new Color(0.66f, 0.54f, 0.41f)); }
                if (e.Kind == EventKind.Bump) { shake = Mathf.Max(shake, w * 0.4f); for (int i = 0; i < 2; i++) Fx("dust", now - dir * (float)race.V.Reach, Random.insideUnitCircle * 2, 0.6f, 1.6f, 0.35f, 5, Vector2.up, new Color(0.66f, 0.54f, 0.41f)); }
            }
        }

        void Fx(string sprite, Vector2 p, Vector2 v, float life, float grow, float alpha, int order, Vector2 face, Color? tint = null)
        {
            if (puffs.Count < 220) puffs.Add(new Puff { R = Art.Stamp(transform, sprite, order) });
            var q = puffs[nextPuff++ % puffs.Count]; q.R.enabled = true; q.R.sprite = Art.Get(sprite); q.R.sortingOrder = order; var c = tint ?? Color.white; float lit = sprite == "dust" ? 1 - 0.8f * TownView.Dark : 1; q.R.color = new Color(c.r * lit, c.g * lit, c.b * lit); q.Age = 0; q.Life = life; q.V = v; q.Grow = grow; q.Alpha = alpha;
            q.Flat = sprite == "skid"; q.Smoke = sprite == "dust"; q.Spin = sprite == "dust" ? Random.value * 360 : Mathf.Atan2(face.y, face.x) * Mathf.Rad2Deg - 90; q.R.transform.localPosition = new Vector3(p.x, p.y, q.Flat ? 0 : -0.3f); if (!q.Flat) q.V.z = -v.magnitude * 0.35f; q.R.transform.localScale = Vector3.one * (sprite == "dust" ? 0.35f : 1); q.R.transform.localRotation = q.Flat ? Quaternion.Euler(0, 0, q.Spin) : cam.transform.rotation;
        }

        /// <summary>a is how far we are between the last two physics ticks (0..1).</summary>
        /// <param name="tour">Before the start the camera circles the vehicle: 0 at the beginning, 1 when it is back behind it.</param>
        public void Draw(float a, float dt, bool cinematic, float tour = 1)
        {
            if (race == null) return;
            Vector2 p = Vector2.Lerp(prev, now, a), d = Vector2.Lerp(prevDir, dir, a).normalized; float speed = (float)race.Speed; var s4 = Vector4.Lerp(swayBefore, sway, a);
            // the body moves on its springs over the wheels; the bodaboda leans into the turn as a whole, and a bajaji thrown about lifts a wheel
            var rot = Facing(d); tip = Mathf.MoveTowards(tip, race.Down > 0 && race.Down < 0.4 ? 0 : (float)race.Tip * 84, dt * (race.Down > 0 ? 260 : 150)); float lean = race.V.Id == "boda" ? tip + (race.Down > 0 ? 0 : -s4.w * 30 * Mathf.Clamp01(speed / 8)) : tip;
            body.localPosition = new Vector3(p.x, p.y, -Mathf.Abs(Mathf.Sin(tip * Mathf.Deg2Rad)) * (float)race.V.Radius); body.localRotation = rot * Quaternion.Euler(0, lean, 0);
            Fly(p, d, dt); tint.Clear(); Jiggle(s4, speed, dt); tint.SetVector("_Sway", new Vector4(s4.x, s4.y, s4.z)); if (race.V.Id == "boda") tint.SetVector("_Rider", new Vector4(loose.x, loose.y, loose.z, Mathf.Sin(shift * Mathf.PI))); skin.SetPropertyBlock(tint); tint.Clear();
            var words = slogan.transform; float high = 1.21f - 0.45f; words.localPosition = new Vector3(-s4.x * high, -3.13f - s4.y * high, -(1.21f + s4.z - 3.13f * s4.y)); words.localRotation = Quaternion.AngleAxis(-Mathf.Atan(s4.x) * Mathf.Rad2Deg, Vector3.up) * Quaternion.LookRotation(Vector3.up, Art.Up);
            float dark = TownView.Dark; if (lamps.activeSelf != dark > 0.01f) lamps.SetActive(dark > 0.01f); bool stopping = Braking || race.Held > 0; if (stopLamps.activeSelf != stopping) stopLamps.SetActive(stopping);
            Shader.SetGlobalVector("_DaraceBeam", new Vector4(p.x + d.x * (float)race.V.Half, p.y + d.y * (float)race.V.Half, -0.9f, dark * 2.4f)); Shader.SetGlobalVector("_DaraceBeamDir", new Vector3(d.x, d.y, 0.05f).normalized);
            Shade(shadow, p, rot, (float)race.V.Half, (float)race.V.Radius);

            int n = 0;
            foreach (var c in race.Active)
            {
                if (n == cars.Count) { cars.Add(Solid()); shades.Add(Art.Stamp(transform, "shadow", -10)); }
                var k = TrafficKind.All[c.Kind]; var r = cars[n]; var s = shades[n]; if (!r.gameObject.activeSelf) r.gameObject.SetActive(true); s.enabled = true; float late = (float)(c.Now + c.Push) * (1 - a) / Race.Hz;
                var q = new Vector2((float)(c.X - c.Hx * late), (float)-(c.Y - c.Hy * late)); bool light = c.Far > (r.sharedMesh == Art.Model(k.Sprite) ? 62 * 62 : 55 * 55); Art.Wear(r, light ? k.Sprite + "_far" : k.Sprite); r.transform.localPosition = q; r.transform.localRotation = Art.Facing(c.Hx, c.Hy) * Quaternion.Euler(0, 0, -(float)c.SideV * 2);
                if (dark > 0.01f) { if (carLamps.Count <= n) carLamps.Add(null); carLamps[n] = Lamps(r.transform, k.Sprite, k.HalfL, k.HalfW, k.Sprite == "traffic_boda", carLamps[n]); }
                Shade(s, q, r.transform.localRotation, (float)k.HalfL, (float)k.HalfW); n++;
            }
            for (int i = n; i < cars.Count; i++) { cars[i].gameObject.SetActive(false); shades[i].enabled = false; }

            Watchers(p, dt);
            foreach (var g in Rivals)
            {
                bool seen = (g.Pos - p).sqrMagnitude < 150 * 150; if (g.Body) { g.Body.enabled = seen; g.Label.gameObject.SetActive(seen); } if (!seen) continue;
                if (!g.Body)
                {
                    string v = VehicleSpec.All[Mathf.Clamp(g.Vehicle, 0, 2)].Id; g.Body = Art.Show(transform, "Rival", Art.Model(v), Art.Ghost(v), 7); g.Label = Art.Words(transform, g.Name, 0.12f, Color.white, 700, TextAnchor.LowerCenter);
                }
                float near = Mathf.Clamp01((Vector2.Distance(g.Pos, p) - 1.5f) / 5), alpha = g.Done || g.Out ? 0 : g.Live ? 0.5f + 0.5f * near : 0.25f + 0.3f * near; // fade when right on top of you
                tint.SetColor("_Tint", g.Live ? new Color(1, 1, 1, alpha) : new Color(0.75f, 0.9f, 1, alpha)); g.Body.SetPropertyBlock(tint); g.Body.enabled = alpha > 0; g.Label.color = new Color(1, 1, 1, alpha > 0 ? Mathf.Min(1, alpha + 0.35f) : 0);
                g.Body.transform.localPosition = g.Pos; g.Body.transform.localRotation = Facing(g.Dir); g.Label.transform.position = new Vector3(g.Pos.x, g.Pos.y, g.Vehicle == 0 ? -3.1f : -2.2f); g.Label.transform.rotation = cam.transform.rotation;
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
        void Throw(Vector2 v)
        {
            if (!rider) rider = Art.Solid(transform, "Rider", LampMesh("boda rider", () => Models.Thrown(true)), Art.Surface("model boda")).GetComponent<MeshFilter>();
            shape.sharedMesh = LampMesh("boda bike", () => Models.Thrown(false)); rider.gameObject.SetActive(true); thrown = true; face = v.sqrMagnitude > 4 ? v.normalized : dir;
            flyV = Vector2.ClampMagnitude(v * 0.55f, 7); scrape = 11;
            // where he and the bike will end up: if a bus throws the bike far back, it takes him along, or he would have to run 30 metres
            if ((flyV * 0.6f + flyV * flyV.magnitude / 22 - carried * carried.magnitude / 13).magnitude > 5) { flyV = carried * 0.93f; scrape = 6.5f; }
            fly = new Vector3(now.x, now.y, 1.1f) - (Vector3)(dir * 0.15f); rise = Mathf.Min(3, 1.2f + v.magnitude * 0.1f); airborne = 0; walking = false; landed = fly;
        }
        void Mount() { if (rider) rider.gameObject.SetActive(false); if (thrown) shape.sharedMesh = Art.Model("boda"); thrown = false; }
        void Fly(Vector2 bike, Vector2 d, float dt)
        {
            if (!thrown) return; if (race.Down <= 0) { Mount(); return; } const float Lying = 0.27f, Back = 1.15f; float turn; var facing = face; dt = Mathf.Min(dt, 0.05f);
            if (race.Down > Back)
            {
                airborne += dt; rise -= 9.8f * dt; fly.z += rise * dt;
                if (fly.z < Lying) { if (rise < -2) for (int i = 0; i < 4; i++) Fx("dust", fly, flyV * 0.3f + Random.insideUnitCircle * 2, 0.8f, 2, 0.5f, 5, Vector2.up, new Color(0.72f, 0.62f, 0.48f)); fly.z = Lying; rise = rise < -2 ? -rise * 0.2f : 0; }
                if (fly.z < Lying + 0.05f) flyV = Vector2.MoveTowards(flyV, Vector2.zero, scrape * dt);
                if (airborne > 0.35f && (bike - (Vector2)fly).sqrMagnitude > 16) flyV = Vector2.MoveTowards(flyV, carried, 60 * dt); // never far from the bike, also when it is hit again or stops at a kerb
                var next = (Vector2)fly + flyV * dt; if (Stops(next, fly.z)) flyV *= -0.15f; else { fly.x = next.x; fly.y = next.y; }
                landed = fly; turn = 270 * Mathf.SmoothStep(0, 1, airborne / 0.7f); // head over heels, onto his back
            }
            else
            {
                float k = 1 - (float)race.Down / Back, up = Mathf.SmoothStep(0, 1, k / 0.35f), go = Mathf.SmoothStep(0, 1, (k - 0.3f) / 0.6f), step = go > 0 && go < 1 ? Mathf.Abs(Mathf.Sin(k * 22)) * 0.07f : 0; var seat = bike - d * 0.15f; if (!walking) { walking = true; Shortcut(seat); } var to = seat - landed;
                var at = Vector2.Lerp(landed, seat, go); fly = new Vector3(at.x, at.y, Mathf.Lerp(Lying, 1.1f, up) + step); turn = 270 + 90 * up + step * 60;
                facing = Vector2.Lerp(face, to.sqrMagnitude > 1 ? to.normalized : d, up); if (go > 0.7f) facing = Vector2.Lerp(facing, d, (go - 0.7f) / 0.3f); if (facing.sqrMagnitude < 0.01f) facing = d;
            }
            var rot = Facing(facing.normalized) * Quaternion.AngleAxis(turn, Vector3.right); rider.transform.localPosition = new Vector3(fly.x, fly.y, -fly.z) - rot * Hip; rider.transform.localRotation = rot;
        }
        /// <summary>If he lies far away, or a wall or a car stands between him and the bike, he starts his walk close to it instead. By then the camera is with the bike.</summary>
        void Shortcut(Vector2 seat)
        {
            bool Free(Vector2 from) { for (int i = 0; i <= 10; i++) if (Stops(Vector2.Lerp(from, seat, i * 0.09f), 0.5f)) return false; return true; }
            float far = Vector2.Distance(landed, seat); if (far < 3 || far < 8 && Free(landed)) return; var side = far > 0.1f ? (landed - seat) / far : dir;
            for (int i = 0; i < 12; i++) { float a = (i + 1) / 2 * (i % 2 == 0 ? 30 : -30) * Mathf.Deg2Rad, c = Mathf.Cos(a), n = Mathf.Sin(a); var q = seat + new Vector2(side.x * c - side.y * n, side.x * n + side.y * c) * 2.6f; if (Free(q)) { landed = q; return; } }
            landed = seat + side * 0.5f;
        }
        /// <summary>A wall or a car in the thrown rider's way. In the first moment he goes over the car he hit.</summary>
        bool Stops(Vector2 q, float height)
        {
            if (Inside(q, height)) return true; if (airborne < 0.35f || height > 1) return false;
            foreach (var c in race.Active) { double x = q.x - c.X, y = -q.y - c.Y; var k = TrafficKind.All[c.Kind]; if (System.Math.Abs(x * c.Hx + y * c.Hy) < k.HalfL + 0.3 && System.Math.Abs(-x * c.Hy + y * c.Hx) < k.HalfW + 0.3) return true; } return false;
        }
        /// <summary>The driver is not bolted on: his body follows the ride late and wobbles, potholes lift him off the seat, and the boda rider's left foot kicks each gear in.</summary>
        void Jiggle(Vector4 s, float speed, float dt)
        {
            dt = Mathf.Min(dt, 0.04f); var want = new Vector3(-s.w * 0.16f, -(float)race.Pitch * 0.2f, -s.z * 0.9f); looseV += ((want - loose) * 130 - looseV * 6.5f) * dt; loose += looseV * dt; loose = new Vector3(Mathf.Clamp(loose.x, -0.4f, 0.4f), Mathf.Clamp(loose.y, -0.3f, 0.4f), Mathf.Clamp(loose.z, -0.05f, 0.22f));
            int g = race.Gear; shiftWait -= dt; shift = Mathf.Max(0, shift - dt * 3.2f); if (g != gear && shiftWait <= 0) { gear = g; shift = 1; shiftWait = 0.45f; looseV += new Vector3(0, 0.9f, 0.25f); }
            if (!crew) return; bool konda = race.V.Id == "daladala"; float hum = Mathf.Sin(Time.time * 47) * 0.004f; crew.localPosition = konda ? new Vector3(-1.28f - s.x * 0.6f, 0.8f, -0.42f - s.z) : new Vector3(0, 0.1f, -0.62f - s.z - loose.z + hum);
            crew.localRotation = Quaternion.Euler(-loose.y * 55, 0, 0) * Quaternion.Euler(0, (konda ? -9 : 0) + loose.x * 60, konda ? 25 : 0);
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

        /// <summary>The traffic police close by. They look up and down the road; whoever caught you turns to you with a hand up.</summary>
        void Watchers(Vector2 p, float dt)
        {
            for (int i = 0; i < race.World.Police.Length; i++)
            {
                var z = race.World.Police[i]; var at = new Vector2((float)z.Px, (float)-z.Py); bool near = (at - p).sqrMagnitude < 160 * 160; police.TryGetValue(i, out var o); if (o && o.gameObject.activeSelf != near) o.gameObject.SetActive(near); if (!near) continue;
                if (!o) { if (!watching) { watching = Art.ToMesh(Models.Officer(false)); stopping = Art.ToMesh(Models.Officer(true)); } police[i] = o = Art.Solid(transform, "Traffic police", watching, Art.Surface("paint")).GetComponent<MeshFilter>(); o.transform.localPosition = at; }
                bool stop = race.Cop == i; var pose = stop ? stopping : watching; if (o.sharedMesh != pose) o.sharedMesh = pose; race.Look(i, out var lx, out var ly); var to = stop ? p - at : new Vector2((float)lx, (float)-ly);
                o.transform.localRotation = Quaternion.Slerp(o.transform.localRotation, Facing(to), 1 - Mathf.Exp(-dt * 10));
            }
        }
        static void Shade(SpriteRenderer s, Vector2 p, Quaternion r, float hl, float hw) { s.transform.localPosition = p; s.transform.localRotation = r; s.transform.localScale = new Vector3(hw * 1.35f, hl * 1.3f, 1); s.color = new Color(1, 1, 1, 0.8f); }

        /// <summary>The camera rides low behind the vehicle and swings round after it.</summary>
        void MoveCamera(Vector2 p, Vector2 d, float speed, float dt, bool cinematic)
        {
            camPos = Vector2.Lerp(camPos, p, 1 - Mathf.Exp(-dt * 18)); if (race.Drifting) d = Vector2.Lerp(d, flow, 0.55f).normalized; // look where it is going, so you see it slide
            camDir = Vector2.Lerp(camDir, d, 1 - Mathf.Exp(-dt * (cinematic ? 1.5f : 5f))); camDir = camDir.sqrMagnitude < 0.01f ? d : camDir.normalized;
            float want = Config.CameraBack[Kind], up = Config.CameraUp[Kind]; if (cinematic) { want *= 1.3f; up *= 1.5f; }
            float free = 3; while (free < want && !Inside(camPos - camDir * (free + 1), up)) free += 0.5f; free = Mathf.Min(free, want); // come closer rather than go through a wall
            back = free < back ? Mathf.Lerp(back, free, 1 - Mathf.Exp(-dt * 20)) : Mathf.Lerp(back, free, 1 - Mathf.Exp(-dt * 3));
            shake = Mathf.Max(0, shake - dt * 2.4f); var jog = Random.insideUnitSphere * shake * shake * 0.5f; var at = camPos - camDir * back; var see = camPos + camDir * 9;
            var pos = new Vector3(at.x, at.y, -up) + jog; cam.transform.position = pos; cam.transform.rotation = Quaternion.LookRotation(new Vector3(see.x, see.y, -1.6f) - pos, Art.Up);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, Mathf.Clamp(2 * Mathf.Atan(0.36f / cam.aspect) * Mathf.Rad2Deg, 52, Config.CameraWide) + speed / 40 * 9 + (race.Boost > 0 ? 5 : 0), 1 - Mathf.Exp(-dt * 4));
        }
        // ---- the look round before the start ----
        const int Steps = 72; float[] ring; // how far out the camera can go in each direction before a building is in the way
        static float RingHeight(float far) => 5.8f + far * 0.2f;
        void Circle(Vector2 p, Vector2 d, float t)
        {
            if (ring == null) ring = Clear(p, d); float turn = Mathf.SmoothStep(0, 1, t) * Steps, part = turn - Mathf.Floor(turn); int i = (int)turn % Steps; float far = Mathf.Lerp(ring[i], ring[(i + 1) % Steps], part);
            var way = Way(d, turn); var at = p + way * far; var pos = new Vector3(at.x, at.y, -RingHeight(far)); var turned = Quaternion.LookRotation(new Vector3(p.x, p.y, -1.6f - far * 0.115f) - pos, Art.Up);
            float home = Mathf.SmoothStep(0, 1, (t - 0.85f) / 0.15f); var c = cam.transform; c.position = Vector3.Lerp(pos, c.position, home); c.rotation = Quaternion.Slerp(turned, c.rotation, home);
        }
        /// <summary>Directions round the vehicle, from right behind it.</summary>
        static Vector2 Way(Vector2 d, float step) { float a = step * 2 * Mathf.PI / Steps, c = Mathf.Cos(a), s = Mathf.Sin(a); return new Vector2(-d.x * c + d.y * s, -d.y * c - d.x * s); }
        float[] Clear(Vector2 p, Vector2 d)
        {
            var near = new List<Building>(); foreach (var b in race.World.Buildings) if (System.Math.Abs(b.X - p.x) < 70 && System.Math.Abs(b.Y + p.y) < 70) near.Add(b); // all rows, also the ones you cannot bump into
            var round = new List<Vector3>(); void Round(double x, double y, float r) { var q = new Vector3((float)x, (float)-y, r); if (((Vector2)q - p).sqrMagnitude < 70 * 70) round.Add(q); } // tree crowns and landmarks, with their size
            var t = race.World.Data.trees; for (int i = 0; i + 3 < t.Length; i += 4) if (t[i + 3] < 2) Round(t[i] / 10.0, t[i + 1] / 10.0, t[i + 2] / 10f + 0.8f); foreach (var q in race.World.Data.landmarks) Round(q.x / 10.0, q.y / 10.0, q.n == "landmark_askari" || q.n == "landmark_clocktower" || q.n == "landmark_uhuru" ? 4 : q.n == "landmark_stadium" ? 60 : 13);
            bool Blocked(Vector2 q, float height) => near.Exists(b => Covers(b, q, height)) || round.Exists(c => ((Vector2)c - q).sqrMagnitude < c.z * c.z);
            var free = new float[Steps]; for (int i = 0; i < Steps; i++) { var way = Way(d, i); float far = 5; while (far < 26 && !Blocked(p + way * (far + 2), RingHeight(far))) far += 0.5f; free[i] = far; }
            var low = new float[Steps]; for (int i = 0; i < Steps; i++) { low[i] = 99; for (int k = -3; k <= 3; k++) low[i] = Mathf.Min(low[i], free[(i + k + Steps) % Steps]); }
            var even = new float[Steps]; for (int i = 0; i < Steps; i++) for (int k = -3; k <= 3; k++) even[i] += low[(i + k + Steps) % Steps] / 7; return even; // an even path that never goes further out than it can
        }
        static bool Covers(Building b, Vector2 q, float height) { double x = q.x - b.X, y = -q.y - b.Y; return b.H > height - 1 && System.Math.Abs(x * b.Ux + y * b.Uy) < b.W + 0.6 && System.Math.Abs(-x * b.Uy + y * b.Ux) < b.D + 0.6; }
        bool Inside(Vector2 q, float height)
        {
            var near = race.World.BuildingsNear(q.x, -q.y); if (near == null) return false;
            foreach (int i in near) { var b = race.World.Buildings[i]; double x = q.x - b.X, y = -q.y - b.Y; if (b.H > height - 0.5f && System.Math.Abs(x * b.Ux + y * b.Uy) < b.W + 0.6 && System.Math.Abs(-x * b.Uy + y * b.Ux) < b.D + 0.6) return true; }
            return false;
        }
        void Drop(Rival g) { if (g.Body) Destroy(g.Body.gameObject); if (g.Label) Destroy(g.Label.gameObject); }
        public void Remove(Rival g) { Drop(g); Rivals.Remove(g); }
    }
}
