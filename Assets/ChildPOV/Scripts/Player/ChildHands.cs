using UnityEngine;

namespace ChildPOV
{
    /// <summary>
    /// The child's own hands. In VR they follow the controllers. Without a headset they rest low in the view.
    /// When Daddy pulls the child along, his left arm reaches back (ParentGestures) and the child's right hand
    /// sits inside his hand, with the arm stretched out from the shoulder and Daddy's fingers wrapped round it.
    /// Runs after ParentGestures so the hand lands where Daddy's hand ends up this frame.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class ChildHands : MonoBehaviour
    {
        public PlayerRig rig;
        public Material skin;
        public Material sleeve;
        [Tooltip("Hand size. 1 = a young child's hand (about 12 cm long).")]
        public float handScale = 1f;
        [Header("Keyboard view: where the hands rest (local to the camera)")]
        public Vector3 desktopRight = new Vector3(0.15f, -0.27f, 0.33f);
        public Vector3 desktopLeft = new Vector3(-0.15f, -0.27f, 0.33f);

        [Tooltip("Colour of Daddy's fingers wrapped round the child's hand.")]
        public Material grownUpSkin;
        [Tooltip("How far the child's arm can stretch towards Daddy's hand (m).")]
        public float maxReach = 0.75f;

        Transform _right, _left, _arm, _grip, _reachFor;
        StoryActor _puller;

        public bool IsPulled => _puller != null;
        public bool IsFumbling => _fumbleAt != null && Time.time < _fumbleUntil;

        Transform _fumbleAt; float _fumbleUntil, _fumbleStart;

        /// <summary>Both hands go down to a shoe and fumble frantically at the laces for a while.</summary>
        public void Fumble(Transform at, float seconds)
        {
            _fumbleAt = at; _fumbleStart = Time.time; _fumbleUntil = Time.time + seconds;
        }

        public void StopFumbling() { _fumbleAt = null; }

        void Awake()
        {
            if (rig == null) rig = GetComponent<PlayerRig>();
            _right = BuildHand("Child Hand R", false);
            _left = BuildHand("Child Hand L", true);
            _arm = Part("Child Arm (when pulled)", null, Vector3.zero, Vector3.one, sleeve).transform;
            _arm.SetParent(transform, false);
            _arm.gameObject.SetActive(false);
            _grip = new GameObject("Daddy's Grip").transform;
            _grip.SetParent(transform, false);
            var gm = grownUpSkin ? grownUpSkin : skin;
            Part("Fingers", _grip, new Vector3(0, 0.012f, 0.0f), new Vector3(0.085f, 0.03f, 0.075f), gm);
            Part("Palm", _grip, new Vector3(0, -0.02f, 0.0f), new Vector3(0.08f, 0.028f, 0.085f), gm);
            Part("Thumb", _grip, new Vector3(0.045f, 0, 0.01f), new Vector3(0.022f, 0.05f, 0.05f), gm);
            _grip.gameObject.SetActive(false);
            _reachFor = new GameObject("Child Hand Target (Daddy reaches here)").transform;
            _reachFor.SetParent(transform, false);
        }

        /// <summary>Daddy takes the child's right hand.</summary>
        public void Pull(StoryActor by)
        {
            _puller = by;
            _arm.gameObject.SetActive(true);
            _grip.gameObject.SetActive(true);
            var g = by ? by.Gestures : null;
            if (g) g.holdTarget = _reachFor;
        }

        public void Release()
        {
            if (_puller && _puller.Gestures) _puller.Gestures.holdTarget = null;
            _puller = null;
            _arm.gameObject.SetActive(false);
            _grip.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (rig == null || rig.head == null) return;
            bool vr = rig.HeadsetActive;
            Transform head = rig.head;
            Vector3 flatFwd = head.forward; flatFwd.y = 0; flatFwd = flatFwd.sqrMagnitude < 1e-4f ? transform.forward : flatFwd.normalized;
            Vector3 flatRight = Vector3.Cross(Vector3.up, flatFwd);

            if (IsFumbling) { FumbleHands(); return; }

            // left hand: controller in VR, resting low in view otherwise
            Place(_left, vr ? Tracked("Left Hand") : null, head, desktopLeft);

            if (_puller == null)
            {
                Place(_right, vr ? Tracked("Right Hand") : null, head, desktopRight);
                return;
            }

            // Pulled. Daddy's left arm aims at a point just in front of the child's shoulder (ParentGestures).
            Vector3 shoulder = head.position - Vector3.up * 0.22f + flatRight * 0.13f;
            Vector3 dadSide = _puller.transform.position + Vector3.up * 0.85f;
            Vector3 toDad = dadSide - shoulder;
            _reachFor.position = shoulder + (toDad.sqrMagnitude > 1e-4f ? toDad.normalized : flatFwd) * 0.35f;

            // The child's hand goes where Daddy's hand actually is (as far as the arm can stretch).
            Vector3 grip = _puller.HoldingHandPosition;
            Vector3 toGrip = grip - shoulder;
            Vector3 dir = toGrip.sqrMagnitude > 1e-4f ? toGrip.normalized : flatFwd;
            float reach = Mathf.Min(toGrip.magnitude, maxReach);
            Vector3 hand = shoulder + dir * reach;
            Vector3 wrist = hand - dir * 0.06f * handScale;

            _right.SetParent(transform, true);
            _right.rotation = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0, 0, 90f);   // palm sideways, like holding hands
            _right.position = hand - _right.rotation * new Vector3(0, 0, 0.05f * handScale);

            _grip.position = hand;
            _grip.rotation = _right.rotation;

            _arm.position = (shoulder + wrist) * 0.5f;
            _arm.rotation = Quaternion.LookRotation(dir, Vector3.up);
            _arm.localScale = new Vector3(0.055f, 0.055f, Mathf.Max(0.01f, Vector3.Distance(shoulder, wrist)));
        }

