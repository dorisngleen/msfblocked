using UnityEngine;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// Shared look for the on-screen pieces built in code: fonts (Resources/Fonts), crayon pictures (Resources/UI),
    /// a soft rounded panel and small helpers to make canvases, text and pictures.
    /// </summary>
    public static class UIKit
    {
        /// <summary>The component if it's there, otherwise a new one. (Not `GetComponent() ?? AddComponent()`: Unity's missing-component placeholder isn't C# null, so ?? never adds it.)</summary>
        public static T GetOrAdd<T>(GameObject go) where T : Component
        {
            return go.TryGetComponent<T>(out var c) ? c : go.AddComponent<T>();
        }

        static Font _regular, _bold, _italic, _hand;
        public static Font Regular => _regular ? _regular : (_regular = LoadFont("Fonts/AtkinsonHyperlegible-Regular"));
        public static Font Bold => _bold ? _bold : (_bold = LoadFont("Fonts/AtkinsonHyperlegible-Bold"));
        public static Font Italic => _italic ? _italic : (_italic = LoadFont("Fonts/AtkinsonHyperlegible-Italic"));
        /// <summary>Handwriting, for the choice cards and the memory's opening words.</summary>
        public static Font Hand => _hand ? _hand : (_hand = LoadFont("Fonts/PatrickHand-Regular"));

        static Font LoadFont(string path)
        {
            var f = Resources.Load<Font>(path);
            return f ? f : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        }

        public static Texture2D Picture(string name) => Resources.Load<Texture2D>("UI/" + name);

        static Sprite _rounded, _triangle;

        /// <summary>A white rounded rectangle that stretches (9-sliced) to any size.</summary>
        public static Sprite Rounded
        {
            get
            {
                if (_rounded) return _rounded;
                const int s = 96, r = 40;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Rounded" };
                var px = new Color32[s * s];
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float cx = Mathf.Clamp(x + 0.5f, r, s - r), cy = Mathf.Clamp(y + 0.5f, r, s - r);
                        float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(cx, cy));
                        byte a = (byte)(Mathf.Clamp01(r - d + 0.5f) * 255);
                        px[y * s + x] = new Color32(255, 255, 255, a);
                    }
                tex.SetPixels32(px); tex.Apply();
                _rounded = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
                return _rounded;
            }
        }

        /// <summary>A white triangle pointing up (turn it to point at someone).</summary>
        public static Sprite Triangle
        {
            get
            {
                if (_triangle) return _triangle;
                const int s = 64;
                var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Triangle" };
                var px = new Color32[s * s];
                for (int y = 0; y < s; y++)
                    for (int x = 0; x < s; x++)
                    {
                        float half = (s - 1 - y) * 0.5f;   // wide at the bottom, a point at the top
                        float d = half - Mathf.Abs(x + 0.5f - s * 0.5f);
                        px[y * s + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(d) * (y > 4 ? 255 : 0)));
                    }
                tex.SetPixels32(px); tex.Apply();
                _triangle = Sprite.Create(tex, new Rect(0, 0, s, s), new Vector2(0.5f, 0.5f), 100);
                return _triangle;
            }
        }

        /// <summary>A world-space canvas parented to the camera (or anything), sized in canvas units.</summary>
        public static Canvas MakeCanvas(string name, Transform parent, Vector3 localPos, Vector2 size, float scale, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var c = go.AddComponent<Canvas>();
            c.renderMode = RenderMode.WorldSpace;
            c.sortingOrder = order;
            var rt = (RectTransform)go.transform;
            rt.sizeDelta = size;
            rt.localPosition = localPos;
            rt.localRotation = Quaternion.identity;
            rt.localScale = Vector3.one * scale;
            return c;
        }

        public static RectTransform Rect(string name, Transform parent, Vector2 size, Vector2 pos)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = size; rt.anchoredPosition = pos;
            return rt;
        }

        public static Text Label(string name, Transform parent, Font font, int size, Color color, TextAnchor align, Vector2 box, Vector2 pos)
        {
            var t = Rect(name, parent, box, pos).gameObject.AddComponent<Text>();
            t.font = font; t.fontSize = size; t.color = color; t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.raycastTarget = false; t.supportRichText = true;
            return t;
        }

        public static Image Panel(string name, Transform parent, Sprite sprite, Color color, Vector2 size, Vector2 pos, bool sliced = false)
        {
            var i = Rect(name, parent, size, pos).gameObject.AddComponent<Image>();
            i.sprite = sprite; i.color = color; i.raycastTarget = false;
            if (sliced) i.type = Image.Type.Sliced;
            return i;
        }

        public static RawImage Picture(string name, Transform parent, Texture tex, Vector2 size, Vector2 pos)
        {
            var i = Rect(name, parent, size, pos).gameObject.AddComponent<RawImage>();
            i.texture = tex; i.raycastTarget = false;
            return i;
        }
    }
}
