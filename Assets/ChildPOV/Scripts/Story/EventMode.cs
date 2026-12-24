using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR;

namespace ChildPOV
{
    /// <summary>
    /// For the showcase: the experience runs by itself, one visitor after another.
    ///  - Stop at any time: hold both grip buttons for 2 seconds (or press Esc). The screen goes dark with a calm
    ///    message, then it goes back to the title for the next visitor.
    ///  - At the end it goes back to the title by itself.
    ///  - If the visitor takes the headset off, or stands completely still for a long time (e.g. walked away while
    ///    the empathy bell waits), it goes back to the title by itself.
    /// Put this on the same object as the Story Manager.
    /// </summary>
    public class EventMode : MonoBehaviour
    {
        public StoryManager story;
        public PlayerRig player;

        [Tooltip("Turn off while making the experience, if the automatic restarts get in the way.")]
        public bool autoRestart = true;
        [Tooltip("Seconds after the last card before it goes back to the title.")]
        public float restartAfterEnd = 12f;
        [Tooltip("Back to the title after the headset has been off this many seconds.")]
        public float headsetOffSeconds = 20f;
        [Tooltip("Back to the title after the headset hasn't moved at all for this many seconds (nobody is wearing it).")]
        public float stillSeconds = 90f;
        [Tooltip("How long both grips must be held to stop.")]
        public float holdToStopSeconds = 2f;
        [TextArea(2, 4)] public string stoppedMessage = "Stopped.\n\nTake a moment. Take a deep breath.\nYou can take the headset off whenever you're ready.";
        public float stoppedSeconds = 8f;

        InputAction _gripL, _gripR, _esc;
        float _held, _off, _still;
        Vector3 _lastPos; Quaternion _lastRot;
        bool _busy;

        void Awake()
        {
            if (story == null) story = GetComponent<StoryManager>();
            if (player == null && story) player = story.player;
            _gripL = new InputAction("Stop L", InputActionType.Button); _gripL.AddBinding("<XRController>{LeftHand}/{GripButton}");
            _gripR = new InputAction("Stop R", InputActionType.Button); _gripR.AddBinding("<XRController>{RightHand}/{GripButton}");
            _esc = new InputAction("Stop", InputActionType.Button); _esc.AddBinding("<Keyboard>/escape");
            if (story) story.onStoryFinished.AddListener(OnFinished);
        }

        void OnEnable() { _gripL.Enable(); _gripR.Enable(); _esc.Enable(); }
        void OnDisable() { _gripL.Disable(); _gripR.Disable(); _esc.Disable(); }

        void OnFinished()
        {
            if (autoRestart && !_busy) StartCoroutine(RestartAfter(restartAfterEnd));
        }

        IEnumerator RestartAfter(float seconds)
        {
            _busy = true;
            yield return new WaitForSeconds(seconds);
            _busy = false;
            if (story && !story.IsPlaying) story.Play(0);
        }

        /// <summary>Stop the experience now, show a calm message, then go back to the title.</summary>
        public void StopNow()
        {
            if (_busy || story == null) return;
            StopAllCoroutines();
            StartCoroutine(Stopped());
        }

        IEnumerator Stopped()
        {
            _busy = true;
            story.Halt(stoppedMessage);
            Haptics.Pulse(HandSide.Both, 0.2f, 0.15f);
            yield return new WaitForSeconds(stoppedSeconds);
            if (story.fader) story.fader.HideCard();
            yield return new WaitForSeconds(0.6f);
            _busy = false;
            story.Play(0);
        }

        /// <summary>Back to the title without the message (nobody is there to read it).</summary>
        public void ResetForNextVisitor()
        {
            if (story == null) return;
            StopAllCoroutines();
            _busy = false;
            story.Play(0);
        }

        bool AtTitle => story && story.CurrentIndex <= 0;

        void Update()
        {
            if (story == null) return;

            // ---- stop at any time ----
            bool both = _gripL.IsPressed() && _gripR.IsPressed();
            _held = both ? _held + Time.deltaTime : 0f;
            if (_held >= holdToStopSeconds || _esc.WasPressedThisFrame()) { _held = 0f; if (!AtTitle || story.IsPlaying) StopNow(); }

            if (!autoRestart || player == null || player.head == null || !player.HeadsetActive) return;

            // ---- the headset was taken off ----
            bool present = true;
            var hmd = InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (hmd.isValid && hmd.TryGetFeatureValue(UnityEngine.XR.CommonUsages.userPresence, out bool p)) present = p;
            _off = present ? 0f : _off + Time.deltaTime;

            // ---- nobody is moving it at all ----
            var h = player.head;
            bool moved = (h.localPosition - _lastPos).sqrMagnitude > 0.004f * 0.004f || Quaternion.Angle(h.localRotation, _lastRot) > 0.4f;
            if (moved) { _lastPos = h.localPosition; _lastRot = h.localRotation; _still = 0f; }
            else _still += Time.deltaTime;

            if (_busy || AtTitle) { _off = Mathf.Min(_off, 0f); _still = 0f; return; }
            if (_off >= headsetOffSeconds || _still >= stillSeconds)
            {
                Debug.Log($"[Event] nobody there (headset off {_off:0}s, still {_still:0}s): back to the title");
                _off = 0f; _still = 0f;
                ResetForNextVisitor();
            }
        }
    }
}
