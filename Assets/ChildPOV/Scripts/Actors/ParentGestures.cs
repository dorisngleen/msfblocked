using UnityEngine;

namespace ChildPOV
{
    /// <summary>
    /// Body language for Mommy and Daddy on top of the Stand / Walk animation, done by bending the bones in code,
    /// so it works on any humanoid model without extra animation clips:
    ///  - Angry (until Calm or hidden): tense stance. While an angry character speaks, their arms wave around:
    ///    sometimes one hand, sometimes the other, sometimes both. So they take turns, moving when it's their line.
    ///  - Talking: the mouth opens and closes (Mouth Open sets how wide).
    ///  - Shout, Push, Grab, PressButton: one-off moves.
    ///  - Stomp: heavy, fast, arm-pumping stomping walk with the head down.
    ///  - HandsOnHips (until HandsDown, Calm, or he takes the child's hand): both fists on his hips, elbows out, leaning in.
    ///  - Hold Target: the right arm reaches for something (Daddy holding the child's hand).
    /// StoryActor plays these when a beat fires the trigger of the same name, and when the character speaks.
    /// </summary>
    public class ParentGestures : MonoBehaviour
    {
        public Animator animator;
        [Tooltip("While set, the left arm reaches for this (Daddy holding the child's hand while pulling them along).")]
        public Transform holdTarget;
        [Tooltip("While holding, hide this character's own left hand (the child's hands show a bigger hand closed round theirs instead).")]
        public bool hideHoldingHand;
        [Tooltip("How wide the mouth opens when talking. 0 = doesn't move, 1 = twice as tall.")]
        [Range(0f, 2f)] public float mouthOpen = 0.55f;
        [Tooltip("How big the arm movements are while speaking angrily.")]
        [Range(0f, 1.5f)] public float armMovement = 1f;

        string _gesture;
        float _t, _length;
        float _stompUntil;
        float _holdWeight, _angryWeight, _talkWeight, _stompWeight;
        bool _angry;
        bool _hips; float _hipsWeight;
        bool _despair, _kneel, _cry; float _despairWeight;
        float _talkUntil; bool _shouting;
        float _switchAt; int _arms;   // 0 = right hand, 1 = left hand, 2 = both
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

        Transform _hiddenHand; Vector3 _handScale;
        void UpdateHiddenHand(bool hide)
        {
            if (hide)
            {
                if (_hiddenHand == null && animator && animator.isHuman)
                {
                    _hiddenHand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
                    if (_hiddenHand) _handScale = _hiddenHand.localScale;
                }
                if (_hiddenHand) _hiddenHand.localScale = _handScale * 0.001f;   // collapses the hand mesh into the wrist
            }
            else if (_hiddenHand)
            {
                _hiddenHand.localScale = _handScale;
                _hiddenHand = null;
            }
        }

        void OnDisable()
        {
            UpdateHiddenHand(false);
            _angry = false; _gesture = null; _talkUntil = 0; _stompUntil = 0; _despair = false; _kneel = false; _cry = false; _despairWeight = 0;
            _angryWeight = _talkWeight = _stompWeight = 0; _hips = false; _hipsWeight = 0;
            if (animator) animator.speed = 1f;
        }

