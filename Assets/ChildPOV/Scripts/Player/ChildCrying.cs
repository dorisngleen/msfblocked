using UnityEngine;

namespace ChildPOV
{
    /// <summary>
    /// The child crying (in beats with Crying ticked): sobbing and shaky breathing, blurry teary edges on the view,
    /// little shudders in the controllers, and on a keyboard the hands come up to wipe the eyes now and then
    /// and the view bobs gently while walking. Put a recording in Sob Clip to replace the made-up sobbing.
    /// The Story Manager adds this to the player by itself.
    /// </summary>
    public class ChildCrying : MonoBehaviour
    {
        [Tooltip("A recording of the child crying (loops). Empty = a soft made-up sob, as a placeholder.")]
        public AudioClip sobClip;
        [Range(0f, 1f)] public float volume = 0.5f;
        [Tooltip("Seconds between wiping the eyes (keyboard view).")]
        public float wipeEvery = 4.5f;
        [Tooltip("Gentle up-and-down while being carried along a path (keyboard view only, never in the headset).")]
        public float walkBob = 0.012f;

        public bool Crying { get; private set; }

        PlayerRig _rig; ChildHands _hands; ViewEffects _view;
        AudioSource _src;
        float _nextWipe, _wipeUntil, _bobT, _shudderAt;
        Vector3 _lastPos; float _bobNow;

        public void Setup(PlayerRig rig, ViewEffects view)
        {
            _rig = rig; _view = view;
            _hands = rig ? rig.GetComponent<ChildHands>() : null;
        }

        void Awake()
        {
            _src = gameObject.AddComponent<AudioSource>();
            _src.playOnAwake = false; _src.loop = true; _src.spatialBlend = 0f; _src.bypassReverbZones = true;
        }

        public void SetCrying(bool on)
        {
            if (on == Crying) return;
            Crying = on;
            if (_view) _view.SetTears(on);
            if (on)
            {
                _src.clip = sobClip ? sobClip : MakeSobs();
                _src.volume = volume; _src.Play();
                _nextWipe = Time.time + 1.5f;
            }
            else
            {
                _src.Stop();
                if (_hands) _hands.WipingEyes = false;
            }
        }

        void OnDisable() { SetCrying(false); }

        void Update()
        {
            if (_rig == null) return;
            bool vr = _rig.HeadsetActive;
            if (Crying)
            {
                if (!vr && _hands)
                {
                    if (Time.time >= _nextWipe) { _wipeUntil = Time.time + 1.3f; _nextWipe = Time.time + wipeEvery + Random.Range(-1f, 1f); }
                    _hands.WipingEyes = Time.time < _wipeUntil;
                }
                if (Time.time >= _shudderAt) { _shudderAt = Time.time + Random.Range(1.4f, 2.6f); Haptics.Pulse(HandSide.Both, 0.12f, 0.12f); }
            }
            // a gentle walking bob on a monitor, only while crying and being carried along
            float target = 0f;
            if (!vr && Crying && _rig.rigRoot)
            {
                Vector3 p = _rig.rigRoot.position; Vector3 d = p - _lastPos; d.y = 0; _lastPos = p;
                float speed = d.magnitude / Mathf.Max(1e-4f, Time.deltaTime);
                if (speed > 0.1f) { _bobT += Time.deltaTime * 7f; target = Mathf.Sin(_bobT) * walkBob; }
            }
            if (_rig.head && !vr)
            {
                float next = Mathf.Lerp(_bobNow, target, Time.deltaTime * 8f);
                var lp = _rig.head.localPosition; lp.y += next - _bobNow; _rig.head.localPosition = lp;
                _bobNow = next;
            }
        }

        /// <summary>Placeholder sobbing: little catching breaths in twos and threes, then a long shaky breath out.</summary>
        static AudioClip MakeSobs()
        {
            const int rate = 22050; float len = 6f; int n = (int)(rate * len);
            var d = new float[n];
            var rnd = new System.Random(7);
            float lp = 0f, lp2 = 0f;
            void Breath(float start, float dur, float amp, float pitch, bool voiced)
            {
                int a = (int)(start * rate), b = Mathf.Min(n, (int)((start + dur) * rate));
                for (int i = a; i < b; i++)
                {
                    float t = (i - a) / (float)rate, u = t / dur;
                    float env = Mathf.Sin(Mathf.PI * Mathf.Pow(u, voiced ? 0.6f : 0.35f)) * amp;
                    float noise = (float)(rnd.NextDouble() * 2 - 1);
                    lp += (noise - lp) * 0.25f; lp2 += (lp - lp2) * 0.35f;   // soft, breathy
                    float s = (lp - lp2) * 2.2f;
                    if (voiced) s += Mathf.Sin(2 * Mathf.PI * (pitch + 25f * Mathf.Sin(t * 9f)) * t) * 0.18f * (1f - u) * (0.6f + 0.4f * Mathf.Sin(t * 23f));
                    d[i] += s * env;
                }
            }
            // hic-hic-hic ... huuuh
            Breath(0.10f, 0.22f, 0.5f, 0, false); Breath(0.42f, 0.2f, 0.55f, 0, false); Breath(0.72f, 0.26f, 0.6f, 0, false);
            Breath(1.05f, 1.4f, 0.45f, 390f, true);
            Breath(3.0f, 0.22f, 0.45f, 0, false); Breath(3.32f, 0.28f, 0.5f, 0, false);
            Breath(3.7f, 1.6f, 0.4f, 360f, true);
            var clip = AudioClip.Create("Child Sobbing (placeholder)", n, 1, rate, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
