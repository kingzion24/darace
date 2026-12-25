using UnityEngine;

namespace Darace
{
    /// <summary>Your own vehicle and the signals of the game, all made in code. What you hear of the town is Street.cs.</summary>
    public class Sound : MonoBehaviour
    {
        const int Rate = 22050; AudioSource engine, fx, tyres; AudioClip crash, thud, beep, go, whoosh, whistle; public bool Muted { get; private set; }
        void Awake()
        {
            Muted = PlayerPrefs.GetInt("muted", 0) == 1; engine = gameObject.AddComponent<AudioSource>(); fx = gameObject.AddComponent<AudioSource>(); engine.loop = true; engine.volume = 0;
            engine.clip = Make("engine", 1, t => { float f = 0; for (int k = 1; k < 9; k++) f += Mathf.Sin(t * 6.2832f * 55 * k + k) / k * (k % 2 == 0 ? 0.6f : 1); return f * 0.35f * (0.8f + 0.2f * Mathf.Sin(t * 6.2832f * 27)); });
            tyres = gameObject.AddComponent<AudioSource>(); tyres.loop = true; tyres.volume = 0; tyres.clip = Make("tyres", 1, t => (Mathf.Sin(t * 6.2832f * 640 + 5 * Mathf.Sin(t * 6.2832f * 23)) + 0.7f * Mathf.Sin(t * 6.2832f * 910 + 4 * Mathf.Sin(t * 6.2832f * 31))) * 0.3f + (Random.value - 0.5f) * 0.3f);
            float n = 0; crash = Make("crash", 0.5f, t => { n = Mathf.Lerp(n, Random.value * 2 - 1, 0.45f); return n * Mathf.Exp(-t * 9) * 1.4f + Mathf.Sin(t * 420) * Mathf.Exp(-t * 14) * 0.5f; });
            thud = Make("thud", 0.3f, t => Mathf.Sin(t * 6.2832f * (90 - 120 * t)) * Mathf.Exp(-t * 13)); beep = Make("beep", 0.18f, t => Mathf.Sin(t * 6.2832f * 440) * (1 - t / 0.18f) * 0.6f); go = Make("go", 0.5f, t => Mathf.Sin(t * 6.2832f * 880) * (1 - t / 0.5f) * 0.6f);
            whoosh = Make("whoosh", 0.35f, t => { n = Mathf.Lerp(n, Random.value * 2 - 1, 0.1f + t); return n * Mathf.Sin(t / 0.35f * 3.1416f) * 0.8f; });
            whistle = Make("whistle", 0.7f, t => Mathf.Sin(t * 6.2832f * 2350 + 3 * Mathf.Sin(t * 6.2832f * 32)) * 0.35f * Mathf.Min(1, (0.7f - t) * 12));
        }
        static AudioClip Make(string name, float seconds, System.Func<float, float> f) { var d = new float[(int)(Rate * seconds)]; for (int i = 0; i < d.Length; i++) d[i] = Mathf.Clamp(f(i / (float)Rate), -1, 1); var c = AudioClip.Create(name, d.Length, 1, Rate, false); c.SetData(d, 0); return c; }
        public void Toggle() { Muted = !Muted; PlayerPrefs.SetInt("muted", Muted ? 1 : 0); }
        /// <summary>rpm is how fast the engine turns, 0.3 to 1: it climbs in each gear and drops when it changes up.</summary>
        public void Engine(float rpm, float speed01, int vehicle, bool on)
        {
            if (on && !engine.isPlaying) engine.Play(); engine.volume = Mathf.MoveTowards(engine.volume, on && !Muted ? 0.13f + 0.06f * rpm + 0.06f * speed01 : 0, Time.deltaTime); if (!on && engine.volume <= 0) engine.Stop();
            turning = Mathf.Lerp(turning, rpm, 1 - Mathf.Exp(-Time.deltaTime * 14)); engine.pitch = new[] { 0.75f, 1.5f, 1.15f }[vehicle] * (0.45f + turning * 0.95f + speed01 * 0.25f);
        }
        float turning = 0.3f;
        /// <summary>Tyres sliding over tarmac.</summary>
        public void Skid(float how) { tyres.volume = Mathf.MoveTowards(tyres.volume, Muted ? 0 : how * 0.2f, Time.deltaTime * 1.5f); tyres.pitch = 0.8f + 0.3f * how; if (tyres.volume > 0 && !tyres.isPlaying) tyres.Play(); else if (tyres.volume <= 0 && tyres.isPlaying) tyres.Stop(); }
        void Play(AudioClip c, float v) { if (!Muted) fx.PlayOneShot(c, v); }
        public void Crash(float p) => Play(crash, 0.3f + p * 0.7f); public void Thud() => Play(thud, 0.9f); public void Bump(float p) => Play(thud, 0.3f + p * 0.4f); public void Beep() => Play(beep, 0.5f); public void Go() => Play(go, 0.6f);
        public void Whoosh() => Play(whoosh, 0.6f); public void Whistle() => Play(whistle, 0.6f);
    }
}