        /// <summary>Returns true if this is one of the built-in gestures.</summary>
        public bool Play(string gesture)
        {
            switch (gesture)
            {
                case "Angry": _angry = true; return true;
                case "Despair": _hips = false; _despair = true; _kneel = false; _cry = false; _angry = false; return true;
                case "Cry": _hips = false; _despair = true; _kneel = false; _cry = true; _angry = false; return true;
                case "Kneel": _hips = false; _despair = true; _kneel = true; _cry = false; _angry = false; return true;
                case "Stand": _despair = false; return true;
                case "WipeFace": _length = 1.8f; break;
                case "Calm": _angry = false; _hips = false; return true;
                case "HandsOnHips": _hips = true; _angry = true; return true;
                case "HandsDown": _hips = false; return true;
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
            _switchAt = 0;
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
            if (holdTarget) _hips = false;   // he lets go of his hips to take the child's hand
            _hipsWeight = Mathf.MoveTowards(_hipsWeight, _hips ? 1f : 0f, dt * 3f);
            float freeArms = 1f - _hipsWeight;   // the angry arm-waving gives way to the hands-on-hips pose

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
                // ---- angry stance while listening: tense, arms held stiff, small fidgets ----
                if (_angryWeight > 0f)
                {
                    float w = _angryWeight * (1f - _talkWeight) * 0.6f * freeArms;
                    Bend(HumanBodyBones.Spine, right, 4f * w);
                    Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, (-up + right * 0.35f + fwd * 0.1f).normalized, w);
                    Aim(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, (-up - right * 0.35f + fwd * 0.1f).normalized, w);
                    Aim(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, (fwd - right * 0.5f - up * 0.2f).normalized, w);
                    Aim(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, (fwd + right * 0.5f - up * 0.2f).normalized, w);
                }

                // ---- speaking angrily: one hand, the other, or both, switching every second or so ----
                if (_talkWeight > 0f)
                {
                    if (Time.time >= _switchAt)
                    {
                        int next = Random.Range(0, 3);
                        _arms = next == _arms ? (next + 1) % 3 : next;
                        _switchAt = Time.time + Random.Range(0.8f, 1.6f);
                    }
                    float w = _talkWeight * armMovement * (_shouting ? 1f : 0.65f) * freeArms;
                    float a = now * (_shouting ? 4.6f : 3.2f);
                    Vector3 r = (fwd * 0.75f + right * (0.25f + 0.55f * Mathf.Sin(a)) + up * (0.15f + 0.45f * Mathf.Abs(Mathf.Sin(a * 0.7f + 1f)))).normalized;
                    Vector3 l = (fwd * 0.75f - right * (0.25f + 0.55f * Mathf.Sin(a * 0.83f + 2f)) + up * (0.05f + 0.4f * Mathf.Abs(Mathf.Sin(a * 0.6f)))).normalized;
                    float wr = _arms != 1 ? w : w * 0.15f;
                    float wl = _arms != 0 ? w : w * 0.15f;
                    Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, (r - up * 0.5f).normalized, wr);
                    Aim(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, r, wr);
                    Aim(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, (l - up * 0.5f).normalized, wl);
                    Aim(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, l, wl);
                    Bend(HumanBodyBones.Spine, right, (5f + 5f * Mathf.Abs(Mathf.Sin(a * 1.3f))) * w);
                    Bend(HumanBodyBones.Spine, up, 7f * w * Mathf.Sin(a * 0.5f));
                    Bend(HumanBodyBones.Head, right, -6f * w * Mathf.Abs(Mathf.Sin(a * 2.1f)));
                    Bend(HumanBodyBones.Head, up, 6f * w * Mathf.Sin(a * 1.7f));
                }
            }

            // ---- hands on hips: fists on the sides of the hips (just outside the body), elbows out and a little back ----
            if (_hipsWeight > 0f) HandsOnHips(Mathf.SmoothStep(0f, 1f, _hipsWeight), fwd, right, up);

            // ---- crouched down, head in his hands (after Mommy storms out) ----
            _despairWeight = Mathf.MoveTowards(_despairWeight, _despair ? 1f : 0f, dt * 1.1f);
            if (_despairWeight > 0f) Crouch(Mathf.SmoothStep(0f, 1f, _despairWeight), now, fwd, right, up);

