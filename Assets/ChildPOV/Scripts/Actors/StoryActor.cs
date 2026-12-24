using System.Collections;
using UnityEngine;

namespace ChildPOV
{
    public enum Speaker { Child, Daddy, Mommy, Narrator }

    /// <summary>
    /// Mommy or Daddy. Works on the greybox capsule now and on your friend's real model later:
    /// put this on the model's root, assign its Animator, and the story keeps working.
    /// Animator parameters it uses if they exist: float "Speed", and any trigger names you type into beats.
    /// </summary>
    public class StoryActor : MonoBehaviour
    {
        public Speaker who = Speaker.Daddy;
        [Tooltip("Optional. Your friend's character Animator (walking, fighting etc.).")]
        public Animator animator;
        [Tooltip("Plays this character's voice lines. Created automatically if empty.")]
        public AudioSource voice;
        public float walkSpeed = 1.4f;
        public float turnSpeed = 360f;
        [Tooltip("Play the built-in Shout / Push / Grab / PressButton / Stomp gestures (bones bent in code). Turn off once real animation clips are in the controller.")]
        public bool codeGestures = true;
        ParentGestures _gestures;
        public ParentGestures Gestures => _gestures;

        /// <summary>The hand this character holds the child with (left), or null if the model has no hand bone.</summary>
        public Transform HoldingHand => animator && animator.isHuman ? animator.GetBoneTransform(HumanBodyBones.LeftHand) : null;

        /// <summary>Where the holding hand is.</summary>
        public Vector3 HoldingHandPosition
        {
            get
            {
                var h = HoldingHand;
                return h ? h.position : transform.position + transform.up * 0.9f - transform.right * 0.25f;
            }
        }

        /// <summary>The middle of the holding hand's palm (between the wrist and the finger roots), where the child's hand goes.</summary>
        public Vector3 HoldingPalmPosition
        {
            get
            {
                var h = HoldingHand;
                if (h == null) return HoldingHandPosition;
                var finger = animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
                if (finger) return Vector3.Lerp(h.position, finger.position, 0.6f);
                var elbow = animator.GetBoneTransform(HumanBodyBones.LeftLowerArm);
                Vector3 along = elbow ? (h.position - elbow.position).normalized : -transform.up;
                return h.position + along * 0.06f;
            }
        }

        static readonly int SpeedHash = Animator.StringToHash("Speed");
        bool _hasSpeed;

        void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            _gestures = GetComponent<ParentGestures>();
            if (_gestures == null) { _gestures = gameObject.AddComponent<ParentGestures>(); _gestures.animator = animator; }
            if (animator != null)
                foreach (var p in animator.parameters)
                    if (p.nameHash == SpeedHash && p.type == AnimatorControllerParameterType.Float) _hasSpeed = true;
            if (voice == null)
            {
                voice = gameObject.AddComponent<AudioSource>();
                voice.spatialBlend = 1f;
                voice.minDistance = 1.5f;
                voice.playOnAwake = false;
            }
        }

        public IEnumerator WalkTo(Transform target, float speed = -1f, bool stopAtEnd = true)
        {
            if (target == null) yield break;
            if (speed <= 0) speed = walkSpeed;
            SetSpeed(speed);
            while (true)
            {
                Vector3 to = target.position - transform.position; to.y = 0;
                float step = speed * Time.deltaTime;
                if (to.magnitude <= step) { transform.position = new Vector3(target.position.x, transform.position.y, target.position.z); break; }
                transform.position += to.normalized * step;
                TurnTowards(to);
                yield return null;
            }
            if (!stopAtEnd) yield break;   // another walk follows straight away: keep going, no pause
            SetSpeed(0);
            // Finish facing the way the waypoint faces.
            float t = 0;
            Quaternion end = Quaternion.Euler(0, target.eulerAngles.y, 0);
            while (t < 0.4f) { transform.rotation = Quaternion.RotateTowards(transform.rotation, end, turnSpeed * Time.deltaTime); t += Time.deltaTime; yield return null; }
        }

        /// <summary>A sudden, hard move without walking or turning: being pushed, or lunging to push.</summary>
        public IEnumerator ShoveTo(Transform target, float seconds)
        {
            if (target == null) yield break;
            Vector3 start = transform.position;
            Vector3 end = new Vector3(target.position.x, start.y, target.position.z);
            float t = 0;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float k = 1f - Mathf.Pow(1f - Mathf.Clamp01(t / seconds), 3f); // fast start, sudden stop
                transform.position = Vector3.LerpUnclamped(start, end, k);
                yield return null;
            }
            transform.position = end;
        }

        public void SnapTo(Transform target)
        {
            if (target == null) return;
            transform.SetPositionAndRotation(target.position, Quaternion.Euler(0, target.eulerAngles.y, 0));
        }

        public IEnumerator FaceTowards(Vector3 worldPoint, float seconds = 0.5f)
        {
            float t = 0;
            while (t < seconds)
            {
                TurnTowards(worldPoint - transform.position);
                t += Time.deltaTime;
                yield return null;
            }
        }

        /// <summary>Mouth (and, when angry or shouting, arms) move for this long.</summary>
        public void Speak(float seconds, bool shouting)
        {
            if (codeGestures && _gestures) _gestures.Talk(seconds, shouting);
        }

        public void StopSpeaking() { if (_gestures) _gestures.StopTalking(); }

        public void Trigger(string trigger)
        {
            if (string.IsNullOrEmpty(trigger)) return;
            if (codeGestures && _gestures) _gestures.Play(trigger);
            if (animator == null) return;
            foreach (var p in animator.parameters)
                if (p.name == trigger && p.type == AnimatorControllerParameterType.Trigger) { animator.SetTrigger(trigger); return; }
        }

        void TurnTowards(Vector3 dir)
        {
            dir.y = 0;
            if (dir.sqrMagnitude < 1e-4f) return;
            transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), turnSpeed * Time.deltaTime);
        }

        void SetSpeed(float s)
        {
            if (_hasSpeed) animator.SetFloat(SpeedHash, s);
        }
    }
}
