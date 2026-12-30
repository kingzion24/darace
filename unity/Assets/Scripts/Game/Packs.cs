using System;
using System.Collections;
using System.Collections.Generic;
using Darace.Sim;
using UnityEngine;
using UnityEngine.Networking;

namespace Darace
{
    /// <summary>
    /// Files the game fetches while it runs, from Assets/StreamingAssets: the town of one trip, and landmarks when you come near them. What is in Resources is all downloaded before the game starts, so big things that not every trip needs belong here.
    /// They are packed with gzip; Sim/Unzip.cs opens them, so it does not matter how the web server sends them.
    /// </summary>
    public static class Packs
    {
        const float Patience = 15; // seconds without a single new byte before it asks again
        /// <summary>Fetches one file, asking again when the connection drops. Gives null when that keeps failing.</summary>
        public static IEnumerator Get(string name, Action<byte[]> done, int tries = 5)
        {
            string at = Application.streamingAssetsPath + "/" + name; if (!at.Contains("://")) at = new Uri(at).AbsoluteUri; // in the editor it is a file on the disk
            for (int i = 0; i < tries; i++)
            {
                if (i > 0) yield return new WaitForSecondsRealtime(Mathf.Min(8, 1 << i - 1));
                using (var r = UnityWebRequest.Get(at))
                {
                    var ask = r.SendWebRequest(); ulong had = 0; float since = Time.realtimeSinceStartup;
                    while (!ask.isDone) { if (r.downloadedBytes != had) { had = r.downloadedBytes; since = Time.realtimeSinceStartup; } else if (Time.realtimeSinceStartup - since > Patience) { r.Abort(); break; } yield return null; }
                    if (r.result != UnityWebRequest.Result.Success) continue; byte[] b = null; try { b = Unzip.Open(r.downloadHandler.data); } catch (FormatException) { } // cut short on the way: ask again
                    if (b != null) { done(b); yield break; }
                }
            }
            Debug.LogWarning("Could not fetch " + name); done(null);
        }
    }

    /// <summary>The full shapes and pictures of the landmarks. Each has a file of its own, made by tools/models/landmarks.py and fetched when the player comes near. Until it is there the light version stands in its place.</summary>
    public class Landmark
    {
        const int AtOnce = 2; readonly MonoBehaviour on; readonly HashSet<string> coming = new HashSet<string>(), here = new HashSet<string>(); readonly Dictionary<string, float> again = new Dictionary<string, float>(); int town;
        public Landmark(MonoBehaviour on) { this.on = on; }
        /// <summary>Is everything here that this square of town needs in full? And if not: is there something to ask for, that is not on its way?</summary>
        public bool Ready(List<HouseKit.Placed> square, out bool ask)
        {
            bool all = true; ask = false; foreach (var h in square) { string n = Stations.Missing(h); if (n == null) continue; all = false; if (May(n)) ask = true; } return all;
        }
        bool May(string n) => coming.Count < AtOnce && !coming.Contains(n) && !(again.TryGetValue(n, out var t) && Time.realtimeSinceStartup < t);
        public void Ask(List<HouseKit.Placed> square) { foreach (var h in square) { string n = Stations.Missing(h); if (n != null && May(n)) { coming.Add(n); on.StartCoroutine(Bring(n, town)); } } }
        IEnumerator Bring(string n, int of)
        {
            byte[] b = null; yield return Packs.Get("Landmarks/" + n + ".pack", q => b = q, 3); if (of != town) yield break; coming.Remove(n); if (b == null) { again[n] = Time.realtimeSinceStartup + 20; yield break; }
            int o = 0; byte[] Part() { int l = BitConverter.ToInt32(b, o); var p = new byte[l]; Buffer.BlockCopy(b, o + 4, p, 0, l); o += 4 + l; return p; }
            var shape = Part(); Texture2D Picture(byte[] file, bool linear) { var t = new Texture2D(2, 2, TextureFormat.RGB24, true, linear) { name = n, wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 }; t.LoadImage(file, true); return t; }
            var colour = Picture(Part(), false); yield return null; if (of != town) { UnityEngine.Object.Destroy(colour); yield break; } Art.Arrive(n, colour, Picture(Part(), true)); Stations.Arrive(n, shape); here.Add(n);
        }
        /// <summary>Lets go of those that are far behind, because their pictures take much of a phone's memory. The browser keeps the files, so coming back costs little.</summary>
        public void Keep(HashSet<string> near) { foreach (var n in new List<string>(here)) if (!near.Contains(n)) { Art.Leave(n); Stations.Leave(n); here.Remove(n); } }
        /// <summary>Another town comes: lets go of the landmarks of this one. The coroutines must have been stopped.</summary>
        public void Forget() { town++; coming.Clear(); again.Clear(); foreach (var n in here) { Art.Leave(n); Stations.Leave(n); } here.Clear(); }
    }
}