            // ---- holding the child's hand: arm hangs back towards the child, his own hand closes round theirs ----
            UpdateHiddenHand(hideHoldingHand && holdTarget && _holdWeight > 0.3f);
            if (_holdWeight > 0f && holdTarget)
            {
                var shoulder = animator.GetBoneTransform(HumanBodyBones.LeftUpperArm);
                if (shoulder)
                {
                    Vector3 to = (holdTarget.position - shoulder.position).normalized;
                    Aim(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, to, _holdWeight);
                    Aim(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, to, _holdWeight);
                    Aim(HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal, to, _holdWeight);
                    CloseHand(_holdWeight);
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
                    Aim(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, (fwd - up * 0.35f).normalized, gw);
                    Aim(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, (fwd - up * 0.2f).normalized, gw);
                    break;
                case "WipeFace":
                {
                    var headB = animator.GetBoneTransform(HumanBodyBones.Head);
                    if (headB)
                    {
                        float s = BodyScale();
                        Vector3 face = headB.position + fwd * 0.11f * s + up * 0.02f * s + right * (0.035f * s * Mathf.Sin(k * Mathf.PI * 4f));
                        TwoBone(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, face, (-up - fwd * 0.3f + right * 0.6f), gw);
                        Aim(HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal, (up - right * 0.4f).normalized, gw * 0.8f);
                        Bend(HumanBodyBones.Head, right, 8f * gw);
                    }
                    break;
                }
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

        [Tooltip("How far the fingers close round the child's hand while holding it (degrees).")]
        public float holdCurl = 70f;

        static readonly HumanBodyBones[] LeftFingers =
        {
            HumanBodyBones.LeftIndexProximal, HumanBodyBones.LeftIndexIntermediate, HumanBodyBones.LeftIndexDistal,
            HumanBodyBones.LeftMiddleProximal, HumanBodyBones.LeftMiddleIntermediate, HumanBodyBones.LeftMiddleDistal,
            HumanBodyBones.LeftRingProximal, HumanBodyBones.LeftRingIntermediate, HumanBodyBones.LeftRingDistal,
            HumanBodyBones.LeftLittleProximal, HumanBodyBones.LeftLittleIntermediate, HumanBodyBones.LeftLittleDistal,
        };

        /// <summary>Turns the left hand thumb-up and curls its fingers into a loose fist (round the child's hand).</summary>
        void CloseHand(float w)
        {
            var hand = animator.GetBoneTransform(HumanBodyBones.LeftHand);
            var mid = animator.GetBoneTransform(HumanBodyBones.LeftMiddleProximal);
            var index = animator.GetBoneTransform(HumanBodyBones.LeftIndexProximal);
            var little = animator.GetBoneTransform(HumanBodyBones.LeftLittleProximal);
            if (hand == null || mid == null || index == null || little == null) return;
            Vector3 along = (mid.position - hand.position).normalized;
            Vector3 across = Vector3.ProjectOnPlane(index.position - little.position, along);
            Vector3 want = Vector3.ProjectOnPlane(Vector3.up, along);
            if (across.sqrMagnitude > 1e-8f && want.sqrMagnitude > 1e-8f)
                hand.rotation = Quaternion.AngleAxis(Vector3.SignedAngle(across, want, along) * w, along) * hand.rotation;
            Vector3 axis = (index.position - little.position).normalized;
            for (int i = 0; i < LeftFingers.Length; i++)
            {
                var b = animator.GetBoneTransform(LeftFingers[i]);
                if (b) b.rotation = Quaternion.AngleAxis(-holdCurl * w * (i % 3 == 0 ? 0.8f : 1f), axis) * b.rotation;
            }
            foreach (var tb in new[] { HumanBodyBones.LeftThumbIntermediate, HumanBodyBones.LeftThumbDistal })
            {
                var b = animator.GetBoneTransform(tb);
                if (b) b.rotation = Quaternion.AngleAxis(-30f * w, along) * b.rotation;
            }
        }

        float BodyScale()
        {
            var headB = animator.GetBoneTransform(HumanBodyBones.Head);
            return headB ? Mathf.Max(0.5f, (headB.position.y - transform.position.y) / 1.55f) : 1f;
        }

        /// <summary>Squats down on his heels, leans over and holds his head in both hands, shoulders shaking a little.
        /// Cry: the same, but standing where he is, face in his hands, shoulders shaking.</summary>
        void Crouch(float w, float now, Vector3 fwd, Vector3 right, Vector3 up)
        {
            if (_cry) { Cry(w, now, fwd, right, up); return; }
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            var footL = animator.GetBoneTransform(HumanBodyBones.LeftFoot);
            var footR = animator.GetBoneTransform(HumanBodyBones.RightFoot);
            if (hips == null || footL == null || footR == null) return;
            float s = BodyScale();
            Vector3 fl = footL.position, fr = footR.position;   // feet stay planted
            hips.position += (-up * 0.48f * s - fwd * 0.06f * s) * w;
            TwoBone(HumanBodyBones.LeftUpperLeg, HumanBodyBones.LeftLowerLeg, HumanBodyBones.LeftFoot, fl, fwd - right * 0.25f, 1f);
            TwoBone(HumanBodyBones.RightUpperLeg, HumanBodyBones.RightLowerLeg, HumanBodyBones.RightFoot, fr, fwd + right * 0.25f, 1f);
            float sob = Mathf.Sin(now * 5.5f) * 0.5f + Mathf.Sin(now * 9f) * 0.25f;
            if (_kneel)
            {
                // down at the child's height, upright and gentle, hands resting forward on his knees
                Bend(HumanBodyBones.Spine, right, 12f * w);
                Bend(HumanBodyBones.Head, right, -4f * w);
                Aim(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, (-up + fwd * 0.9f - right * 0.15f).normalized, w);
                Aim(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, (-up + fwd * 0.9f + right * 0.15f).normalized, w);
                Aim(HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, (fwd - up * 0.3f).normalized, w);
                Aim(HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, (fwd - up * 0.3f).normalized, w);
                return;
            }
            Bend(HumanBodyBones.Spine, right, (36f + 2.5f * sob) * w);
            Bend(HumanBodyBones.Chest, right, 14f * w);
            Bend(HumanBodyBones.Head, right, 22f * w);
            var headB = animator.GetBoneTransform(HumanBodyBones.Head);
            if (headB == null) return;
            Vector3 face = headB.position + fwd * 0.08f * s + up * 0.03f * s;
            TwoBone(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, face - right * 0.065f * s, -up + fwd * 0.2f - right * 0.7f, w);
            TwoBone(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, face + right * 0.065f * s, -up + fwd * 0.2f + right * 0.7f, w);
            Aim(HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal, (up + right * 0.25f + fwd * 0.1f).normalized, w * 0.8f);
            Aim(HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal, (up - right * 0.25f + fwd * 0.1f).normalized, w * 0.8f);
        }

        [Tooltip("Hands on hips: how far out from the middle of the hips the hands sit (m, for a 1.55 m-tall head). Raise it if the hands sink into the body.")]
        public float hipsHandOut = 0.175f;
        [Tooltip("Hands on hips: how far above the hip bone the hands sit (m).")]
        public float hipsHandUp = 0.1f;

        void HandsOnHips(float w, Vector3 fwd, Vector3 right, Vector3 up)
        {
            var hips = animator.GetBoneTransform(HumanBodyBones.Hips);
            if (hips == null) return;
            float s = BodyScale();
            Bend(HumanBodyBones.Spine, right, 6f * w);    // leans in towards the child
            Bend(HumanBodyBones.Head, right, 10f * w);    // glaring down
            for (int sd = -1; sd <= 1; sd += 2)
            {
                bool left = sd < 0; Vector3 side = right * sd;
                Vector3 target = hips.position + side * hipsHandOut * s + up * hipsHandUp * s;
                Vector3 elbow = side - fwd * 0.35f;
                if (left) TwoBone(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, target, elbow, w);
                else TwoBone(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, target, elbow, w);
                // the back of the hand faces out, fingers pointing forward and down along the hip
                Vector3 fingers = (fwd * 0.55f - up * 0.75f - side * 0.15f).normalized;
                if (left) Aim(HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal, fingers, w * 0.9f);
                else Aim(HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal, fingers, w * 0.9f);
            }
        }

        void Cry(float w, float now, Vector3 fwd, Vector3 right, Vector3 up)
        {
            float s = BodyScale();
            float sob = Mathf.Sin(now * 5.5f) * 0.5f + Mathf.Sin(now * 9f) * 0.25f;
            Bend(HumanBodyBones.Spine, right, (14f + 2.5f * sob) * w);
            Bend(HumanBodyBones.Chest, right, (8f + 1.5f * sob) * w);
            Bend(HumanBodyBones.Head, right, 24f * w);
            var headB = animator.GetBoneTransform(HumanBodyBones.Head);
            if (headB == null) return;
            Vector3 face = headB.position + fwd * 0.09f * s + up * 0.02f * s + up * 0.006f * sob * s;
            TwoBone(HumanBodyBones.LeftUpperArm, HumanBodyBones.LeftLowerArm, HumanBodyBones.LeftHand, face - right * 0.06f * s, -up + fwd * 0.3f - right * 0.6f, w);
            TwoBone(HumanBodyBones.RightUpperArm, HumanBodyBones.RightLowerArm, HumanBodyBones.RightHand, face + right * 0.06f * s, -up + fwd * 0.3f + right * 0.6f, w);
            Aim(HumanBodyBones.LeftHand, HumanBodyBones.LeftMiddleProximal, (up + right * 0.25f + fwd * 0.1f).normalized, w * 0.8f);
            Aim(HumanBodyBones.RightHand, HumanBodyBones.RightMiddleProximal, (up - right * 0.25f + fwd * 0.1f).normalized, w * 0.8f);
        }

        /// <summary>Bends a limb (upper, lower, end) so the end reaches target, the middle joint pointing towards hint.</summary>
        void TwoBone(HumanBodyBones upper, HumanBodyBones lower, HumanBodyBones end, Vector3 target, Vector3 hint, float w)
        {
            if (w <= 0f) return;
            var a = animator.GetBoneTransform(upper);
            var b = animator.GetBoneTransform(lower);
            var c = animator.GetBoneTransform(end);
            if (a == null || b == null || c == null) return;
            float la = (b.position - a.position).magnitude, lb = (c.position - b.position).magnitude;
            if (la < 1e-4f || lb < 1e-4f) return;
            Vector3 toT = target - a.position;
            float d = Mathf.Clamp(toT.magnitude, Mathf.Abs(la - lb) + 1e-3f, (la + lb) * 0.999f);
            Vector3 dir = toT.sqrMagnitude > 1e-8f ? toT.normalized : (c.position - a.position).normalized;
            float cosA = Mathf.Clamp((la * la + d * d - lb * lb) / (2f * la * d), -1f, 1f);
            Vector3 bend = Vector3.ProjectOnPlane(hint, dir);
            if (bend.sqrMagnitude < 1e-6f) bend = Vector3.ProjectOnPlane(Vector3.up, dir);
            bend.Normalize();
            float angA = Mathf.Acos(cosA);
            Vector3 mid = a.position + (dir * Mathf.Cos(angA) + bend * Mathf.Sin(angA)) * la;
            a.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(b.position - a.position, mid - a.position), w) * a.rotation;
            b.rotation = Quaternion.Slerp(Quaternion.identity, Quaternion.FromToRotation(c.position - b.position, a.position + dir * d - b.position), w) * b.rotation;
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
