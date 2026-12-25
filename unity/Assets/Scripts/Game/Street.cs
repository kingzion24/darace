using System;
using System.Collections.Generic;
using Darace.Sim;
using UnityEngine;

namespace Darace
{
    /// <summary>What you hear of the town: engines going past, horns, music from shops, people, the konda, and the call to prayer from a mosque. It only listens to the race and never changes it.
    /// Loudness is worked out here and Unity only does left and right, so it sounds the same in the editor and on the web, where Unity has no audio effects.</summary>
    public class Street : MonoBehaviour
    {
        /// <summary>One sound with a place in the town.</summary>
        class Voice { public AudioSource S; public float Want, Rate = 3; public object Of; public Vector3 At; }
        /// <summary>A shop with a loudspeaker at the door, or a mosque.</summary>
        class Speaker { public Vector2 At; public float High; public int Song; public float Next; }

        const int Rate = 22050, Engines = 4, Shops = 2; const float Kmh30 = 8.3f;
        readonly Voice[] engines = new Voice[Engines], music = new Voice[Shops], once = new Voice[4]; Voice city, market, adhan;
        AudioClip car, diesel, boda, hornCar, hornBus, hornBoda; readonly AudioClip[] songs = new AudioClip[3]; readonly Dictionary<string, AudioClip> shouts = new Dictionary<string, AudioClip>();
        World world; Race race; readonly List<Speaker> speakers = new List<Speaker>(), mosques = new List<Speaker>(); readonly List<Vector2> shops = new List<Vector2>(), stops = new List<Vector2>(), stands = new List<Vector2>(); Speaker calling; readonly List<string> places = new List<string>();
        readonly Dictionary<TrafficCar, float> hooted = new Dictionary<TrafficCar, float>(); float look, crowd, clock, hootAt, farHoot, shoutAt, blocked, calledAt; int hour; bool stood; Vector2 me, going;

        void Awake()
        {
            Voice New(string n) { var o = new GameObject("Sound: " + n); o.transform.SetParent(transform, false); var s = o.AddComponent<AudioSource>(); s.playOnAwake = false; s.spatialBlend = 1; s.dopplerLevel = 0; s.rolloffMode = AudioRolloffMode.Linear; s.minDistance = 5000; s.maxDistance = 10000; s.volume = 0; return new Voice { S = s }; }
            for (int i = 0; i < Engines; i++) engines[i] = New("engine"); for (int i = 0; i < Shops; i++) music[i] = New("shop"); for (int i = 0; i < once.Length; i++) once[i] = New("horn or shout"); city = New("city"); market = New("people"); adhan = New("mosque");
            foreach (var v in engines) v.S.loop = true; foreach (var v in music) { v.S.loop = true; v.Rate = 0.8f; } city.S.loop = market.S.loop = true; city.Rate = market.Rate = 0.25f; adhan.Rate = 0.4f; city.S.clip = Load("city"); market.S.clip = Load("market"); adhan.S.clip = Load("adhan");
            songs[0] = Load("song_singeli"); songs[1] = Load("song_bongoflava"); songs[2] = Load("song_dansi"); foreach (var n in Places) Shout(n); foreach (var n in Calls) Shout(n); void Shout(string n) { var c = Load("konda_" + n); if (c) shouts[n] = c; }
            // engines and horns are made here: every one of them repeats exactly after its length, so a loop has no seam
            float Hum(float t, float f, int parts, float dull) { float o = 0; for (int k = 1; k <= parts; k++) o += Mathf.Sin(6.2832f * f * k * t + k * k) / Mathf.Pow(k, dull); return o; }
            uint dice = 7; float Hiss() { dice = dice * 1664525u + 1013904223u; return (dice >> 8) / 8388608f - 1; } float soft = 0; float Dull(float by) => soft = Mathf.Lerp(soft, Hiss(), by);
            car = Make("street car", 1, t => Hum(t, 62, 6, 1.4f) * 0.22f + Dull(0.22f) * 0.5f);
            diesel = Make("street diesel", 1, t => { float beat = t * 26 % 1; return Hum(t, 52, 9, 1.05f) * 0.17f * (0.7f + 0.3f * Mathf.Exp(-beat * 5)) + Dull(0.5f) * 0.55f * Mathf.Exp(-beat * 7); }); // it knocks
            boda = Make("street boda", 1, t => { float beat = t * 38 % 1; return (Mathf.Sin(beat * 6.2832f * 3) + 0.6f * Mathf.Sin(beat * 6.2832f * 7) + 0.35f * Hiss()) * Mathf.Exp(-beat * 4.5f) * 0.62f; }); // one cylinder, with a hard bang each turn
            float Horn(float t, float long_, float a, float b, int parts) { float o = 0; for (int k = 1; k <= parts; k++) o += (Mathf.Sin(6.2832f * a * k * t) + Mathf.Sin(6.2832f * b * k * t + 1)) / (0.6f + 0.4f * k); return (float)Math.Tanh(o * 0.45f) * 0.6f * Mathf.Min(1, t * 90) * Mathf.Clamp01((long_ - t) * 40); }
            hornCar = Make("street horn car", 0.42f, t => Horn(t, 0.42f, 415, 522, 9)); hornBus = Make("street horn bus", 0.75f, t => t < 0.2f ? Horn(t, 0.2f, 311, 370, 11) : t < 0.28f ? 0 : Horn(t - 0.28f, 0.47f, 311, 370, 11)); hornBoda = Make("street horn boda", 0.3f, t => t < 0.11f ? Horn(t, 0.11f, 466, 470, 13) : t < 0.17f ? 0 : Horn(t - 0.17f, 0.13f, 466, 470, 13));
        }
        static AudioClip Make(string name, float seconds, Func<float, float> f) { var d = new float[(int)(Rate * seconds)]; for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(f(i / (float)Rate), -1, 1); return Clip(name, d, Rate); }
        static AudioClip Clip(string name, float[] d, int rate) { var c = AudioClip.Create(name, d.Length, 1, rate, false); c.SetData(d, 0); return c; }

