using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// The child's heart, drawn in crayon, low in the corner of the view during the memory.
    /// Hurtful moments crack it (whole, 1, 2, 3 cracks, then broken and faded). It never heals by itself.
    /// It beats: you hear a heartbeat and feel it in the controllers, faster and harder the more it hurts.
    /// Pictures: Resources/UI/heart_0..4 and heart_mended. Put it on the camera; the Story Manager drives it.
    /// </summary>
    public class HeartMeter : MonoBehaviour
    {
        [Tooltip("Where the heart sits in the headset, relative to the eyes (m). Default: the top left corner, clear of the prompt, still sharp enough to read.")]
        public Vector3 offset = new Vector3(-0.3f, 0.19f, 0.6f);
        [Tooltip("On a monitor: where the heart sits on screen (0-1 from the bottom left corner).")]
        public Vector2 screenCorner = new Vector2(0.08f, 0.86f);
        [Tooltip("Write the feeling next to the heart. Off: the heart's face says it on its own.")]
        public bool showWords = false;
        [Tooltip("Optional: shown once next to the heart the first time it appears in a run, then it fades. Empty: nothing.")]
        public string introText = "";
        public float introSeconds = 4f;
        [Tooltip("The small line above the feeling, for each stage (calm, 1, 2, 3 cracks, broken). Leave one empty to show the feeling on its own.")]
        public string[] feelingLeads = { "I feel...", "I feel...", "I feel...", "I feel...", "" };
        [Tooltip("The feeling written big next to the heart, for each stage (calm, 1, 2, 3 cracks, broken).")]
        public string[] feelingWords = { "safe", "worried", "scared", "very scared", "My heart hurts" };
        public string mendedLead = "I feel...";
        public string mendedWord = "a bit better";
        [Tooltip("Width of the heart (m).")]
        public float size = 0.11f;
        [Header("Heartbeat")]
        public float calmBpm = 78f;
        public float scaredBpm = 150f;
        [Range(0f, 1f)] public float heartbeatVolume = 0.55f;
        [Tooltip("Pulse the controllers with each beat.")]
        public bool controllerPulse = true;
        [Tooltip("Stage limits: hurt above these shows 1, 2, 3 cracks, then broken.")]
        public Vector4 stageAt = new Vector4(0.12f, 0.35f, 0.6f, 0.85f);

        public float Hurt01 { get; private set; }
        public bool Mended { get; private set; }

        RawImage _img; Text _lead; Text _intro; float _introT = -1f; bool _introDone; float _pop;
        Text _word;
        Transform _canvas; Camera _cam;

        /// <summary>Headset: the fixed offset. Monitor: the bottom left corner of the screen, whatever its shape.</summary>
        void PlaceInCorner()
        {
            Vector3 p = offset;
            if (!UnityEngine.XR.XRSettings.isDeviceActive && _cam)
            {
                float z = offset.z, ty = Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad), tx = ty * _cam.aspect;
                p = new Vector3((screenCorner.x * 2f - 1f) * tx * z, (screenCorner.y * 2f - 1f) * ty * z, z);
            }
            _canvas.localPosition = p;
            _canvas.localRotation = Quaternion.identity;   // flat to the view and upright, even in the corner
        }
        RectTransform _rt;
        CanvasGroup _group;
        AudioSource _audio;
        AudioClip _beat, _crack;
        Texture2D[] _tex = new Texture2D[5];
        Texture2D _mendedTex;
        int _stage = -1;
        bool _visible;
        float _alpha, _nextBeat, _pulse, _shake;

        void Awake()
        {
            var canvas = UIKit.MakeCanvas("Heart Canvas", transform, offset, new Vector2(1000, 200), size / 200f, 110);
            canvas.transform.localRotation = Quaternion.identity;
            _canvas = canvas.transform; _cam = GetComponent<Camera>();
            _group = canvas.gameObject.AddComponent<CanvasGroup>();
            for (int i = 0; i < 5; i++) _tex[i] = UIKit.Picture("heart_" + i);
            _mendedTex = UIKit.Picture("heart_mended");
            _img = UIKit.Picture("Heart", canvas.transform, _tex[0], new Vector2(200, 200), Vector2.zero);
            // the feeling, handwritten next to the heart (the heart sits at the canvas's centre; the word hangs off to its right)
            // "I feel..." small on top, the feeling big under it, so it reads as the player's own feelings
            _lead = UIKit.Label("I feel", canvas.transform, UIKit.Hand, 52, new Color(1f, 0.96f, 0.9f, 0.85f), TextAnchor.MiddleLeft, new Vector2(400, 66), new Vector2(115 + 200, 42));
            _word = UIKit.Label("Feeling", canvas.transform, UIKit.Hand, 84, new Color(1f, 0.96f, 0.9f), TextAnchor.MiddleLeft, new Vector2(400, 100), new Vector2(115 + 200, -26));
            _word.horizontalOverflow = HorizontalWrapMode.Overflow;
            foreach (var l in new[] { _lead, _word })
            {
                var wo = l.gameObject.AddComponent<Outline>(); wo.effectColor = new Color(0.15f, 0.08f, 0.1f, 0.85f); wo.effectDistance = new Vector2(2.5f, -2.5f);
                UIOnTop.Apply(l);
            }
            _intro = UIKit.Label("Intro", canvas.transform, UIKit.Hand, 78, new Color(1f, 0.96f, 0.9f), TextAnchor.MiddleLeft, new Vector2(600, 100), new Vector2(115 + 300, 0));
            _intro.horizontalOverflow = HorizontalWrapMode.Overflow;
            var io = _intro.gameObject.AddComponent<Outline>(); io.effectColor = new Color(0.15f, 0.08f, 0.1f, 0.85f); io.effectDistance = new Vector2(2.5f, -2.5f);
            UIOnTop.Apply(_intro);
            _intro.text = introText; _intro.color = Color.clear;
            _rt = _img.rectTransform;
            UIOnTop.Apply(_img);
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false; _audio.spatialBlend = 0f; _audio.bypassReverbZones = true;
            _beat = MakeBeat(); _crack = MakeCrack();
            _group.alpha = 0;
            SetStage(0);
        }

        /// <summary>Show or hide the heart (it fades). The heartbeat only plays while it shows.</summary>
        public void Show(bool on) => _visible = on;

        public void ResetHeart(float hurt = 0f) { _introDone = false; _introT = -1f; Hurt01 = Mathf.Clamp01(hurt); Mended = false; SetStage(StageFor(Hurt01)); }

        /// <summary>Something hurtful happened. 0.1 is about one crack's worth.</summary>
        public void Hurt(float amount)
        {
            if (amount <= 0f) return;
            Hurt01 = Mathf.Clamp01(Hurt01 + amount);
            int s = StageFor(Hurt01);
            if (s > _stage && !Mended) Crack(s);
        }

        /// <summary>Calms the heartbeat a little. The cracks stay.</summary>
        public void Soothe(float amount) { Hurt01 = Mathf.Max(StageFloor(_stage), Hurt01 - amount); }

        /// <summary>The ending: the heart is mended with plasters, but the cracks still show.</summary>
        public void Mend() { Mended = true; _img.texture = _mendedTex; ShowFeeling(mendedLead, mendedWord); _pulse = 1f; Hurt01 = Mathf.Min(Hurt01, 0.2f); }

        int StageFor(float h) => h >= stageAt.w ? 4 : h >= stageAt.z ? 3 : h >= stageAt.y ? 2 : h >= stageAt.x ? 1 : 0;
        float StageFloor(int s) => s <= 0 ? 0f : s == 1 ? stageAt.x : s == 2 ? stageAt.y : s == 3 ? stageAt.z : stageAt.w;

        void SetStage(int s)
        {
            _stage = s;
            if (_img && !Mended) _img.texture = _tex[Mathf.Clamp(s, 0, 4)];
            if (!Mended && feelingWords != null && feelingWords.Length > 0)
                ShowFeeling(feelingLeads != null && feelingLeads.Length > 0 ? feelingLeads[Mathf.Clamp(s, 0, feelingLeads.Length - 1)] : "",
                            feelingWords[Mathf.Clamp(s, 0, feelingWords.Length - 1)]);
        }

        void ShowFeeling(string lead, string word)
        {
            if (!showWords) { lead = ""; word = ""; }
            bool hasLead = !string.IsNullOrEmpty(lead);
            if (_lead) { _lead.text = lead ?? ""; _lead.enabled = hasLead; }
            // on its own, the feeling sits level with the heart
            if (_word) { _word.enabled = !string.IsNullOrEmpty(word); _word.text = word; _word.rectTransform.anchoredPosition = new Vector2(115 + 200, hasLead ? -26 : 0); }
        }

        void Crack(int s)
        {
            SetStage(s);
            _shake = 0.45f;
            _pop = 1f;   // one short, strong beat so the change is noticed
            _nextBeat = Time.time + 0.5f;
            if (_visible && _alpha > 0.3f)
            {
                _audio.PlayOneShot(_crack, 0.8f);
                _audio.PlayOneShot(_beat, Mathf.Min(1f, heartbeatVolume * 1.6f));
                if (controllerPulse) Haptics.Pulse(HandSide.Both, 0.6f, 0.15f);
            }
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (_canvas) PlaceInCorner();
            _alpha = Mathf.MoveTowards(_alpha, _visible ? 1f : 0f, dt * 1.5f);
            _group.alpha = _alpha * (_stage >= 4 && !Mended ? 0.8f : 1f);

            // heartbeat
            if (_visible && _alpha > 0.2f)
            {
                float bpm = Mathf.Lerp(calmBpm, scaredBpm, Hurt01);
                if (Time.time >= _nextBeat)
                {
                    _nextBeat = Time.time + 60f / bpm;
                    _pulse = 1f;
                    _audio.PlayOneShot(_beat, heartbeatVolume * Mathf.Lerp(0.6f, 1f, Hurt01) * _alpha);
                    if (controllerPulse) StartCoroutine(BeatHaptics(Mathf.Lerp(0.07f, 0.35f, Hurt01)));
                }
            }
            _pulse = Mathf.MoveTowards(_pulse, 0f, dt * 4f);
            _pop = Mathf.MoveTowards(_pop, 0f, dt * 2.5f);
            float lub = Mathf.Sin(_pulse * Mathf.PI);
            float scale = 1f + 0.1f * lub * Mathf.Lerp(0.6f, 1.2f, Hurt01) + 0.35f * Mathf.Sin(_pop * Mathf.PI);

            // "This is your heart", once per run, the first time it shows
            if (_intro && !string.IsNullOrEmpty(introText) && !_introDone && _visible && _alpha > 0.9f && _introT < 0f) _introT = 0f;
            if (_intro && _introT >= 0f)
            {
                _introT += dt;
                float a = Mathf.Clamp01(_introT / 0.5f) * Mathf.Clamp01((introSeconds - _introT) / 0.8f);
                _intro.color = new Color(1f, 0.96f, 0.9f, a);
                if (_introT >= introSeconds) { _introT = -1f; _introDone = true; _intro.color = Color.clear; }
            }
            _rt.localScale = Vector3.one * scale;
            _shake = Mathf.MoveTowards(_shake, 0f, dt);
            _rt.anchoredPosition = _shake > 0f ? new Vector2(Mathf.Sin(Time.time * 70f), Mathf.Cos(Time.time * 53f)) * 14f * _shake / 0.45f : Vector2.zero;
        }

        static IEnumerator BeatHaptics(float amp)
        {
            Haptics.Pulse(HandSide.Both, amp, 0.06f);
            yield return new WaitForSeconds(0.17f);
            Haptics.Pulse(HandSide.Both, amp * 0.6f, 0.05f);
        }

        // ---------- sounds made in code, so nothing needs importing ----------

        static AudioClip MakeBeat()
        {
            const int rate = 44100; int n = (int)(rate * 0.42f);
            var d = new float[n];
            void Thump(float at, float freq, float amp)
            {
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)rate - at;
                    if (t < 0) continue;
                    float env = Mathf.Exp(-t * 22f) * Mathf.Min(1f, t * 400f);
                    d[i] += amp * env * Mathf.Sin(2 * Mathf.PI * freq * t * (1f - t * 0.8f));
                }
            }
            Thump(0f, 58f, 0.9f); Thump(0.17f, 52f, 0.6f);
            var clip = AudioClip.Create("Heartbeat", n, 1, rate, false);
            clip.SetData(d, 0);
            return clip;
        }

        static AudioClip MakeCrack()
        {
            const int rate = 44100; int n = (int)(rate * 0.35f);
            var d = new float[n];
            var rnd = new System.Random(4);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float burst = (t % 0.045f) < 0.006f ? 1f : 0.25f;   // a few snaps
                d[i] = (float)(rnd.NextDouble() * 2 - 1) * Mathf.Exp(-t * 9f) * burst * 0.5f;
            }
            var clip = AudioClip.Create("Heart Crack", n, 1, rate, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
