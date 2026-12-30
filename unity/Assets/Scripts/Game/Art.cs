using System.Collections.Generic;
using Darace.Sim;
using UnityEngine;

namespace Darace
{
    /// <summary>Loads sprites by file name from Resources/Sprites. Replace a PNG and the game uses yours.</summary>
    public static class Art
    {
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Material> materials = new Dictionary<string, Material>();
        static Font display, text, bold;
        public static Font Display => display ? display : display = Resources.Load<Font>("Fonts/Bungee");
        public static Font Text => text ? text : text = Resources.Load<Font>("Fonts/BarlowCondensed-Medium");
        public static Font Bold => bold ? bold : bold = Resources.Load<Font>("Fonts/BarlowCondensed-Bold");

        public static Sprite Get(string name)
        {
            if (sprites.TryGetValue(name, out var s) && s) return s;
            s = Resources.Load<Sprite>("Sprites/" + name);
            if (!s)
            {   // imported as a plain texture: still usable
                var t = Resources.Load<Texture2D>("Sprites/" + name); if (!t) { Debug.LogError("Missing sprite " + name); t = Texture2D.whiteTexture; }
                s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one / 2, 64);
            }
            return sprites[name] = s;
        }
        public static Sprite Sliced(string name, float border)
        {
            string k = name + "#"; if (sprites.TryGetValue(k, out var s) && s) return s; var t = Get(name).texture;
            return sprites[k] = Sprite.Create(t, new Rect(0, 0, t.width, t.height), Vector2.one / 2, 64, 0, SpriteMeshType.FullRect, Vector4.one * border);
        }
        public static Material Flat(string texture)
        {
            if (materials.TryGetValue(texture, out var m) && m) return m;
            var sh = Shader.Find("Sprites/Default"); if (!sh) { var probe = new GameObject("probe").AddComponent<SpriteRenderer>(); sh = probe.sharedMaterial.shader; Object.Destroy(probe.gameObject); }
            m = new Material(sh); if (texture != "") { var t = Resources.Load<Texture2D>("Sprites/" + texture); if (t) m.mainTexture = t; }
            return materials[texture] = m;
        }

