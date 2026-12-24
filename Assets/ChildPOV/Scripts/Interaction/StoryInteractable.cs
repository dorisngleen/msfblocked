using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// Something the player can use: look at it (keyboard) or point at it (VR) and press E / the trigger.
    /// Needs a collider. A beat set to "Player Interacts" waits until this has been used.
    /// While it can be used it glows softly (brighter when looked at) and a small bobbing "!" marker floats above it.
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
        public float markerHeight = 0.3f;
        public Color highlightColor = new Color(1f, 0.85f, 0.35f);
        [Tooltip("Soft glow around the object while it can be used (stronger when looked at).")]
        public Color glowColor = new Color(1f, 0.93f, 0.6f);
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

        // ---------- glow: soft see-through shells around each part, pulsing ----------
        static Material _glowMat;
        readonly System.Collections.Generic.List<Renderer> _glow = new System.Collections.Generic.List<Renderer>();

        void BuildGlow()
        {
            if (_glowMat == null)
            {
                _glowMat = new Material(Graphic.defaultGraphicMaterial) { name = "Interact Glow" };
                _glowMat.renderQueue = 3100;
            }
            foreach (var r in _renderers)
            {
                if (r == null || !r.TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null) continue;
                foreach (float pad in new[] { 0.012f, 0.03f })
                {
                    var shell = new GameObject("Glow", typeof(MeshFilter), typeof(MeshRenderer));
                    shell.transform.SetParent(r.transform, false);
                    Vector3 ls = r.transform.lossyScale;
                    shell.transform.localScale = new Vector3(1 + pad * 2 / Mathf.Max(ls.x, 1e-3f), 1 + pad * 2 / Mathf.Max(ls.y, 1e-3f), 1 + pad * 2 / Mathf.Max(ls.z, 1e-3f));
                    shell.GetComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                    var gr = shell.GetComponent<MeshRenderer>();
                    gr.sharedMaterial = _glowMat;
                    gr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    gr.receiveShadows = false;
                    _glow.Add(gr);
                }
            }
        }

        void UpdateGlow(bool show)
        {
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 4f);
            float a = show ? (_highlighted ? 0.28f + 0.12f * pulse : 0.1f + 0.1f * pulse) : 0f;
            for (int i = 0; i < _glow.Count; i++)
            {
                var gr = _glow[i];
                if (gr == null) continue;
                gr.enabled = a > 0.001f;
                if (!gr.enabled) continue;
                gr.GetPropertyBlock(_mpb);
                _mpb.SetColor("_Color", new Color(glowColor.r, glowColor.g, glowColor.b, a * (i % 2 == 0 ? 1f : 0.55f)));
                gr.SetPropertyBlock(_mpb);
            }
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

        void BuildMarker()
        {
            var go = new GameObject("Interact Marker", typeof(RectTransform));
            go.transform.SetParent(transform, false);
            var canvas = go.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            ((RectTransform)go.transform).sizeDelta = new Vector2(100, 100);

            var diamond = new GameObject("Diamond", typeof(RectTransform)).AddComponent<Image>();
            diamond.transform.SetParent(go.transform, false);
            diamond.rectTransform.sizeDelta = new Vector2(64, 64);
            diamond.rectTransform.localRotation = Quaternion.Euler(0, 0, 45);
            diamond.color = highlightColor; diamond.raycastTarget = false;

            var mark = new GameObject("!", typeof(RectTransform)).AddComponent<Text>();
            mark.transform.SetParent(go.transform, false);
            mark.rectTransform.sizeDelta = new Vector2(100, 100);
            mark.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            mark.text = "!"; mark.fontSize = 64; mark.fontStyle = FontStyle.Bold;
            mark.alignment = TextAnchor.MiddleCenter; mark.color = new Color(0.12f, 0.1f, 0.08f); mark.raycastTarget = false;

            _marker = go.transform;
            _markerGraphics = go.GetComponentsInChildren<Graphic>();
        }
    }
}
