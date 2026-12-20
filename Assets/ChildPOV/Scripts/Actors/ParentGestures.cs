using UnityEngine;

namespace ChildPOV
{
    /// <summary>
    /// Simple body gestures for Mommy and Daddy on top of the Stand / Walk animation, done by bending the bones in code:
    /// Shout (lean in, jab a hand), Push (both arms shove forward), Grab (reach out), PressButton (reach for the lift buttons),
    /// Stomp (heavier, faster steps). StoryActor plays them when a beat fires the trigger of the same name.
    /// Works on any humanoid model. Swap in real animation clips any time: put them in the Animator Controller under the same trigger names.
    /// </summary>
    public class ParentGestures : MonoBehaviour
    {
        public Animator animator;
        [Tooltip("While set, the right arm reaches for this (Daddy holding the child's hand while pulling them along).")]
        public Transform holdTarget;
        float _holdWeight;

        string _gesture;
        float _t, _length;
        float _stompUntil;

        void Awake() { if (animator == null) animator = GetComponentInChildren<Animator>(); }

        public bool Play(string gesture)
        {
            switch (gesture)
            {
                case "Shout": _length = 1.4f; break;
                case "Push": _length = 0.7f; break;
                case "Grab": _length = 1.2f; break;
                case "PressButton": _length = 1.4f; break;
                case "Stomp": _stompUntil = Time.time + 4f; return true;
                default: return false;
            }
            _gesture = gesture; _t = 0;
            return true;
        }

        void Update()
        {
            if (animator) animator.speed = Time.time < _stompUntil ? 1.5f : 1f;
        }

        void LateUpdate()
        {
            if (animator == null || !animator.isHuman) return;
            _holdWeight = Mathf.MoveTowards(_holdWeight, holdTarget ? 1f : 0f, Time.deltaTime * 3f);
            if (_holdWeight > 0f && holdTarget)
            {
                var shoulder = animator.GetBoneTransform(HumanBodyBones.RightUpperArm);
                if (shoulder)
                {
                    Vector3 to = (holdTarget.position - shoulder.position).normalized;
                    Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, to, _holdWeight);
                    Aim(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, to, _holdWeight);
                }
            }
            if (_gesture == null) return;
            _t += Time.deltaTime;
            if (_t >= _length) { _gesture = null; return; }
            float k = _t / _length;
            // ease in fast, hold, ease out
            float w = k < 0.2f ? k / 0.2f : k > 0.75f ? (1 - k) / 0.25f : 1f;
            w = Mathf.SmoothStep(0, 1, w);

            Vector3 fwd = transform.forward, up = Vector3.up;
            switch (_gesture)
            {
                case "Shout":
                    Bend(HumanBodyBones.Spine, transform.right, 12f * w);
                    Bend(HumanBodyBones.Head, transform.right, -8f * w);
                    Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, (fwd + up * 0.35f).normalized, w * (0.75f + 0.25f * Mathf.Sin(_t * 14f)));
                    break;
                case "Push":
                    Bend(HumanBodyBones.Spine, transform.right, 10f * w);
                    Aim(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, (fwd + up * 0.15f).normalized, w);
                    Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, (fwd + up * 0.15f).normalized, w);
                    Aim(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, fwd, w);
                    Aim(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, fwd, w);
                    break;
                case "Grab":
                    Bend(HumanBodyBones.Spine, transform.right, 18f * w);
                    Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, (fwd - up * 0.35f).normalized, w);
                    Aim(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, (fwd - up * 0.2f).normalized, w);
                    break;
                case "PressButton":
                    Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, (fwd - up * 0.1f).normalized, w);
                    Aim(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, fwd, w);
                    break;
            }
        }

        void Bend(HumanBodyBones bone, Vector3 axis, float degrees)
        {
            var b = animator.GetBoneTransform(bone);
            if (b) b.rotation = Quaternion.AngleAxis(degrees, axis) * b.rotation;
        }

        /// <summary>Turns a bone so it points (from itself towards its child) along dir, by weight w.</summary>
        void Aim(HumanBodyBones bone, HumanBodyBones child, Vector3 dir, float w)
        {
            var b = animator.GetBoneTransform(bone);
            var c = animator.GetBoneTransform(child);
            if (b == null || c == null) return;
            Vector3 cur = c.position - b.position;
            if (cur.sqrMagnitude < 1e-6f) return;
            var full = Quaternion.FromToRotation(cur, dir);
            b.rotation = Quaternion.Slerp(Quaternion.identity, full, Mathf.Clamp01(w)) * b.rotation;
        }
    }
}
