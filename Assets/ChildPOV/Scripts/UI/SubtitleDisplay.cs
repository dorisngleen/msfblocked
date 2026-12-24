using UnityEngine;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// Subtitles at the bottom of the view: a soft dark rounded panel with the speaker's name on top in their colour
    /// (Mummy coral, Daddy blue, Me yellow) and at most two lines of text. If the speaker is out of view,
    /// a small arrow beside the name points to them. The child's thoughts have no panel: yellow italics.
    /// Muffled lines (heard through a wall) are dimmer and say so.
    /// </summary>
    public class SubtitleDisplay : MonoBehaviour
    {
        public Text label;
        public Image background;

        [Header("Names and colours")]
        public string daddyName = "Daddy";
        public string mommyName = "Mummy";
        public string childName = "Me";
        public Color daddyColor = new Color(0.47f, 0.72f, 1f);
        public Color mommyColor = new Color(1f, 0.55f, 0.48f);
        public Color childColor = new Color(1f, 0.85f, 0.4f);
        public Color narratorColor = Color.white;
        public Color panelColor = new Color(0.06f, 0.06f, 0.08f, 0.82f);

        [Header("Layout")]
        [Tooltip("Text size of the lines.")]
        public int textSize = 40;
        [Tooltip("Widest the panel gets, in canvas units.")]
        public float maxWidth = 900f;
        [Tooltip("When the speaker is more than this many degrees from the middle of your view, an arrow points to them.")]
        public float arrowAngle = 35f;

        Text _name;
        Image _arrow;
        Outline _thoughtOutline;
        Transform _speaker;
        Camera _cam;
        bool _built;

        void Awake() { Build(); Hide(); }

        void Build()
        {
            if (_built || label == null) return;
            _built = true;
            var parent = label.transform.parent;
            if (background)
            {
                background.sprite = UIKit.Rounded; background.type = Image.Type.Sliced; background.pixelsPerUnitMultiplier = 1.4f;
                var b = background.rectTransform; b.anchorMin = b.anchorMax = new Vector2(0.5f, 0.5f); b.pivot = new Vector2(0.5f, 0.5f);
            }
            var l = label.rectTransform; l.anchorMin = l.anchorMax = new Vector2(0.5f, 0.5f); l.pivot = new Vector2(0.5f, 1f);
            label.resizeTextForBestFit = false;
            label.horizontalOverflow = HorizontalWrapMode.Wrap; label.verticalOverflow = VerticalWrapMode.Overflow;
            label.alignment = TextAnchor.UpperCenter; label.lineSpacing = 1.05f;
            _name = UIKit.Label("Speaker Name", parent, UIKit.Bold, 30, Color.white, TextAnchor.MiddleCenter, new Vector2(maxWidth, 40), Vector2.zero);
            _name.horizontalOverflow = HorizontalWrapMode.Overflow;
            _arrow = UIKit.Panel("Arrow (speaker out of view)", parent, UIKit.Triangle, Color.white, new Vector2(30, 30), Vector2.zero);
            _thoughtOutline = label.gameObject.GetComponent<Outline>() ?? label.gameObject.AddComponent<Outline>();
            _thoughtOutline.effectColor = new Color(0, 0, 0, 0.85f); _thoughtOutline.effectDistance = new Vector2(2.5f, -2.5f);
            _thoughtOutline.enabled = false;
            UIOnTop.Apply(label);
        }

        public string NameFor(Speaker who) => who switch { Speaker.Daddy => daddyName, Speaker.Mommy => mommyName, Speaker.Child => childName, _ => "" };
        public Color ColorFor(Speaker who) => who switch { Speaker.Daddy => daddyColor, Speaker.Mommy => mommyColor, Speaker.Child => childColor, _ => narratorColor };

        /// <summary>Show a line. speakerAt: where the speaker is (for the arrow). thought: inside the child's head.</summary>
        public void Show(Speaker who, string text, Transform speakerAt = null, bool thought = false, bool muffled = false)
        {
            if (label == null) return;
            Build();
            _speaker = thought ? null : speakerAt;
            label.text = text;
            label.fontSize = textSize;
            bool named = !thought && who != Speaker.Narrator;
            if (thought)
            {
                label.font = UIKit.Italic; label.color = childColor; label.fontSize = textSize + 2;
                _thoughtOutline.enabled = true;
            }
            else
            {
                label.font = UIKit.Regular;
                label.color = muffled ? new Color(0.85f, 0.85f, 0.85f, 0.75f) : Color.white;
                _thoughtOutline.enabled = false;
            }
            _name.text = named ? NameFor(who).ToUpperInvariant() + (muffled ? "  ·  through the wall" : "") : "";
            _name.color = ColorFor(who);
            _name.enabled = named;
            if (background) { background.color = panelColor; background.enabled = !thought; }
            label.enabled = true;
            Layout(named);
            _arrow.enabled = false;
            LateUpdate();
        }

        void Layout(bool named)
        {
            const float pad = 22f, gap = 6f;
            var l = label.rectTransform;
            l.sizeDelta = new Vector2(maxWidth - 2 * pad, 10);
            float textW = Mathf.Min(label.preferredWidth, maxWidth - 2 * pad);
            float textH = label.preferredHeight;
            float nameH = named ? 36f : 0f;
            float w = Mathf.Max(textW, named ? _name.preferredWidth + 60 : 0) + 2 * pad + 20;
            float h = pad + nameH + (named ? gap : 0) + textH + pad;
            if (background) background.rectTransform.sizeDelta = new Vector2(Mathf.Min(w, maxWidth), h);
            float top = h * 0.5f;
            _name.rectTransform.anchoredPosition = new Vector2(0, top - pad - nameH * 0.5f + 2);
            l.anchoredPosition = new Vector2(0, top - pad - nameH - (named ? gap : 0));
        }

        void LateUpdate()
        {
            if (_arrow == null || !label || !label.enabled || _speaker == null || !_speaker.gameObject.activeInHierarchy) { if (_arrow) _arrow.enabled = false; return; }
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            Vector3 local = _cam.transform.InverseTransformPoint(_speaker.position + Vector3.up * 1.4f);
            float angle = Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg;
            bool off = Mathf.Abs(angle) > arrowAngle;
            _arrow.enabled = off;
            if (!off) return;
            bool right = angle > 0;
            float half = _name.enabled ? _name.preferredWidth * 0.5f + 34f : 60f;
            var a = _arrow.rectTransform;
            a.anchoredPosition = new Vector2(right ? half : -half, _name.rectTransform.anchoredPosition.y);
            a.localRotation = Quaternion.Euler(0, 0, right ? -90f : 90f);
            var c = _name.enabled ? _name.color : Color.white;
            c.a = 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(Time.time * 4f));
            _arrow.color = c;
        }

        Text _aside; float _asideUntil;

        /// <summary>A little thought of the child's above the subtitles, for a few seconds (e.g. when covering their ears).</summary>
        public void ShowAside(string text, float seconds)
        {
            Build();
            if (_aside == null && label)
            {
                _aside = UIKit.Label("Aside Thought", label.transform.parent, UIKit.Italic, textSize, childColor, TextAnchor.MiddleCenter, new Vector2(maxWidth, 60), new Vector2(0, 190));
                var o = _aside.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.85f); o.effectDistance = new Vector2(2.5f, -2.5f);
                UIOnTop.Apply(label);
            }
            if (_aside == null) return;
            _aside.text = text; _aside.color = childColor; _aside.enabled = true;
            _asideUntil = Time.time + seconds;
        }

        void Update()
        {
            if (_aside && _aside.enabled)
            {
                float left = _asideUntil - Time.time;
                var c = _aside.color; c.a = Mathf.Clamp01(left / 0.5f); _aside.color = c;
                if (left <= 0f) _aside.enabled = false;
            }
        }

        public void Hide()
        {
            if (label) label.enabled = false;
            if (background) background.enabled = false;
            if (_name) _name.enabled = false;
            if (_arrow) _arrow.enabled = false;
            _speaker = null;
        }
    }
}
