using System;
using System.Collections.Generic;
using Darace.Sim;
using UnityEngine;

namespace Darace
{
    /// <summary>Puts the whole town on screen: ground, sea, roads, buildings, trees, people, police posts, sky.</summary>
    public class TownView : MonoBehaviour
    {
        public const int MapLayer = 8;      // only the corner-map camera draws this layer
        class Sign { public Transform T; public SpriteRenderer Back; public TextMesh Name; public MeshRenderer NameDraw; }
        Material sea; Transform sky, street; readonly List<Sign> signs = new List<Sign>(); Dictionary<long, List<Action<MeshLists>>> waiting;

        public void Build(World w)
        {
            var g = new MeshLists(); const float s = 9000, t = 5; // one big sheet of ground
            g.Quad(g.Vert(-s, -s, 0, -s / t, -s / t, 0xFFFFFFFF), g.Vert(s, -s, 0, s / t, -s / t, 0xFFFFFFFF), g.Vert(s, s, 0, s / t, s / t, 0xFFFFFFFF), g.Vert(-s, s, 0, -s / t, s / t, 0xFFFFFFFF));
            Add("Ground", g, "ground", -100); sea = Art.Special("Ground", "water"); Add("Sea", MapMesh.Water(w), "water", -95);
            Add("Kerbs", MapMesh.Roads(w, 1.5, MapMesh.Kerb), "", -90); Add("Roads", MapMesh.Roads(w, 0, MapMesh.Tarmac), "asphalt", -80); Add("Markings", MapMesh.Markings(w), "", -70);
            Add("Potholes", MapMesh.Holes(w), "pothole", -65); Add("Building shadows", MapMesh.BuildingShadows(w), "", -60); Add("Tree shadows", MapMesh.TreeShadows(w), "shadow", -60);

            var town = new GameObject("Buildings").transform; town.SetParent(transform, false); foreach (var k in MapMesh.Buildings(w)) Art.Show(town, "Block", Art.ToMesh(k.Value), Art.Special("Building", "buildings"), 0);
            street = new GameObject("Street life").transform; street.SetParent(transform, false); waiting = Models.Street(w); MakeSky();

            Art.Show(transform, "Corner map roads", Art.ToMesh(MapMesh.Roads(w, 1.5, r => r.Class == "service" ? 0xFFFFFF60u : 0xFFFFFFFFu)), Art.Flat(""), 0, MapLayer);
            var blue = MapMesh.Water(w); for (int i = 0; i < blue.Col.Count; i += 4) { blue.Col[i] = 40; blue.Col[i + 1] = 150; blue.Col[i + 2] = 170; } Art.Show(transform, "Corner map sea", Art.ToMesh(blue), Art.Flat(""), -1, MapLayer);

            foreach (var z in w.Police)
            {
                double nx = -z.Ty, ny = z.Tx; var r = Art.Stamp(transform, "sign_50", 5); r.transform.localPosition = Art.At(z.X - nx * 6.4 - z.Tx * 55, z.Y - ny * 6.4 - z.Ty * 55, 2.4f); r.transform.localRotation = Art.Board(z.Tx, z.Ty); r.transform.localScale = Vector3.one * 0.7f;
            }
            // street names on the corners, the way people remember turns
            foreach (var q in w.Data.signs)
            {
                var o = new GameObject("Sign " + q.n).transform; o.SetParent(transform, false); o.localPosition = Art.At(q.x / 10.0, q.y / 10.0, 3.5f); o.localScale = Vector3.one * 0.62f;
                var back = Art.Stamp(o, "sign_street", 12); back.transform.localScale = new Vector3(0.3f + q.n.Length * 0.135f, 1, 1); var name = Art.Words(o, q.n, 0.22f, Color.white, 13); signs.Add(new Sign { T = o, Back = back, Name = name, NameDraw = name.GetComponent<MeshRenderer>() });
            }
            var solid = Art.Special("Building"); var seen = new HashSet<string>();
            foreach (var r in w.Routes)
            {
                r.Ways[0].Line.Sample(r.Ways[0].Line.Length, out var x, out var y, out var tx, out var ty); if (!seen.Add(r.To)) continue;
                var arch = Art.Show(transform, "Finish " + r.To, Art.ToMesh(Models.Finish(6.5)), solid, 0).transform; arch.localPosition = Art.At(x, y); arch.localRotation = Art.Facing(tx, ty); Label(arch, r.To.ToUpper(), 0.3f, Config.Sun, -0.3f, 6.25f);
            }
        }
        /// <summary>Words on the back of something, readable from behind it.</summary>
        public static TextMesh Label(Transform on, string text, float size, Color colour, float y, float height)
        { var t = Art.Words(on, text, size, colour, 14); t.transform.localPosition = new Vector3(0, y, -height); t.transform.localRotation = Quaternion.LookRotation(Vector3.up, Art.Up); return t; }

        void Add(string name, MeshLists m, string tex, int order) { if (m.Count > 0) Art.Show(transform, name, Art.ToMesh(m), Art.Special("Ground", tex), order); }

        void MakeSky()
        {
            var m = new MeshLists(); const int n = 24; float[] up = { -60, 14, 110, 330 }, wide = { 380, 380, 370, 20 }; Color32[] c = { Config.Haze, Config.Haze, Config.SkyLow, Config.SkyHigh };
            for (int r = 0; r < 4; r++) for (int i = 0; i <= n; i++) { double a = i * Math.PI * 2 / n; m.Vert(Math.Cos(a) * wide[r], Math.Sin(a) * wide[r], up[r], 0, 0, (uint)c[r].r << 24 | (uint)c[r].g << 16 | (uint)c[r].b << 8 | 255); }
            for (int r = 0; r < 3; r++) for (int i = 0; i < n; i++) { int a = r * (n + 1) + i; m.Quad(a, a + 1, a + n + 2, a + n + 1); }
            sky = Art.Show(transform, "Sky", Art.ToMesh(m), Art.Flat(""), -200).transform;
        }

        void LateUpdate()
        {
            var c = Camera.main; if (!c || !sky) return; var p = c.transform.position; sky.position = new Vector3(p.x, p.y, 0);
            foreach (var s in signs)
            {   // always readable, whichever way you come
                float d = Vector3.Distance(p, s.T.position); bool on = d < 130; if (s.T.gameObject.activeSelf != on) s.T.gameObject.SetActive(on); if (!on) continue;
                s.T.rotation = c.transform.rotation; int order = 600 - (int)(d * 4); s.Back.sortingOrder = order; s.NameDraw.sortingOrder = order + 1; float a = Mathf.Clamp01((130 - d) / 40); s.Back.color = s.Name.color = new Color(1, 1, 1, a);
            }
            // build the nearest unbuilt block of trees and people, one each frame
            long best = 0; double near = 480; foreach (var k in waiting.Keys) { Models.Middle(k, out var x, out var y); double d = Math.Sqrt((x - p.x) * (x - p.x) + (y + p.y) * (y + p.y)); if (d < near) { near = d; best = k; } }
            if (near < 480) { var m = new MeshLists(); foreach (var make in waiting[best]) make(m); waiting.Remove(best); if (m.Count > 0) Art.Show(street, "Block", Art.ToMesh(m), Art.Special("Building"), 0); }
            sea.mainTextureOffset = new Vector2(Mathf.Sin(Time.time * 0.3f) * 0.08f, Time.time * 0.02f);
        }
    }
}
