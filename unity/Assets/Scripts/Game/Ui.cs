using System;
using UnityEngine;
using UnityEngine.UI;

namespace Darace
{
    /// <summary>Tiny helpers for building the interface in code. Positions are from an anchor point, in a 1080 x 1920 space.</summary>
    public static class Ui
    {
        public static RectTransform Box(Transform parent, string name, Vector2 anchor, float x, float y, float w, float h)
        {
            var g = new GameObject(name, typeof(RectTransform)) { layer = parent.gameObject.layer }; var r = (RectTransform)g.transform; r.SetParent(parent, false); r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h); return r;
        }
        public static RectTransform Fill(Transform parent, string name)
        {
            var r = Box(parent, name, Vector2.one / 2, 0, 0, 0, 0); r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = r.offsetMax = Vector2.zero; return r;
        }
        public static Image Paint(RectTransform r, Color c, string sprite = "ui_panel", bool blocks = true)
        {
            var i = r.gameObject.AddComponent<Image>(); i.color = c; i.raycastTarget = blocks; if (sprite == null) return i;
            if (sprite == "ui_panel" || sprite == "ui_button") { i.sprite = Art.Sliced(sprite, 26); i.type = Image.Type.Sliced; } else { i.sprite = Art.Get(sprite); i.preserveAspect = true; }
            return i;
        }
        public static Image Panel(Transform p, Vector2 anchor, float x, float y, float w, float h, Color c) => Paint(Box(p, "Panel", anchor, x, y, w, h), c);
        public static Image Picture(Transform p, string sprite, Vector2 anchor, float x, float y, float w, float h) => Paint(Box(p, sprite, anchor, x, y, w, h), Color.white, sprite, false);

        public static Text Label(Transform p, string s, int size, Color c, Vector2 anchor, float x, float y, float w, float h, TextAnchor align = TextAnchor.MiddleCenter, Font font = null)
        {
            var t = Box(p, "Text", anchor, x, y, w, h).gameObject.AddComponent<Text>(); t.font = font ? font : Art.Bold; t.text = s; t.fontSize = size; t.color = c; t.alignment = align; t.raycastTarget = false; t.supportRichText = false;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 18; t.resizeTextMaxSize = size; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate; return t;
        }
        public static Button Click(RectTransform r, Action go) { var b = r.gameObject.AddComponent<Button>(); b.onClick.AddListener(() => go()); return b; }
        public static Button Button(Transform p, string s, int size, Color back, Color ink, Vector2 anchor, float x, float y, float w, float h, Action go)
        {
            var r = Box(p, s, anchor, x, y, w, h); Paint(r, back, "ui_button"); Label(r, s, size, ink, Vector2.one / 2, 0, h * 0.04f, w - 40, h - 20, TextAnchor.MiddleCenter, Art.Display); return Click(r, go);
        }
        public static void Shadow(Text t) { var s = t.gameObject.AddComponent<Outline>(); s.effectColor = new Color(0.08f, 0.09f, 0.17f, 0.9f); s.effectDistance = new Vector2(3, -3); }
    }
}