        // ---- the sound files, made by tools/sounds/build.py ----
        static readonly int[] Move = { -1, -1, -1, -1, 2, 4, 6, 8 };
        static readonly short[] Steps = { 7, 8, 9, 10, 11, 12, 13, 14, 16, 17, 19, 21, 23, 25, 28, 31, 34, 37, 41, 45, 50, 55, 60, 66, 73, 80, 88, 97, 107, 118, 130, 143, 157, 173, 190, 209, 230, 253, 279, 307, 337, 371, 408, 449, 494, 544, 598, 658, 724, 796, 876, 963, 1060, 1166, 1282, 1411, 1552, 1707, 1878, 2066, 2272, 2499, 2749, 3024, 3327, 3660, 4026, 4428, 4871, 5358, 5894, 6484, 7132, 7845, 8630, 9493, 10442, 11487, 12635, 13899, 15289, 16818, 18500, 20350, 22385, 24623, 27086, 29794, 32767 };
        /// <summary>Null when there is no such file: then it is simply not heard.</summary>
        static AudioClip Load(string name)
        {
            var file = Resources.Load<TextAsset>("Sounds/" + name); if (!file) return null; var b = file.bytes; if (b.Length < 21 || b[0] != 'D' || b[1] != 'A' || b[2] != 'R' || b[3] != '1') return null;
            int rate = BitConverter.ToInt32(b, 4), n = Mathf.Min(BitConverter.ToInt32(b, 8), (b.Length - 20) * 2), value = BitConverter.ToInt32(b, 12), k = BitConverter.ToInt32(b, 16); var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                int c = i % 2 == 0 ? b[20 + i / 2] & 15 : b[20 + i / 2] >> 4, s = Steps[k], by = s >> 3; if ((c & 4) != 0) by += s; if ((c & 2) != 0) by += s >> 1; if ((c & 1) != 0) by += s >> 2;
                value = Mathf.Clamp((c & 8) != 0 ? value - by : value + by, -32768, 32767); k = Mathf.Clamp(k + Move[c & 7], 0, 88); d[i] = value / 32768f;
            }
            Resources.UnloadAsset(file); return Clip(name, d, rate);
        }

