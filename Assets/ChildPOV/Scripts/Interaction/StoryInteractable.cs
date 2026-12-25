using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// Something the player can use: look at it (keyboard) or point at it (VR) and press E / the trigger.
    /// Needs a collider. A beat set to "Player Interacts" waits until this has been used.
    /// While it can be used a soft ring pulses on the surface around it (brighter when looked at) and a small round
    /// marker with an arrow bobs above it. Nothing is drawn over the object itself.
    /// </summary>
    public class StoryInteractable : MonoBehaviour
    {
        [Tooltip("Shown on screen when the player looks at it, e.g. 'Pick up the old shoes'.")]
        public string prompt = "Interact";
        [Tooltip("Pick it up into the player's hand (needs a StoryProp on the same object).")]
        public bool holdWhenUsed = false;
        [Tooltip("Can be used more than once.")]
        public bool reusable = false;
        [Tooltip("Only usable during a beat that has it as its Interact Target. Off = usable whenever it's in reach.")]
        public bool onlyWhenStoryAsks = false;
        public float maxDistance = 2.2f;
        [Tooltip("Show the floating '!' marker above it while it can be used.")]
        public bool showMarker = true;
        [Tooltip("Show 'Pull the trigger to ...' at the top of the view while it's pointed at. Off for the screen buttons, which say it themselves.")]
        public bool showPrompt = true;
        public float markerHeight = 0.3f;
        public Color highlightColor = new Color(1f, 0.85f, 0.35f);
        [Tooltip("Colour of the soft ring on the surface around the object while it can be used (brighter when looked at).")]
        public Color glowColor = new Color(1f, 0.8f, 0.3f);
        public UnityEvent onInteract = new UnityEvent();

        public bool WasUsed { get; private set; }
        public bool Available { get; set; } = true;
        public bool CanUse => isActiveAndEnabled && Available && (reusable || !WasUsed);

        Renderer[] _renderers;
        MaterialPropertyBlock _mpb;
        Transform _marker;
        Graphic[] _markerGraphics;
        bool _highlighted;
        Camera _cam;

        void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>();
            _mpb = new MaterialPropertyBlock();
            BuildGlow();
            if (showMarker) BuildMarker();
        }

        /// <summary>Lets it be used again (the story calls this when a beat starts).</summary>
        public void ResetUse() => WasUsed = false;

        public void Interact()
        {
            if (!CanUse) return;
            WasUsed = true;
            SetHighlighted(false);
            if (holdWhenUsed && TryGetComponent<StoryProp>(out var prop)) prop.Hold();
            onInteract.Invoke();
        }

        public void SetHighlighted(bool on) => _highlighted = on;
        /// <summary>True while the player is pointing at it.</summary>
        public bool Highlighted => _highlighted;

        // ---------- a soft ring on the surface around it, pulsing (never drawn over the object itself) ----------
        Transform _ring; RawImage _ringImg, _ripple;
        float _ringSize, _ringDrop;

        void BuildGlow()
        {
            bool any = false; var b = new Bounds();
            foreach (var r in _renderers)
            {
                if (r == null) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            if (!any) return;
            _ringSize = Mathf.Max(b.size.x, b.size.z) + 0.12f;
            _ringDrop = transform.position.y - b.min.y - 0.004f;
            var go = new GameObject("Tap Ring", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)go.transform).sizeDelta = new Vector2(256, 256);
            _ringImg = UIKit.Picture("Ring", go.transform, UIKit.Picture("floor_ring"), new Vector2(256, 256), Vector2.zero);
            _ripple = UIKit.Picture("Ripple", go.transform, UIKit.Picture("floor_ring"), new Vector2(256, 256), Vector2.zero);
            _ring = go.transform;
            go.SetActive(false);
        }

        void UpdateGlow(bool show)
        {
            if (_ring == null) return;
            if (_ring.gameObject.activeSelf != show) _ring.gameObject.SetActive(show);
            if (!show) return;
            // lies flat on whatever it stands on, the same size whatever the object's scale
            _ring.position = transform.position - Vector3.up * _ringDrop;
            _ring.rotation = Quaternion.Euler(90f, 0f, 0f);
            float s = _ringSize / 256f;
            Vector3 ls = transform.lossyScale;
            _ring.localScale = new Vector3(s / Mathf.Max(1e-4f, Mathf.Abs(ls.x)), s / Mathf.Max(1e-4f, Mathf.Abs(ls.y)), s / Mathf.Max(1e-4f, Mathf.Abs(ls.z)));
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f);
            _ringImg.color = new Color(glowColor.r, glowColor.g, glowColor.b, _highlighted ? 0.95f : 0.55f + 0.3f * pulse);
            float rp = (Time.time % 1.8f) / 1.8f;
            _ripple.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.35f, rp);
            _ripple.color = new Color(glowColor.r, glowColor.g, glowColor.b, 0.6f * (1f - rp) * (1f - rp));
        }

        void LateUpdate()
        {
            if (_cam == null) _cam = Camera.main;
            bool show = CanUse && !IsHeld();
            UpdateGlow(show);
            if (_marker == null) return;
            if (_marker.gameObject.activeSelf != show) _marker.gameObject.SetActive(show);
            if (!show) return;
            if (_cam == null) _cam = Camera.main;
            float bob = Mathf.Sin(Time.time * 3f) * 0.03f;
            _marker.position = transform.position + Vector3.up * (markerHeight + bob);
            if (_cam) _marker.rotation = Quaternion.LookRotation(_marker.position - _cam.transform.position);
            float s = (_highlighted ? 1.3f : 1f) * 0.0012f;
            _marker.localScale = new Vector3(s, s, s) / Mathf.Max(0.0001f, transform.lossyScale.x);
        }

        bool IsHeld() => _cam != null && transform.IsChildOf(_cam.transform.root) && transform.root != transform;

        // A small round dark badge with a gold ring and a white arrow pointing down at the thing to tap.
        void BuildMarker()
        {
            var go = new GameObject("Interact Marker", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)go.transform).sizeDelta = new Vector2(100, 100);
            var disc = UIKit.Picture("Badge", go.transform, UIKit.Picture("disc"), new Vector2(80, 80), Vector2.zero);
            disc.color = new Color(0.08f, 0.08f, 0.11f, 0.92f);
            var ring = UIKit.Picture("Ring", go.transform, UIKit.Picture("ring"), new Vector2(80, 80), Vector2.zero);
            ring.color = highlightColor;
            var arrow = UIKit.Picture("Arrow", go.transform, UIKit.Picture("chevron"), new Vector2(54, 54), new Vector2(0, -3));
            arrow.color = Color.white;
            _marker = go.transform;
            _markerGraphics = go.GetComponentsInChildren<Graphic>();
        }
    }
}