        /// <summary>In the town of the painted trial street some surfaces have a calmer picture, with a 2 behind its name.</summary>
        public static bool Painted; static string Calm(string name) => Painted && (name == "leaves" || name == "road" || name == "slabs" || name == "tiles" || name == "soil" || name == "grass") ? name + "2" : name;
        /// <summary>One of the shaders in Resources/Shaders, with a picture from Resources/Sprites if named.</summary>
        public static Material Special(string shader, string texture = "")
        {
            string k = shader + "/" + texture; if (materials.TryGetValue(k, out var m) && m) return m; m = new Material(Resources.Load<Shader>("Shaders/" + shader)); if (texture != "") m.mainTexture = Resources.Load<Texture2D>("Sprites/" + texture); return materials[k] = m;
        }
        /// <summary>What solid things are made of: a photo surface from Resources/Surfaces, or "paint" for plain coloured things, "leaves", or "model daladala" for a picture made for one model.</summary>
        public static Material Surface(string name)
        {
            name = Calm(name); string k = "surface " + name; if (materials.TryGetValue(k, out var m) && m) return m; if (name == "contact") return materials[k] = new Material(Resources.Load<Shader>("Shaders/Contact")) { renderQueue = 1989 }; if (name == "grime") return materials[k] = new Material(Resources.Load<Shader>("Shaders/Grime")) { mainTexture = Resources.Load<Texture2D>("Surfaces/grime") }; if (name == "shaft") return materials[k] = new Material(Resources.Load<Shader>("Shaders/Shaft")); if (name == "glow" || name == "pool") { m = new Material(Resources.Load<Shader>("Shaders/Glow")); m.SetFloat("_From", name == "pool" ? 2 : 1); return materials[k] = m; } m = new Material(Resources.Load<Shader>("Shaders/" + (name == "paint" || name == "statue" ? "Paint" : name.StartsWith("leaves") ? "Leaves" : name == "people" || name == "peoplefar" || name == "folk" ? "People" : "Town")));
            if (name == "folk") { Dress(m, "people"); m.SetFloat("_Still", 1); return materials[k] = m; } // people who stay where they are
            if (name.StartsWith("model ")) { string of = name.Substring(6); Dress(m, Models.Picture(of), "Models/"); Forked(m, of); } else if (name != "paint" && name != "statue") Dress(m, name); if (name.StartsWith("flats_") || name == "glass" || name == "panes2" || name == "houses" || name == "housesfar" || name == "stationsfar" || name == "stops" || name == "oldstation" || name == "sgr" || name == "tazara" || name == "magufuli" || name == "mwenge") m.SetFloat("_Lit", 1); else if (name == "shops") m.SetFloat("_Lit", 2); else if (name == "ads" || name == "signs") m.SetFloat("_Lit", 3); else if (name == "stock") m.SetFloat("_Lit", 4); if (!name.StartsWith("model ") && m.HasProperty("_Corners")) m.SetFloat("_Corners", 1); return materials[k] = m;
        }
        /// <summary>A flat layer on the ground. Later ones cover earlier ones.</summary>
        public static Material Layer(int place, string name, Color tint, string shader = "Layer")
        {
            var m = new Material(Resources.Load<Shader>("Shaders/" + shader)) { renderQueue = 1980 + place }; if (shader == "Layer") m.SetColor("_Tint", tint); if (name == "pothole") { m.mainTexture = Resources.Load<Texture2D>("Sprites/pothole"); m.SetFloat("_Mix", 0); } else if (name != "") Dress(m, Calm(name)); if (name.StartsWith("slabs")) m.SetFloat("_Mix", 0.1f); if (shader == "Earth") m.SetTexture("_Bare", Resources.Load<Texture2D>("Surfaces/" + Calm(name == "grass" ? "soil" : name))); return m;
        }
        /// <summary>Pictures of landmarks that were fetched while the game runs: colour and roughness.</summary>
        static readonly Dictionary<string, (Texture2D, Texture2D)> arrived = new Dictionary<string, (Texture2D, Texture2D)>();
        public static void Arrive(string name, Texture2D colour, Texture2D rough) => arrived[name] = (colour, rough);
        public static void Leave(string name) { if (!arrived.TryGetValue(name, out var t)) return; arrived.Remove(name); if (materials.TryGetValue("surface " + name, out var m)) { materials.Remove("surface " + name); Object.Destroy(m); } Object.Destroy(t.Item1); Object.Destroy(t.Item2); }
        static void Dress(Material m, string name, string folder = "Surfaces/") { if (folder == "Surfaces/" && arrived.TryGetValue(name, out var come)) { m.mainTexture = come.Item1; if (m.HasProperty("_Detail")) m.SetTexture("_Detail", come.Item2); if (m.HasProperty("_Relief")) m.SetFloat("_Relief", Relief(name)); return; } m.mainTexture = Resources.Load<Texture2D>(folder + name); if (!m.mainTexture) Debug.LogError("Missing surface " + name); var d = Resources.Load<Texture2D>(folder + name + "_m"); if (!d && m.HasProperty("_Detail")) d = Resources.Load<Texture2D>("Surfaces/ads_m"); if (d) m.SetTexture("_Detail", d); if (folder == "Surfaces/" && m.HasProperty("_Relief")) m.SetFloat("_Relief", Relief(name)); } // no second picture: flat and matt, because Unity's own empty one would count as half metal
        /// <summary>How deep a surface is, as a part of its picture's width; 0: its second picture holds bare metal instead of heights. tools/textures/build.py relief prints these.</summary>
        static float Relief(string name) { switch (name) { case "iron": case "rust": case "warehouse": return 0; case "ads": case "concrete": return 0.0005f; case "road": return 0.0008f; case "stock": return 0.0025f; case "kit": return 0.003f; case "signs": return 0.0035f; case "slabs": return 0.005f; case "glass": return 0.0077f; case "grass": return 0.0078f; case "soil": return 0.0079f; case "container": return 0.0089f; case "flats_white": return 0.0137f; case "tiles": return 0.0158f; case "bark": return 0.0187f; case "arches": return 0.0234f; case "shops": return 0.0238f; case "flats_teal": return 0.0254f; case "flats_clay": return 0.0255f; case "flats_cream": return 0.0271f; default: return 0.004f; } }
        static readonly Dictionary<string, Mesh> models = new Dictionary<string, Mesh>();
        static Art() { Models.Load = name => Resources.Load<TextAsset>("Models/" + name).bytes; }
        public static Mesh Model(string name) => models.TryGetValue(name, out var m) && m ? m : models[name] = ToMesh(Models.Vehicle(name));
        /// <summary>Turns something into one of the vehicles: its shape and its picture.</summary>
        public static void Wear(MeshFilter f, string name) { var m = Model(name); if (f.sharedMesh == m) return; f.sharedMesh = m; f.GetComponent<MeshRenderer>().sharedMaterial = Surface("model " + name); }
        /// <summary>Tells a vehicle's material about the line its bars turn about.</summary>
        static void Forked(Material m, string name) { var f = Models.Fit(name)?.Fork; if (f != null) m.SetVector("_Fork", new Vector4((float)f[0], (float)f[1], (float)f[2], (float)f[3])); }
        /// <summary>The see-through version of a vehicle's picture.</summary>
        public static Material Ghost(string name) { string k = "ghost " + name; if (materials.TryGetValue(k, out var m) && m) return m; m = new Material(Resources.Load<Shader>("Shaders/Ghost")) { mainTexture = Resources.Load<Texture2D>("Models/" + Models.Picture(name)) }; Forked(m, name); return materials[k] = m; }
        static bool fontWatched;
        /// <summary>Words standing in the town, e.g. a street name.</summary>
        public static TextMesh Words(Transform parent, string text, float size, Color colour, int order, TextAnchor anchor = TextAnchor.MiddleCenter)
        {
            var mat = Special("Words"); mat.mainTexture = Bold.material.mainTexture; if (!fontWatched) { fontWatched = true; Font.textureRebuilt += f => { if (f == Bold) Special("Words").mainTexture = f.material.mainTexture; }; }
            var t = new GameObject("Words").AddComponent<TextMesh>(); t.transform.SetParent(parent, false); t.font = Bold; t.text = text; t.fontSize = 56; t.characterSize = size; t.anchor = anchor; t.color = colour; var r = t.GetComponent<MeshRenderer>(); r.sharedMaterial = mat; r.sortingOrder = order; return t;
        }