        // ---- the town ----
        /// <summary>Where a konda can be going, and what else he calls. Each needs a file konda_name in Resources/Sounds.</summary>
        static readonly string[] Places = { "posta", "kariakoo", "mbagala", "mbezi", "kimara", "ubungo", "mwenge", "tegeta", "kigamboni", "ukonga", "makumbusho" }, Calls = { "twende", "shusha", "siti", "ingia" };
        void Town(World w)
        {
            world = w; speakers.Clear(); mosques.Clear(); shops.Clear(); stops.Clear(); stands.Clear(); places.Clear(); calling = null; adhan.S.Stop();
            for (int i = 0; i < w.Buildings.Length; i++)
            {
                var b = w.Buildings[i]; if (b.Behind) continue; var at = new Vector2((float)b.X, (float)-b.Y); if (b.Style == 12) mosques.Add(new Speaker { At = at, High = (float)b.H + 6, Next = -1 }); if (b.Style > 4) continue;
                shops.Add(at); if (i * 7919 % 10007 % 6 != 0) continue; bool free = true; foreach (var q in speakers) if ((q.At - at).sqrMagnitude < 70 * 70) { free = false; break; } // never a wall of music: there is quiet between them
                if (free) speakers.Add(new Speaker { At = at, High = 2.5f, Song = i % 3 });
            }
            foreach (var q in w.Data.stops) stops.Add(new Vector2(q.x / 10f, -q.y / 10f)); foreach (var q in w.Data.landmarks) if (q.n == "landmark_kariakoo" || q.n == "landmark_mwenge" || q.n == "landmark_magufuli") { stops.Add(new Vector2(q.x / 10f, -q.y / 10f)); stands.Add(stops[stops.Count - 1]); } // where daladalas wait; a mwendokasi station has people but no konda
            string to = (w.Routes[0].From + " " + w.Routes[0].To).ToLower(); foreach (var q in w.Data.places) to += " " + q.n.ToLower(); foreach (var p in Places) if (to.Contains(p) && shouts.ContainsKey(p)) places.Add(p);
        }

        /// <summary>Every picture. on: how much of the town you hear, 0 in the menu, 1 in a race.</summary>
        public void Listen(Race r, float on, bool muted, float dt)
        {
            if (muted) on = 0; if (on > 0 && r.World != world) Town(r.World); if (r != race) { race = r; clock = 0; look = 0; hootAt = 0; farHoot = 5; shoutAt = 2.5f; blocked = 0; calledAt = -999; hooted.Clear(); foreach (var q in mosques) q.Next = -1; }
            if (world == null) return; clock += dt; me = new Vector2((float)r.X, (float)-r.Y); going = new Vector2((float)r.Vx, (float)-r.Vy); look -= dt; if (look <= 0) { look = 0.4f; hour = TownView.Now.AddHours(3).Hour; Around(); }
            float prayer = Mosque(on, dt); Traffic(on, dt); Horns(on, dt); Konda(on);
            float open = hour >= 8 && hour < 22 ? 1 : hour >= 6 ? 0.5f : 0, awake = hour >= 6 && hour < 21 ? 1 : hour >= 5 ? 0.45f : 0.15f; // shops shut at night
            foreach (var v in music) { var q = v.Of as Speaker; v.Want = q == null || v.S.clip != songs[q.Song] ? 0 : on * open * 0.65f * Near(q.At, 13, 75) * (1 - 0.9f * prayer); Go(v, dt); } // they turn it down for the call to prayer
            city.Want = on * (0.10f + 0.10f * awake); market.Want = on * awake * 0.34f * crowd; city.At = High(me + Vector2.up * 5, 3); market.At = High(me + new Vector2(4, 4), 2); Go(city, dt); Go(market, dt); foreach (var v in once) if (v.S.isPlaying) { if (v.Of is TrafficCar c) v.At = Spot(c); v.S.transform.position = v.At; if (on <= 0) v.S.Stop(); }
        }
        /// <summary>Who is close: which shops play, and how many people are about.</summary>
        void Around()
        {
            float busy = 0; foreach (var q in shops) { float d = (q - me).sqrMagnitude; if (d < 45 * 45) busy += 1 - d / (45 * 45); } busy /= 9; foreach (var q in stops) { float d = (q - me).magnitude; if (d < 70) busy += 1.2f * (1 - d / 70); } crowd = Mathf.Clamp01(busy);
            foreach (var v in music)
            {
                if (v.Of is Speaker old && (old.At - me).sqrMagnitude < 80 * 80 || v.S.isPlaying && v.S.volume > 0.005f) continue; Speaker best = null; float near = 75 * 75;
                foreach (var q in speakers) { float d = (q.At - me).sqrMagnitude; if (d >= near || Taken(music, q)) continue; near = d; best = q; }
                v.Of = best; if (best == null || !songs[best.Song]) continue; v.S.Stop(); v.S.clip = songs[best.Song]; v.At = High(best.At, best.High);
            }
        }
        static bool Taken(Voice[] by, object what) { foreach (var v in by) if (v.Of == what) return true; return false; }
        Vector3 High(Vector2 p, float up) => new Vector3(p.x, p.y, -(float)world.Ground(p.x, -p.y) - up);
        /// <summary>How loud something is from here: 1 close by, half at the given distance, nothing at the end.</summary>
        float Near(Vector2 p, float half, float end) { float d = (p - me).magnitude; return d >= end ? 0 : half * half / (half * half + d * d) * Mathf.Min(1, (end - d) / (end * 0.3f)); }
        /// <summary>Moves a lasting sound to its place and towards its loudness, and stops it when nobody can hear it.</summary>
        void Go(Voice v, float dt)
        {
            if (!v.S.clip) return; v.S.volume = Mathf.MoveTowards(v.S.volume, v.Want, dt * v.Rate); if (v.S.volume > 0.002f) { v.S.transform.position = v.At; if (!v.S.isPlaying) v.S.Play(); } else if (v.S.isPlaying && v.Want <= 0) v.S.Stop();
        }

