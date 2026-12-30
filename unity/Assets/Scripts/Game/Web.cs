using System;
using UnityEngine;
#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Darace
{
    /// <summary>Phone features that live in the web page: typing, sharing, vibration. In the editor they fall back to something simple.</summary>
    public static class Web
    {
        public static Action<string> Answer;
#if UNITY_WEBGL && !UNITY_EDITOR
        static Action never; // what to do when the player presses Cancel
        [DllImport("__Internal")] static extern void DaraceAsk(string title, string value, int max, int code);
        [DllImport("__Internal")] static extern void DaraceShare(byte[] png, int length, string text);
        [DllImport("__Internal")] static extern void DaraceBuzz(int ms);
        [DllImport("__Internal")] static extern void DaraceReady();
        [DllImport("__Internal")] static extern void DaraceStage(string text, int failed);
        [DllImport("__Internal")] static extern void DaraceSharpness(float most);
        /// <summary>The most screen dots drawn per point of the page. Fewer dots are faster on slow phones.</summary>
        public static void Sharpness(float most) => DaraceSharpness(most);
        public static void Ask(string title, string value, int max, bool code, Action<string> done, Action cancel = null) { Answer = done; never = cancel; WebGLInput.captureAllKeyboardInput = false; DaraceAsk(title, value, max, code ? 1 : 0); }
        public static void Share(byte[] png, string text) => DaraceShare(png, png.Length, text);
        public static void Buzz(int ms) => DaraceBuzz(ms);
        public static void Ready() => DaraceReady();
        /// <summary>What the loading page says while the game starts. Failed: it cannot go on, so the page offers to try again.</summary>
        public static void Stage(string text, bool failed = false) => DaraceStage(text, failed ? 1 : 0);
        public static void Asked(string v) { WebGLInput.captureAllKeyboardInput = true; var a = Answer; var n = never; Answer = null; never = null; if (v == "\n") n?.Invoke(); else a?.Invoke(v); }
#else
        public static void Ask(string title, string value, int max, bool code, Action<string> done, Action cancel = null) => Hud.AskInEditor(title, value, max, done);
        public static void Share(byte[] png, string text) { string p = System.IO.Path.Combine(Application.persistentDataPath, "score-card.png"); System.IO.File.WriteAllBytes(p, png); Debug.Log("Score card saved to " + p + "\n" + text); Application.OpenURL("file://" + p); }
        public static void Buzz(int ms) { }
        public static void Ready() { }
        public static void Stage(string text, bool failed = false) { if (failed) Debug.LogError(text); }
        public static void Sharpness(float most) { }
        public static void Asked(string v) { }
#endif
    }
}
