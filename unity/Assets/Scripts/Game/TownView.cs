using System;
using Darace.Sim;
using UnityEngine;

namespace Darace
{
    /// <summary>Puts the whole town on screen: ground, sea, roads, buildings, trees, police posts.</summary>
    public class TownView : MonoBehaviour
    {
        public const int MapLayer = 8;      // only the corner-map camera draws this layer
        Material sea; readonly System.Collections.Generic.List<Transform> signs = new System.Collections.Generic.List<Transform>();

        public void Build(World w)
        {
            var g = new MeshLists(); const float s = 9000; // one big sheet of ground
            g.Quad(g.Vert(-s, -s, 0, -s / 8, -s / 8, 0xFFFFFFFF), g.Vert(s, -s, 0, s / 8, -s / 8, 0xFFFFFFFF), g.Vert(s, s, 0, s / 8, s / 8, 0xFFFFFFFF), g.Vert(-s, s, 0, -s / 8, s / 8, 0xFFFFFFFF));
            Add("Ground", g, "ground", -100); sea = Art.Flat("water"); Add("Sea", MapMesh.Water(w), "water", -95);
            Add("Kerbs", MapMesh.Roads(w, 1.5, MapMesh.Kerb), "", -90); Add("Roads", MapMesh.Roads(w, 0, MapMesh.Tarmac), "asphalt", -80); Add("Markings", MapMesh.Markings(w), "", -70);
            Add("Potholes", MapMesh.Holes(w), "pothole", -65); Add("Building shadows", MapMesh.BuildingShadows(w), "", -60);
            string[] plants = { "tree_mango", "tree_palm", "umbrella_red", "umbrella_blue", "boat" };
            for (int i = 0; i < plants.Length; i++) { if (i < 4) Add(plants[i] + " shadows", MapMesh.Plants(w, i, true), "shadow", -60); Add(plants[i], MapMesh.Plants(w, i, false), plants[i], i == 4 ? -94 : 10); }

            var shader = Resources.Load<Shader>("Shaders/Building"); var mat = new Material(shader) { mainTexture = Resources.Load<Texture2D>("Sprites/buildings") };
            var town = new GameObject("Buildings").transform; town.SetParent(transform, false); foreach (var k in MapMesh.Buildings(w)) Art.Show(town, "Block", Art.ToMesh(k.Value), mat, 0);

            Art.Show(transform, "Corner map roads", Art.ToMesh(MapMesh.Roads(w, 1.5, r => r.Class == "service" ? 0xFFFFFF60u : 0xFFFFFFFFu)), Art.Flat(""), 0, MapLayer);
            var blue = new MeshLists(); { var m = MapMesh.Water(w); blue = m; for (int i = 0; i < blue.Col.Count; i += 4) { blue.Col[i] = 40; blue.Col[i + 1] = 150; blue.Col[i + 2] = 170; } } Art.Show(transform, "Corner map sea", Art.ToMesh(blue), Art.Flat(""), -1, MapLayer);

            foreach (var z in w.Police)
            {
                double nx = -z.Ty, ny = z.Tx; Put("police_car", z.X - nx * 6.6 + z.Tx * 5, z.Y - ny * 6.6 + z.Ty * 5, z.Tx, z.Ty, 1); Put("officer", z.X - nx * 5.2, z.Y - ny * 5.2, -z.Tx, -z.Ty, 1.7f); Put("officer", z.X - nx * 5.6 - z.Tx * 3, z.Y - ny * 5.6 - z.Ty * 3, -z.Tx, -z.Ty, 1.7f);
                for (int i = 0; i < 4; i++) Put("cone", z.X - nx * 4.4 + z.Tx * (i * 3 - 4), z.Y - ny * 4.4 + z.Ty * (i * 3 - 4), z.Tx, z.Ty, 0.8f);
                Put("sign_50", z.X - nx * 6.4 - z.Tx * 55, z.Y - ny * 6.4 - z.Ty * 55, z.Tx, z.Ty, 0.9f, 3);
            }
            // street names on the corners, the way people remember turns
            foreach (var g2 in w.Data.signs)
            {
                var t = new GameObject("Sign " + g2.n); t.transform.SetParent(transform, false); t.transform.localPosition = Art.At(g2.x / 10.0, g2.y / 10.0, 2.2f);
                var back = Art.Stamp(t.transform, "sign_street", 12); back.transform.localScale = new Vector3(0.3f + g2.n.Length * 0.135f, 1, 1); signs.Add(t.transform);
                var txt = new GameObject("Name").AddComponent<TextMesh>(); txt.transform.SetParent(t.transform, false); txt.font = Art.Bold; txt.text = g2.n; txt.fontSize = 48; txt.characterSize = 0.26f; txt.anchor = TextAnchor.MiddleCenter; txt.color = Color.white; var mr = txt.GetComponent<MeshRenderer>(); mr.sharedMaterial = Art.Bold.material; mr.sortingOrder = 13;
            }
            foreach (var l in w.Data.landmarks) Put(l.n, l.x / 10.0, l.y / 10.0, 0, -1, 1, 3, 11);
            foreach (var r in w.Routes) { r.Ways[0].Line.Sample(r.Ways[0].Line.Length, out var x, out var y, out var tx, out var ty); Put("finish", x, y, tx, ty, 1, 0, -64); }
        }
        void Add(string name, MeshLists m, string tex, int order) { if (m.Count > 0) Art.Show(transform, name, Art.ToMesh(m), Art.Flat(tex), order); }
        void Put(string sprite, double x, double y, double hx, double hy, float scale, float height = 0, int order = 4)
        { var r = Art.Stamp(transform, sprite, order); r.transform.localPosition = Art.At(x, y, height); r.transform.localRotation = Art.Facing(hx, hy); r.transform.localScale = Vector3.one * scale; }
        void LateUpdate() { var c = Camera.main; if (c) foreach (var s in signs) s.rotation = c.transform.rotation; } // always readable, whichever way you come
        void Update() { if (sea) sea.mainTextureOffset = new Vector2(Mathf.Sin(Time.time * 0.3f) * 0.08f, Time.time * 0.02f); }
    }
}