        // ---- the mosque ----
        /// <summary>One mosque at a time, once in a race each, and quiet for a while after. Gives back how much of it you hear.</summary>
        float Mosque(float on, float dt)
        {
            if (!adhan.S.clip) return 0;
            if (calling == null && on > 0 && clock > 4 && clock - calledAt > Config.PrayerGap) { float near = 110 * 110; foreach (var q in mosques) { float d = (q.At - me).sqrMagnitude; if (q.Next >= 0 || d >= near) continue; near = d; calling = q; } if (calling != null) { calling.Next = clock; calledAt = clock; adhan.At = High(calling.At, calling.High); adhan.S.volume = 0; adhan.S.Play(); } }
            if (calling == null) return 0; if (!adhan.S.isPlaying || clock - calledAt > adhan.S.clip.length) { adhan.S.Stop(); calling = null; calledAt = clock; return 0; } // the clip ends by itself
            adhan.S.transform.position = adhan.At; float heard = Near(calling.At, 70, 230); adhan.S.volume = Mathf.MoveTowards(adhan.S.volume, on * 0.85f * heard, dt * adhan.Rate); return Mathf.Clamp01(heard * 1.6f);
        }

        // ---- traffic ----
        static bool Heavy(TrafficCar c) => c.Kind == TrafficKind.Brt || TrafficKind.All[c.Kind].Mass >= 5; static bool Small(TrafficCar c) => TrafficKind.All[c.Kind].Mass < 1; static bool Daladala(TrafficCar c) => TrafficKind.All[c.Kind].Sprite == "traffic_daladala";
        static Vector2 At(TrafficCar c) => new Vector2((float)c.X, (float)-c.Y); Vector3 Spot(TrafficCar c) => High(At(c), 1 + (float)c.Level);
        void Traffic(float on, float dt)
        {
            foreach (var v in engines)
            {
                var c = v.Of as TrafficCar; if (c != null && ((At(c) - me).sqrMagnitude > 60 * 60 || !race.Active.Contains(c))) c = null;
                if (c == null && v.S.volume <= 0.004f) { v.S.Stop(); v.Of = null; float near = 45 * 45; foreach (var q in race.Active) { float d = (At(q) - me).sqrMagnitude; if (d >= near || Taken(engines, q)) continue; near = d; c = q; } if (c != null) { v.Of = c; v.S.clip = Small(c) ? boda : Heavy(c) ? diesel : car; } }
                v.Want = 0; if (c != null)
                {
                    var from = At(c) - me; float d = Mathf.Max(1, from.magnitude), speed = (float)c.Now, away = Vector2.Dot(new Vector2((float)c.Hx, (float)-c.Hy) * speed - going, from) / d;
                    v.Want = on * (Small(c) ? 0.42f : Heavy(c) ? 0.5f : 0.26f) * (0.55f + 0.45f * Mathf.Clamp01(speed / Kmh30)) * Near(At(c), 9, 60); v.At = Spot(c);
                    v.S.pitch = (0.62f + 0.6f * Mathf.Clamp01(speed / 14) + c.Id % 7 * 0.03f) * (TrafficKind.All[c.Kind].Sprite == "traffic_bajaji" ? 1.25f : 1) * Mathf.Clamp(340 / (340 + away * 1.5f), 0.8f, 1.25f); // higher while it comes, lower once it is past
                }
                Go(v, dt);
            }
        }
        /// <summary>Someone hoots when you hit them, stand in their way or cut in close, and now and then because this is Dar.</summary>
        void Horns(float on, float dt)
        {
            if (on <= 0) return; bool still = Math.Abs(race.Speed) < 1.5 && race.Held <= 0; blocked = still && clock > Config.Opening ? blocked + dt : 0; if (clock < hootAt) return; TrafficCar who = null;
            foreach (var c in race.Active)
            {
                var from = At(c) - me; float d = from.magnitude; if (d > 45 || hooted.TryGetValue(c, out var last) && clock - last < 7) continue; var nose = new Vector2((float)c.Hx, (float)-c.Hy); bool faces = Vector2.Dot(nose, from) < -0.6f * d; float dice = UnityEngine.Random.value;
                if (c.Stun > 0 && d < 12 || c.Yields && c.Now < 5 && d < 25 && dice < 0.6f * dt || blocked > 2.5f && faces && d < 18 && c.Now < 2 && dice < 0.8f * dt || c.Waited > 1.5 && dice < 0.25f * dt || (Small(c) ? 0.03f : Daladala(c) ? 0.035f : 0.008f) * dt > dice) { who = c; break; }
            }
            if (who != null) { hooted[who] = clock; hootAt = clock + UnityEngine.Random.Range(1.2f, 4f); Once(HornOf(who), who, At(who), Near(At(who), 16, 90) * 0.62f, 0.94f + who.Id % 9 * 0.016f); return; }
            if (clock < farHoot) return; farHoot = clock + UnityEngine.Random.Range(7f, 20f) * (hour >= 6 && hour < 21 ? 1 : 3); var way = UnityEngine.Random.insideUnitCircle.normalized * 60; int k = UnityEngine.Random.Range(0, 3); Once(k == 0 ? hornCar : k == 1 ? hornBus : hornBoda, null, me + way, 0.045f, UnityEngine.Random.Range(0.9f, 1.05f)); // streets away
        }
        AudioClip HornOf(TrafficCar c) => TrafficKind.All[c.Kind].Sprite == "traffic_bajaji" || Small(c) ? hornBoda : Heavy(c) ? hornBus : hornCar;
        void Once(AudioClip clip, TrafficCar of, Vector2 at, float loud, float pitch)
        {
            if (!clip || loud < 0.01f) return; Voice v = null; foreach (var q in once) if (!q.S.isPlaying) { v = q; break; } if (v == null) return; v.Of = of; v.At = of != null ? Spot(of) : High(at, 1.5f); v.S.transform.position = v.At; v.S.clip = clip; v.S.volume = loud; v.S.pitch = pitch; v.S.Play();
        }

