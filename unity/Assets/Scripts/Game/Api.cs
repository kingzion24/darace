using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

namespace Darace
{
    [Serializable] public class Entry { public int rank, vehicle, ms; public string name; public bool me; }
    [Serializable] public class BoardReply { public int version, todayRank, todayMs, allRank, allMs; public Entry[] today, all, yesterday; }
    [Serializable] public class GhostReply { public int hz; public GhostEntry[] ghosts; }
    [Serializable] public class GhostEntry { public string name, track; public int vehicle, ms; }
    [Serializable] public class RunSend { public int version, route, vehicle, round; public string player, name, replay, room; }
    [Serializable] public class RunReply { public int ms, todayRank, allRank; public bool best; public Entry[] today; public string error; }
    [Serializable] public class RoadCount { public int way, drivers; }
    [Serializable] public class RoadsReply { public RoadCount[] roads; }
    [Serializable] public class RoomSend { public string code, player, name; public int route, vehicle; public float x, y, hx, hy; public bool start, @out, driving; }
    [Serializable] public class RoomPlayer { public int id, vehicle, ms; public string name; public float x, y, hx, hy; public bool host, @out, driving; }
    [Serializable] public class RoomReply { public string code, error; public int route, you, round; public float startsIn; public RoomPlayer[] players; }

    /// <summary>Talks to the score server. Every call reports null when there is no connection, and the game carries on.</summary>
    public static class Api
    {
        static string Root
        {
            get
            {
                if (Application.platform != RuntimePlatform.WebGLPlayer) return Config.EditorServer; string u = Application.absoluteURL; int q = u.IndexOfAny(new[] { '?', '#' }); if (q >= 0) u = u.Substring(0, q); return u.Substring(0, u.LastIndexOf('/') + 1);
            }
        }
        public static string Player { get { string p = PlayerPrefs.GetString("player", ""); if (p.Length < 16) { p = Guid.NewGuid().ToString("N"); PlayerPrefs.SetString("player", p); PlayerPrefs.Save(); } return p; } }
        public static string Name { get => PlayerPrefs.GetString("name", ""); set { PlayerPrefs.SetString("name", value); PlayerPrefs.Save(); } }

        public static IEnumerator Get<T>(string path, Action<T> done) where T : class { using (var r = UnityWebRequest.Get(Root + path)) yield return Send(r, done); }
        public static IEnumerator Post<T>(string path, object body, Action<T> done, int patience = 12) where T : class
        {
            using (var r = new UnityWebRequest(Root + path, "POST")) { r.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(JsonUtility.ToJson(body))); r.downloadHandler = new DownloadHandlerBuffer(); r.SetRequestHeader("Content-Type", "application/json"); yield return Send(r, done, patience); }
        }
        static IEnumerator Send<T>(UnityWebRequest r, Action<T> done, int patience = 12) where T : class
        {
            r.timeout = patience; yield return r.SendWebRequest(); T o = null; string t = r.downloadHandler != null ? r.downloadHandler.text : null;
            if (r.result != UnityWebRequest.Result.ConnectionError && !string.IsNullOrEmpty(t) && t[0] == '{') try { o = JsonUtility.FromJson<T>(t); } catch (ArgumentException) { }
            done(o);
        }
    }
}
