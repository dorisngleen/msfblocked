using UnityEngine;
using UnityEngine.InputSystem;

namespace ChildPOV
{
    /// <summary>
    /// Small things a scared child does, in beats with Comfort Actions ticked:
    ///  - Cover your ears: raise both hands to your head (keyboard: hold C). The shouting goes muffled, but you still hear it.
    ///  - Hug the plush: bring both hands in to your chest (keyboard: hold H). The heartbeat calms a little. The cracks stay.
    ///  - Reach out to Mummy or Daddy: point at them and pull the trigger (keyboard: look and press E). Nobody notices.
    /// The Story Manager adds this to the player by itself and turns it on per beat.
    /// </summary>
    public class ComfortActions : MonoBehaviour
    {
        [Tooltip("How close (m) both hands must be to the sides of your head to cover your ears.")]
        public float earReach = 0.2f;
        [Tooltip("How close (m) both hands must be to your chest to hug the plush.")]
        public float chestReach = 0.3f;
        [Tooltip("How fast hugging calms the heartbeat.")]
        public float soothePerSecond = 0.04f;
        [Tooltip("How much quieter everything is with your ears covered (1 = not at all).")]
        [Range(0.1f, 1f)] public float coveredVolume = 0.55f;
        public string coverThought = "Too loud... too loud...";
        public string hugThought = "Shh... it's okay...";

        public bool Allowed { get; set; }
        public bool Covering { get; private set; }
        public bool Hugging { get; private set; }

        PlayerRig _rig;
        ChildHands _hands;
        StoryManager _story;
        InputAction _ears, _hug;
        bool _saidCover, _saidHug;
        float _hapticAt;
        float _volumeBefore = 1f;

        public void Setup(PlayerRig rig, StoryManager story)
        {
            _rig = rig; _story = story;
            _hands = rig ? rig.GetComponent<ChildHands>() : null;
        }

        void Awake()
        {
            _ears = new InputAction("Cover Ears", InputActionType.Button); _ears.AddBinding("<Keyboard>/c");
            _hug = new InputAction("Hug Plush", InputActionType.Button); _hug.AddBinding("<Keyboard>/h");
        }

        void OnEnable() { _ears.Enable(); _hug.Enable(); }
        void OnDisable() { _ears.Disable(); _hug.Disable(); SetCovering(false); Hugging = false; }

        /// <summary>A new beat: the child's little thoughts can come again.</summary>
        public void NewBeat(bool allowed) { Allowed = allowed; _saidCover = _saidHug = false; if (!allowed) { SetCovering(false); SetHug(false); } }

        void Update()
        {
            if (_rig == null || _rig.head == null) return;
            if (!Allowed) return;
            Transform head = _rig.head;
            bool vr = _rig.HeadsetActive;
            bool cover = false, hug = false;
            if (vr && _hands)
            {
                var l = _hands.TrackedHand(false); var r = _hands.TrackedHand(true);
                if (l && r)
                {
                    Vector3 right = head.right, fwd = head.forward; fwd.y = 0; fwd.Normalize();
                    cover = Vector3.Distance(l.position, head.position - right * 0.09f) < earReach && Vector3.Distance(r.position, head.position + right * 0.09f) < earReach;
                    Vector3 chest = head.position - Vector3.up * 0.35f + fwd * 0.12f;
                    hug = !cover && Vector3.Distance(l.position, chest) < chestReach && Vector3.Distance(r.position, chest) < chestReach;
                }
            }
            else
            {
                cover = _ears.IsPressed();
                hug = !cover && _hug.IsPressed();
            }
            SetCovering(cover);
            SetHug(hug);

            if (Hugging && _story && _story.heart)
            {
                _story.heart.Soothe(soothePerSecond * Time.deltaTime);
                if (Time.time >= _hapticAt) { _hapticAt = Time.time + 1.2f; Haptics.Pulse(HandSide.Both, 0.1f, 0.25f); }
            }
        }

        void SetCovering(bool on)
        {
            if (on == Covering) return;
            Covering = on;
            if (_hands) _hands.CoveringEars = on;
            if (_story) _story.SetEarsCovered(on);
            if (on) { _volumeBefore = AudioListener.volume; AudioListener.volume = _volumeBefore * coveredVolume; }
            else AudioListener.volume = Mathf.Max(AudioListener.volume, _volumeBefore);
            if (on && !_saidCover && _story && _story.subtitles) { _saidCover = true; _story.subtitles.ShowAside(coverThought, 2.2f); }
        }

        void SetHug(bool on)
        {
            if (on == Hugging) return;
            Hugging = on;
            if (_hands) _hands.Hugging = on;
            if (on && !_saidHug && _story && _story.subtitles) { _saidHug = true; _story.subtitles.ShowAside(hugThought, 2.2f); }
        }
    }
}