        // ---- the konda ----
        /// <summary>Your own konda if you drive the daladala, and those of the daladalas you pass and at the bus stands.</summary>
        void Konda(float on)
        {
            if (on <= 0 || shouts.Count == 0 || clock < shoutAt || hour < 5) return; shoutAt = clock + UnityEngine.Random.Range(4f, 8f); string Pick(string[] from) { string s = from[UnityEngine.Random.Range(0, from.Length)]; return shouts.ContainsKey(s) ? s : null; }
            string Going() => places.Count > 0 && UnityEngine.Random.value < 0.7f ? places[UnityEngine.Random.Range(0, places.Count)] : Pick(Calls);
            bool slow = Math.Abs(race.Speed) < 6; if (race.V.Id == "daladala" && (slow != stood || UnityEngine.Random.value < 0.35f)) { stood = slow; string say = slow ? Going() : Pick(Calls); if (say != null) { shoutAt = clock + UnityEngine.Random.Range(9f, 16f); Once(shouts[say], null, me, 0.4f, 1); return; } }
            foreach (var c in race.Active) if (Daladala(c) && (At(c) - me).sqrMagnitude < 35 * 35 && (c.Now < 6 || UnityEngine.Random.value < 0.4f)) { string say = Going(); if (say != null) Once(shouts[say], c, At(c), Near(At(c), 14, 60) * 0.7f, 0.92f + c.Id % 5 * 0.05f); return; }
            foreach (var q in stands) if ((q - me).sqrMagnitude < 40 * 40) { string say = Going(); if (say != null) Once(shouts[say], null, q, Near(q, 14, 60) * 0.7f, UnityEngine.Random.Range(0.92f, 1.1f)); return; }
        }
    }
}