        void FumbleHands()
        {
            float t = Time.time - _fumbleStart;
            float reach = Mathf.Clamp01(t / 0.5f);                 // hands go down in half a second
            Vector3 c = _fumbleAt.position + Vector3.up * 0.07f;
            Vector3 toHead = rig.head.position - c; toHead.y = 0;
            Vector3 back = toHead.sqrMagnitude > 1e-4f ? toHead.normalized : -transform.forward;
            Vector3 side = Vector3.Cross(Vector3.up, back);
            for (int i = 0; i < 2; i++)
            {
                var h = i == 0 ? _left : _right;
                float s = i == 0 ? -1f : 1f, ph = t * (i == 0 ? 13f : 15.5f) + i * 1.7f;
                // quick, messy tugging: in and out, up and down, side to side, never settling
                Vector3 p = c + side * s * (0.06f + 0.035f * Mathf.Sin(ph * 0.7f))
                              + back * (0.06f + 0.03f * Mathf.Sin(ph))
                              + Vector3.up * (0.03f * Mathf.Abs(Mathf.Sin(ph * 1.3f)) + 0.02f * Mathf.PerlinNoise(t * 6f, i * 3.1f));
                Vector3 rest = rig.head.TransformPoint(i == 0 ? desktopLeft : desktopRight);
                h.SetParent(transform, true);
                h.position = Vector3.Lerp(rest, p, reach);
                Vector3 fwd = (c - h.position) + Vector3.down * 0.05f;
                if (fwd.sqrMagnitude < 1e-4f) fwd = -back;
                h.rotation = Quaternion.LookRotation(fwd.normalized, back) * Quaternion.Euler(0, 0, s * (20f + 25f * Mathf.Sin(ph * 1.1f)));
            }
        }

        Transform Tracked(string name)
        {
            if (side == null) side = new System.Collections.Generic.Dictionary<string, Transform>();
            if (side.TryGetValue(name, out var t) && t) return t;
            foreach (var c in GetComponentsInChildren<Transform>(true)) if (c.name == name) { side[name] = c; return c; }
            if (name == "Right Hand" && rig.rightHand) return side[name] = rig.rightHand;
            return null;
        }
        System.Collections.Generic.Dictionary<string, Transform> side;

        static void Place(Transform hand, Transform tracked, Transform head, Vector3 desktopLocal)
        {
            if (tracked)
            {
                if (hand.parent != tracked) hand.SetParent(tracked, false);
                hand.localPosition = Vector3.zero; hand.localRotation = Quaternion.identity;
            }
            else
            {
                if (hand.parent != head) hand.SetParent(head, false);
                hand.localPosition = desktopLocal; hand.localRotation = Quaternion.Euler(25f, 0, 0);
            }
        }

        // ---------- a simple low-poly child hand (palm, four fingers, thumb), fingers along +Z ----------
        Transform BuildHand(string name, bool left)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            float s = handScale, m = left ? -1 : 1;
            Part("Palm", root, new Vector3(0, 0, 0.03f) * s, new Vector3(0.055f, 0.02f, 0.06f) * s, skin);
            for (int i = 0; i < 4; i++)
            {
                float x = (-0.02f + i * 0.0135f) * s;
                float len = (i == 0 || i == 3 ? 0.032f : 0.04f) * s;
                Part("Finger " + i, root, new Vector3(x, 0, 0.06f * s + len / 2), new Vector3(0.011f * s, 0.013f * s, len), skin);
            }
            var thumb = Part("Thumb", root, new Vector3(-0.034f * m, 0, 0.035f) * s, new Vector3(0.012f, 0.013f, 0.032f) * s, skin);
            thumb.transform.localRotation = Quaternion.Euler(0, -35f * m, 0);
            Part("Sleeve Cuff", root, new Vector3(0, 0, -0.02f) * s, new Vector3(0.06f, 0.045f, 0.05f) * s, sleeve);
            return root;
        }

        static GameObject Part(string name, Transform parent, Vector3 pos, Vector3 size, Material mat)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.name = name;
            if (parent) go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = size;
            if (mat) go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
