using UnityEngine;

namespace ChildPOV
{
    /// <summary>
    /// Body language for Mommy and Daddy on top of the Stand / Walk animation, done by bending the bones in code,
    /// so it works on any humanoid model without extra animation clips:
    ///  - Angry (until Calm or hidden): tense stance, arms flung out every few seconds, head shaking.
    ///  - Talking: the mouth opens and closes, and the arms wave around (bigger when shouting).
    ///  - Shout, Push, Grab, PressButton: one-off moves.
    ///  - Stomp: heavy, fast, arm-pumping stomping walk with the head down.
    ///  - Hold Target: the right arm reaches for something (Daddy holding the child's hand).
    /// StoryActor plays these when a beat fires the trigger of the same name, and when the character speaks.
    /// </summary>
    public class ParentGestures : MonoBehaviour
    {
        public Animator animator;
        [Tooltip("While set, the right arm reaches for this (Daddy holding the child's hand while pulling them along).")]
        public Transform holdTarget;
        [Tooltip("How wide the mouth opens when talking.")]
        public float mouthOpen = 1.6f;

        string _gesture;
        float _t, _length;
        float _stompUntil;
        float _holdWeight, _angryWeight, _talkWeight, _stompWeight;
        bool _angry;
        float _talkUntil; bool _shouting;
        float _burstAt, _burstT = 99f; int _burstArm;
        float _seed;

        Transform _mouth; Vector3 _mouthPos, _mouthScale, _mouthCentre; float _mouthAmount;

        void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
            _seed = Random.value * 100f;
            foreach (var t in GetComponentsInChildren<Transform>(true))
                if (t.name.Contains("Mouth") && t.TryGetComponent<MeshFilter>(out var mf) && mf.sharedMesh)
                {
                    _mouth = t; _mouthPos = t.localPosition; _mouthScale = t.localScale; _mouthCentre = mf.sharedMesh.bounds.center;
                    break;
                }
        }

        void OnDisable()
        {
            _angry = false; _gesture = null; _talkUntil = 0; _stompUntil = 0;
            _angryWeight = _talkWeight = _stompWeight = 0;
            if (animator) animator.speed = 1f;
        }

        /// <summary>Returns true if this is one of the built-in gestures.</summary>
        public bool Play(string gesture)
        {
            switch (gesture)
            {
                case "Angry": _angry = true; _burstAt = Time.time + 0.5f; return true;
                case "Calm": _angry = false; return true;
                case "Stomp": _stompUntil = Time.time + 6f; return true;
                case "Shout": _length = 1.4f; break;
                case "Push": _length = 0.7f; break;
                case "Grab": _length = 1.2f; break;
                case "PressButton": _length = 1.4f; break;
                default: return false;
            }
            _gesture = gesture; _t = 0;
            return true;
        }

        /// <summary>Move the mouth (and arms, if angry or shouting) for this long.</summary>
        public void Talk(float seconds, bool shouting)
        {
            _talkUntil = Time.time + seconds;
            _shouting = shouting;
        }

        public void StopTalking() => _talkUntil = 0;

        bool Moving => animator && animator.GetFloat("Speed") > 0.1f;

