using UnityEngine;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// The look of the memory, without post-processing: a faint warm wash, soft dark edges,
    /// a light warm haze in the air and a slight echo on all sounds. The present stays crisp and cool.
    /// Also darkens the view (a dark room) on request. Put it on the camera; the Story Manager drives it.
    /// </summary>
    public class ViewEffects : MonoBehaviour
    {
        [Header("Memory look")]
        [Tooltip("Warm colour washed over the view in the memory. Alpha = how strong.")]
        public Color memoryTint = new Color(1f, 0.85f, 0.7f, 0.06f);
        [Tooltip("Colour of the soft hazy edges in the memory. Alpha = how strong.")]
        public Color memoryEdges = new Color(0f, 0f, 0f, 0.38f);
        [Tooltip("Warm haze in the air in the memory (0 = none).")]
        [Range(0f, 0.2f)] public float memoryHaze = 0.02f;
        public Color hazeColor = new Color(0.8f, 0.76f, 0.72f);
        [Tooltip("Echo on all sounds in the memory.")]
        public bool memoryEcho = true;
        [Tooltip("Seconds to blend in and out.")]
        public float blendSeconds = 1.2f;

        Image _tint, _dark;
        RawImage _edges, _peakEdges, _tears;
        float _tearAmt, _tearTarget;

        /// <summary>Teary eyes: soft blurry bright edges that swim a little.</summary>
        public void SetTears(bool on) { _tearTarget = on ? 1f : 0f; }
        float _peak, _peakUntil;

        /// <summary>The shouting peaks: the edges of the view go dark for a moment.</summary>
        public void Peak(float seconds) { _peakUntil = Time.time + seconds; }
        float _memory, _memoryTarget, _darkness, _darkTarget;
        bool _fogWas; Color _fogColorWas; float _fogDensityWas; FogMode _fogModeWas; bool _fogSaved;
        AudioReverbFilter _reverb;
        Camera _cam; Transform _canvas;
        const float Dist = 0.12f;

        /// <summary>Size the overlay to just cover the view (headset or monitor), so the soft edges sit at the edges.</summary>
        void FitToView()
        {
            if (_canvas == null) return;
            float fov = _cam ? _cam.fieldOfView : 60f, aspect = _cam ? Mathf.Max(1f, _cam.aspect) : 1.6f;
            float h = 2f * Dist * Mathf.Tan(fov * 0.5f * Mathf.Deg2Rad) * aspect * 1.05f;
            _canvas.localScale = Vector3.one * (h / 1000f);
        }

        public bool InMemory => _memoryTarget > 0.5f;

        void Awake()
        {
            _cam = GetComponent<Camera>();
            var canvas = UIKit.MakeCanvas("View Effects Canvas", transform, new Vector3(0, 0, Dist), new Vector2(1000, 1000), 0.0004f, 2);
            _canvas = canvas.transform;
            _tint = UIKit.Panel("Memory Tint", canvas.transform, null, Color.clear, new Vector2(1000, 1000), Vector2.zero);
            _edges = UIKit.Picture("Memory Edges", canvas.transform, EdgeTexture(), new Vector2(1000, 1000), Vector2.zero);
            _peakEdges = UIKit.Picture("Peak Edges (dark)", canvas.transform, _edges.texture, new Vector2(1000, 1000), Vector2.zero);
            _tears = UIKit.Picture("Teary Edges", canvas.transform, _edges.texture, new Vector2(1000, 1000), Vector2.zero);
            _dark = UIKit.Panel("Darkness", canvas.transform, null, Color.clear, new Vector2(1000, 1000), Vector2.zero);
            UIOnTop.Apply(_tint);
            canvas.sortingOrder = 99;   // under everything else on screen: subtitles, heart, bell, cards, fades
            Apply();
        }

        /// <summary>Into or out of the memory.</summary>
        public void SetMemory(bool on, bool instant = false)
        {
            _memoryTarget = on ? 1f : 0f;
            if (instant) { _memory = _memoryTarget; Apply(); }
            if (_reverb == null && memoryEcho)
            {
                var listener = FindListener();
                if (listener)
                {
                    _reverb = UIKit.GetOrAdd<AudioReverbFilter>(listener.gameObject);
                    _reverb.reverbPreset = AudioReverbPreset.Hallway;
                }
            }
            if (_reverb) _reverb.enabled = on && memoryEcho;
        }

        /// <summary>0 = normal, 1 = black.</summary>
        public void SetDarkness(float amount, bool instant = false)
        {
            _darkTarget = Mathf.Clamp01(amount);
            if (instant) { _darkness = _darkTarget; Apply(); }
        }

        static AudioListener FindListener()
        {
            var cam = Camera.main;
            return cam ? cam.GetComponent<AudioListener>() : null;
        }

        void Update()
        {
            float step = Time.deltaTime / Mathf.Max(0.01f, blendSeconds);
            _memory = Mathf.MoveTowards(_memory, _memoryTarget, step);
            _darkness = Mathf.MoveTowards(_darkness, _darkTarget, step);
            _tearAmt = Mathf.MoveTowards(_tearAmt, _tearTarget, Time.deltaTime * 0.7f);
            _peak = Mathf.MoveTowards(_peak, Time.time < _peakUntil ? 1f : 0f, Time.deltaTime * (Time.time < _peakUntil ? 3f : 0.8f));
            FitToView();
            Apply();
        }

        void Apply()
        {
            if (_tint == null) return;
            var t = memoryTint; t.a *= _memory; _tint.color = t;
            var e = memoryEdges; e.a *= _memory; _edges.color = e;
            _dark.color = new Color(0, 0, 0, _darkness * 0.92f);
            _peakEdges.color = new Color(0.05f, 0.02f, 0.02f, 0.85f * _peak);
            if (_tears)
            {
                // the tears swim: the bright soft edge breathes in and out and drifts a little
                float sw = Mathf.Sin(Time.time * 1.7f) * 0.5f + Mathf.Sin(Time.time * 2.9f) * 0.3f;
                _tears.color = new Color(0.86f, 0.92f, 1f, _tearAmt * (0.5f + 0.12f * sw));
                _tears.rectTransform.localScale = Vector3.one * (0.92f - 0.04f * sw);
                _tears.rectTransform.anchoredPosition = new Vector2(Mathf.Sin(Time.time * 0.9f) * 12f, Mathf.Sin(Time.time * 1.3f) * 8f - 20f);
                _tears.enabled = _tearAmt > 0.001f;
            }
            _tint.enabled = t.a > 0.001f; _edges.enabled = e.a > 0.001f; _dark.enabled = _darkness > 0.001f; _peakEdges.enabled = _peak > 0.001f;

            if (!_fogSaved)
            {
                _fogWas = RenderSettings.fog; _fogColorWas = RenderSettings.fogColor;
                _fogDensityWas = RenderSettings.fogDensity; _fogModeWas = RenderSettings.fogMode; _fogSaved = true;
            }
            if (memoryHaze > 0f && _memory > 0.001f)
            {
                RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared;
                RenderSettings.fogColor = hazeColor; RenderSettings.fogDensity = memoryHaze * _memory;
            }
            else
            {
                RenderSettings.fog = _fogWas; RenderSettings.fogColor = _fogColorWas;
                RenderSettings.fogDensity = _fogDensityWas; RenderSettings.fogMode = _fogModeWas;
            }
        }

        void OnDisable()
        {
            if (_fogSaved)
            {
                RenderSettings.fog = _fogWas; RenderSettings.fogColor = _fogColorWas;
                RenderSettings.fogDensity = _fogDensityWas; RenderSettings.fogMode = _fogModeWas;
            }
            if (_reverb) _reverb.enabled = false;
        }

        /// <summary>White in a ring round the edges, clear in the middle, very soft.</summary>
        static Texture2D EdgeTexture()
        {
            const int s = 128;
            var tex = new Texture2D(s, s, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Soft Edges" };
            var px = new Color32[s * s];
            for (int y = 0; y < s; y++)
                for (int x = 0; x < s; x++)
                {
                    float dx = (x + 0.5f) / s * 2 - 1, dy = (y + 0.5f) / s * 2 - 1;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.42f, 0.95f, r));
                    px[y * s + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            return tex;
        }
    }
}
