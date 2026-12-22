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

        public static Mesh ToMesh(MeshLists l)
        {
            int n = l.Count; var p = new Vector3[n]; var u = new Vector2[n]; var c = new Color32[n];
            for (int i = 0; i < n; i++) { p[i] = new Vector3(l.Pos[3 * i], l.Pos[3 * i + 1], l.Pos[3 * i + 2]); u[i] = new Vector2(l.Uv[2 * i], l.Uv[2 * i + 1]); c[i] = new Color32(l.Col[4 * i], l.Col[4 * i + 1], l.Col[4 * i + 2], l.Col[4 * i + 3]); }
            var m = new Mesh { indexFormat = n > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16, vertices = p, uv = u, colors32 = c };
            m.SetTriangles(l.Tri, 0); m.RecalculateBounds(); m.UploadMeshData(true); return m;
        }
        public static MeshRenderer Show(Transform parent, string name, Mesh mesh, Material mat, int order, int layer = 0)
        {
            var g = new GameObject(name) { layer = layer }; g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.sortingOrder = order; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false; return r;
        }
        public static SpriteRenderer Stamp(Transform parent, string sprite, int order, Color? colour = null)
        {
            var g = new GameObject(sprite); g.transform.SetParent(parent, false); var r = g.AddComponent<SpriteRenderer>(); r.sprite = Get(sprite); r.sortingOrder = order; if (colour.HasValue) r.color = colour.Value; return r;
        }
        /// <summary>Game position (y south) to Unity position (y up).</summary>
        public static Vector3 At(double x, double y, float height = 0) => new Vector3((float)x, (float)-y, -height);
        public static Quaternion Facing(double hx, double hy) => Quaternion.Euler(0, 0, Mathf.Atan2((float)-hy, (float)hx) * Mathf.Rad2Deg - 90);
    }
}