        void Update()
        {
            bool stomping = Time.time < _stompUntil;
            if (animator) animator.speed = stomping ? 1.75f : 1f;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime, now = Time.time + _seed;
            bool talking = Time.time < _talkUntil;
            bool stomping = Time.time < _stompUntil && HasSpeedParam() && Moving;
            _talkWeight = Mathf.MoveTowards(_talkWeight, talking && (_angry || _shouting) ? 1f : 0f, dt * 4f);
            _angryWeight = Mathf.MoveTowards(_angryWeight, _angry ? 1f : 0f, dt * 2f);
            _stompWeight = Mathf.MoveTowards(_stompWeight, stomping ? 1f : 0f, dt * 5f);
            _holdWeight = Mathf.MoveTowards(_holdWeight, holdTarget ? 1f : 0f, dt * 3f);

            UpdateMouth(talking, now);
            if (animator == null || !animator.isHuman) return;

            Vector3 fwd = transform.forward, up = Vector3.up, right = transform.right;

            // ---- stomping walk: lean in, head down, fists pumping hard ----
            if (_stompWeight > 0f)
            {
                float w = _stompWeight;
                float phase = now * 9.5f;
                Bend(HumanBodyBones.Spine, right, 14f * w);
                Bend(HumanBodyBones.Head, right, 10f * w);
                Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, (-up + fwd * 0.9f * Mathf.Sin(phase) + right * 0.15f).normalized, w);
                Aim(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, (-up - fwd * 0.9f * Mathf.Sin(phase) - right * 0.15f).normalized, w);
                Aim(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, (fwd + up * 0.6f).normalized, w * 0.8f);
                Aim(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, (fwd + up * 0.6f).normalized, w * 0.8f);
                var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
                if (hips) hips.position += Vector3.down * 0.035f * w * Mathf.Abs(Mathf.Sin(phase));
            }
            else
            {
                // ---- angry stance: tense arms, occasional flinging of an arm, head shaking ----
                if (_angryWeight > 0f)
                {
                    float w = _angryWeight * (1f - _talkWeight * 0.7f);
                    Bend(HumanBodyBones.Spine, right, 6f * w);
                    Bend(HumanBodyBones.Head, up, 9f * w * Mathf.Sin(now * 5.3f) * Mathf.Max(0, Mathf.Sin(now * 0.9f)));
                    Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, (-up + right * 0.45f + fwd * 0.15f).normalized, w * 0.8f);
                    Aim(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, (-up - right * 0.45f + fwd * 0.15f).normalized, w * 0.8f);
                    Aim(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, (fwd - right * 0.4f).normalized, w * 0.7f);
                    Aim(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, (fwd + right * 0.4f).normalized, w * 0.7f);

                    // every few seconds, throw an arm out in frustration
                    if (Time.time >= _burstAt) { _burstT = 0; _burstArm = Random.Range(0, 3); _burstAt = Time.time + Random.Range(1.8f, 3.5f); }
                    if (_burstT < 1.1f)
                    {
                        _burstT += dt;
                        float b = Mathf.Sin(Mathf.Clamp01(_burstT / 1.1f) * Mathf.PI) * _angryWeight;
                        Vector3 sweep = (fwd * 0.6f + up * 0.45f).normalized;
                        if (_burstArm != 1) Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, (sweep + right * 0.7f).normalized, b);
                        if (_burstArm != 0) Aim(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, (sweep - right * 0.7f).normalized, b);
                    }
                }

                // ---- talking / shouting: arms waving around, head jabbing ----
                if (_talkWeight > 0f)
                {
                    float w = _talkWeight * (_shouting ? 1f : 0.65f);
                    float a = now * (_shouting ? 4.6f : 3.2f);
                    Vector3 r = (fwd * 0.75f + right * (0.25f + 0.55f * Mathf.Sin(a)) + up * (0.15f + 0.45f * Mathf.Abs(Mathf.Sin(a * 0.7f + 1f)))).normalized;
                    Vector3 l = (fwd * 0.75f - right * (0.25f + 0.55f * Mathf.Sin(a * 0.83f + 2f)) + up * (0.05f + 0.4f * Mathf.Abs(Mathf.Sin(a * 0.6f)))).normalized;
                    Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, (r - up * 0.5f).normalized, w);
                    Aim(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, r, w);
                    Aim(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, (l - up * 0.6f).normalized, w * 0.85f);
                    Aim(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, l, w * 0.85f);
                    Bend(HumanBodyBones.Spine, right, (5f + 5f * Mathf.Abs(Mathf.Sin(a * 1.3f))) * w);
                    Bend(HumanBodyBones.Spine, up, 7f * w * Mathf.Sin(a * 0.5f));
                    Bend(HumanBodyBones.Head, right, -6f * w * Mathf.Abs(Mathf.Sin(a * 2.1f)));
                }
            }

            // ---- holding the child's hand ----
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

            // ---- one-off moves ----
            if (_gesture == null) return;
            _t += dt;
            if (_t >= _length) { _gesture = null; return; }
            float k = _t / _length;
            float gw = Mathf.SmoothStep(0, 1, k < 0.2f ? k / 0.2f : k > 0.75f ? (1 - k) / 0.25f : 1f);
            switch (_gesture)
            {
                case "Shout":
                    Bend(HumanBodyBones.Spine, right, 12f * gw);
                    Bend(HumanBodyBones.Head, right, -8f * gw);
                    Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, (fwd + up * 0.35f).normalized, gw * (0.75f + 0.25f * Mathf.Sin(_t * 14f)));
                    break;
                case "Push":
                    Bend(HumanBodyBones.Spine, right, 10f * gw);
                    Aim(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, (fwd + up * 0.15f).normalized, gw);
                    Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, (fwd + up * 0.15f).normalized, gw);
                    Aim(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, fwd, gw);
                    Aim(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, fwd, gw);
                    break;
                case "Grab":
                    Bend(HumanBodyBones.Spine, right, 18f * gw);
                    Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, (fwd - up * 0.35f).normalized, gw);
                    Aim(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, (fwd - up * 0.2f).normalized, gw);
                    break;
                case "PressButton":
                    Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, (fwd - up * 0.1f).normalized, gw);
                    Aim(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, fwd, gw);
                    break;
            }
        }

        void UpdateMouth(bool talking, float now)
        {
            if (_mouth == null) return;
            float target = 0f;
            if (talking)
            {
                // syllable-like flapping: two out-of-step waves, wider when shouting
                float s = Mathf.Abs(Mathf.Sin(now * 11f)) * 0.7f + Mathf.Abs(Mathf.Sin(now * 6.3f + 1f)) * 0.3f;
                target = s * (_shouting ? 1.4f : 1f);
            }
            _mouthAmount = Mathf.MoveTowards(_mouthAmount, target, Time.deltaTime * 14f);
            var scale = new Vector3(_mouthScale.x * (1f - 0.12f * _mouthAmount), _mouthScale.y * (1f + mouthOpen * _mouthAmount), _mouthScale.z);
            _mouth.localScale = scale;
            // keep the mouth centred on the same spot while it stretches
            Vector3 c = _mouthCentre;
            _mouth.localPosition = _mouthPos + _mouth.localRotation * (Vector3.Scale(c, _mouthScale) - Vector3.Scale(c, scale));
        }

        int _hasSpeed = -1;
        bool HasSpeedParam()
        {
            if (_hasSpeed >= 0) return _hasSpeed == 1;
            if (animator == null || animator.runtimeAnimatorController == null) return false;
            _hasSpeed = 0;
            foreach (var p in animator.parameters) if (p.name == "Speed") _hasSpeed = 1;
            return _hasSpeed == 1;
        }

        void Bend(HumanBodyBones bone, Vector3 axis, float degrees)
        {
            var b = animator.GetBoneTransform(bone);
            if (b) b.rotation = Quaternion.AngleAxis(degrees, axis) * b.rotation;
        }

        /// <summary>Turns a bone so it points (from itself towards its child) along dir, by weight w.</summary>
        void Aim(HumanBodyBones bone, HumanBodyBones child, Vector3 dir, float w)
        {
            if (w <= 0f) return;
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