        public static Mesh ToMesh(MeshLists l)
        {
            int n = l.Count; var p = new Vector3[n]; var u = new Vector2[n]; var c = new Color32[n];
            for (int i = 0; i < n; i++) { p[i] = new Vector3(l.Pos[3 * i], l.Pos[3 * i + 1], l.Pos[3 * i + 2]); u[i] = new Vector2(l.Uv[2 * i], l.Uv[2 * i + 1]); c[i] = new Color32(l.Col[4 * i], l.Col[4 * i + 1], l.Col[4 * i + 2], l.Col[4 * i + 3]); }
            var m = new Mesh { indexFormat = n > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16, vertices = p, uv = u, colors32 = c };
            m.SetTriangles(l.Tri, 0); if (l.Turn.Count == 4 * n) { var w = new List<Vector4>(n); for (int i = 0; i < n; i++) w.Add(new Vector4(l.Turn[4 * i], l.Turn[4 * i + 1], l.Turn[4 * i + 2], l.Turn[4 * i + 3])); m.SetUVs(1, w); }
            if (l.Nrm.Count == 3 * n) { var q = new Vector3[n]; for (int i = 0; i < n; i++) q[i] = new Vector3(l.Nrm[3 * i], l.Nrm[3 * i + 1], l.Nrm[3 * i + 2]); m.normals = q; } else m.RecalculateNormals();
            m.RecalculateBounds(); m.UploadMeshData(true); return m;
        }
        public static MeshRenderer Show(Transform parent, string name, Mesh mesh, Material mat, int order, int layer = 0)
        {
            var g = new GameObject(name) { layer = layer }; g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.sortingOrder = order; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return r;
        }
        /// <summary>A solid thing that throws a shadow and has shadows fall on it.</summary>
        public static MeshRenderer Solid(Transform parent, string name, Mesh mesh, Material mat)
        { var r = Show(parent, name, mesh, mat, 0); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On; r.receiveShadows = true; return r; }
        public static SpriteRenderer Stamp(Transform parent, string sprite, int order, Color? colour = null)
        {
            var g = new GameObject(sprite); g.transform.SetParent(parent, false); var r = g.AddComponent<SpriteRenderer>(); r.sprite = Get(sprite); r.sortingOrder = order; if (colour.HasValue) r.color = colour.Value; return r;
        }
        /// <summary>Game position (y south) to Unity position (y up).</summary>
        public static Vector3 At(double x, double y, float height = 0) => new Vector3((float)x, (float)-y, -height);
        /// <summary>Straight up, away from the ground.</summary>
        public static readonly Vector3 Up = new Vector3(0, 0, -1);
        /// <summary>Turns an upright board so that people travelling along (hx, hy) can read it.</summary>
        public static Quaternion Board(double hx, double hy) => Quaternion.LookRotation(new Vector3((float)hx, (float)-hy, 0), Up);
        /// <summary>Tilts something that stands facing d (Unity directions) with the slope: along is how steep it climbs forwards, across to its right.</summary>
        public static Quaternion Slope(Vector2 d, float along, float across) => Quaternion.FromToRotation(Up, new Vector3(-(along * d.x + across * d.y), -(along * d.y - across * d.x), -1));
        public static Quaternion Facing(double hx, double hy) => Quaternion.Euler(0, 0, Mathf.Atan2((float)-hy, (float)hx) * Mathf.Rad2Deg - 90);
    }
}
