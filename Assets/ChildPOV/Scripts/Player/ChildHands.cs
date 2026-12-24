using System.Collections.Generic;
using UnityEngine;

namespace ChildPOV
{
    /// <summary>
    /// The child's own hands. In VR they follow the controllers. Without a headset they rest low in the view.
    /// When Daddy pulls the child along, his left arm reaches back (ParentGestures) and the child's right hand
    /// sits inside his palm, fingers curled, with Daddy's fingers closed round it and the child's arm stretched
    /// out from the shoulder. It stays in his hand the whole way.
    /// When fumbling with the laces, both arms reach all the way down to the shoes.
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
        [Tooltip("Not used any more: the hand always stays in Daddy's hand. Kept so older scenes still load.")]
        public float maxReach = 0.75f;

        Transform _right, _left, _armR, _armL, _grip, _reachFor;
        readonly List<Transform> _fingersR = new List<Transform>();
        readonly List<Transform> _fingersL = new List<Transform>();
        StoryActor _puller;

        public bool IsPulled => _puller != null;
        public bool IsFumbling => _fumbleAt != null && Time.time < _fumbleUntil;

        Transform _fumbleAt; float _fumbleUntil, _fumbleStart;

        /// <summary>Both hands go down to the shoes and fumble frantically at the laces for a while.</summary>
        public void Fumble(Transform at, float seconds)
        {
            _fumbleAt = at; _fumbleStart = Time.time; _fumbleUntil = Time.time + seconds;
        }

        public void StopFumbling() { _fumbleAt = null; }

        void Awake()
        {
            if (rig == null) rig = GetComponent<PlayerRig>();
            _right = BuildHand("Child Hand R", false, _fingersR);
            _left = BuildHand("Child Hand L", true, _fingersL);
            _armR = Limb("Child Arm R (reaching)");
            _armL = Limb("Child Arm L (reaching)");
            _grip = BuildGrip();
            _reachFor = new GameObject("Child Hand Target (Daddy reaches here)").transform;
            _reachFor.SetParent(transform, false);
        }

        /// <summary>Daddy takes the child's right hand.</summary>
        public void Pull(StoryActor by)
        {
            _puller = by;
            _grip.gameObject.SetActive(true);
            var g = by ? by.Gestures : null;
            if (g) g.holdTarget = _reachFor;
        }

        public void Release()
        {
            if (_puller && _puller.Gestures) _puller.Gestures.holdTarget = null;
            _puller = null;
            _grip.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (rig == null || rig.head == null) return;
            bool vr = rig.HeadsetActive;
            Transform head = rig.head;
            Vector3 flatFwd = head.forward; flatFwd.y = 0; flatFwd = flatFwd.sqrMagnitude < 1e-4f ? transform.forward : flatFwd.normalized;
            Vector3 flatRight = Vector3.Cross(Vector3.up, flatFwd);
            Vector3 shoulderR = head.position - Vector3.up * 0.2f + flatRight * 0.12f - flatFwd * 0.04f;
            Vector3 shoulderL = head.position - Vector3.up * 0.2f - flatRight * 0.12f - flatFwd * 0.04f;

            if (IsFumbling)
            {
                FumbleHands(flatFwd);
                Curl(_fingersR, 0.35f); Curl(_fingersL, 0.35f);
                Stretch(_armL, shoulderL, Wrist(_left));
                Stretch(_armR, shoulderR, Wrist(_right));
                return;
            }
            _armL.gameObject.SetActive(false);
            Curl(_fingersL, 0f);

            // left hand: controller in VR, resting low in view otherwise
            Place(_left, vr ? Tracked("Left Hand") : null, head, desktopLeft);

            if (_puller == null)
            {
                Place(_right, vr ? Tracked("Right Hand") : null, head, desktopRight);
                Curl(_fingersR, 0f);
                _armR.gameObject.SetActive(false);
                return;
            }

            // Pulled. Daddy's left arm aims at a point in front of the child's shoulder (ParentGestures).
            Vector3 dadSide = _puller.transform.position + Vector3.up * 0.85f;
            Vector3 toDad = dadSide - shoulderR;
            _reachFor.position = shoulderR + (toDad.sqrMagnitude > 1e-4f ? toDad.normalized : flatFwd) * 0.4f;

            // The child's hand goes into Daddy's palm, wherever it is, and the arm stretches out to it.
            Vector3 palm = _puller.HoldingPalmPosition;
            Vector3 dir = palm - shoulderR;
            dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : flatFwd;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up) * Quaternion.Euler(0, 0, 90f);   // palm sideways, like holding hands
            _right.SetParent(transform, true);
            _right.rotation = rot;
            _right.position = palm - rot * new Vector3(0, 0, 0.035f * handScale);
            Curl(_fingersR, 1f);

            _grip.SetPositionAndRotation(palm, rot);
            Stretch(_armR, shoulderR, Wrist(_right));
        }

        Vector3 Wrist(Transform hand) => hand.position - hand.rotation * new Vector3(0, 0, 0.03f * handScale);

        void FumbleHands(Vector3 flatFwd)
        {
            float t = Time.time - _fumbleStart;
            float reach = Mathf.Clamp01(t / 0.5f);                 // hands go down in half a second
            Vector3 c = _fumbleAt.position + Vector3.up * 0.06f;
            Vector3 toHead = rig.head.position - c; toHead.y = 0;
            Vector3 back = toHead.sqrMagnitude > 1e-4f ? toHead.normalized : -flatFwd;
            Vector3 side = Vector3.Cross(Vector3.up, back);
            for (int i = 0; i < 2; i++)
            {
                var h = i == 0 ? _left : _right;
                float s = i == 0 ? -1f : 1f, ph = t * (i == 0 ? 13f : 15.5f) + i * 1.7f;
                // quick, messy tugging at the laces: in and out, up and down, side to side, never settling
                Vector3 p = c + side * s * (0.06f + 0.045f * Mathf.Sin(ph * 0.7f))
                              + back * (0.03f * Mathf.Sin(ph))
                              + Vector3.up * (0.035f * Mathf.Abs(Mathf.Sin(ph * 1.3f)) + 0.02f * Mathf.PerlinNoise(t * 6f, i * 3.1f));
                Vector3 rest = rig.head.TransformPoint(i == 0 ? desktopLeft : desktopRight);
                h.SetParent(transform, true);
                // fingers point at the laces, from where the child is kneeling
                Vector3 fwd = c - rig.head.position;
                h.rotation = Quaternion.LookRotation(fwd.normalized, back) * Quaternion.Euler(0, 0, s * (20f + 25f * Mathf.Sin(ph * 1.1f)));
                // the fingertips are on the laces, so the hand's centre sits a little behind the point
                h.position = Vector3.Lerp(rest, p - h.rotation * new Vector3(0, 0, 0.06f * handScale), reach);
            }
        }

        static void Curl(List<Transform> knuckles, float amount)
        {
            foreach (var k in knuckles) k.localRotation = Quaternion.Euler(80f * amount, 0, 0);
        }

        static void Stretch(Transform arm, Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            if (d.sqrMagnitude < 1e-4f) { arm.gameObject.SetActive(false); return; }
            arm.gameObject.SetActive(true);
            arm.position = (from + to) * 0.5f;
            arm.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
            arm.localScale = new Vector3(0.05f, 0.05f, d.magnitude);
        }

        Transform Tracked(string name)
        {
            if (_tracked == null) _tracked = new Dictionary<string, Transform>();
            if (_tracked.TryGetValue(name, out var t) && t) return t;
            foreach (var c in GetComponentsInChildren<Transform>(true)) if (c.name == name) { _tracked[name] = c; return c; }
            if (name == "Right Hand" && rig.rightHand) return _tracked[name] = rig.rightHand;
            return null;
        }
        Dictionary<string, Transform> _tracked;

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

        // ---------- a low-poly child hand (palm, four fingers, thumb), fingers along +Z, palm facing -Y ----------
        Transform BuildHand(string name, bool left, List<Transform> knuckles)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            float s = handScale, m = left ? -1 : 1;
            Part("Palm", root, new Vector3(0, 0, 0.03f) * s, new Vector3(0.055f, 0.02f, 0.06f) * s, skin);
            for (int i = 0; i < 4; i++)
            {
                float x = (-0.02f + i * 0.0135f) * s;
                float len = (i == 0 || i == 3 ? 0.032f : 0.04f) * s;
                // each finger hangs off a knuckle so it can curl
                var knuckle = new GameObject("Knuckle " + i).transform;
                knuckle.SetParent(root, false);
                knuckle.localPosition = new Vector3(x, 0, 0.06f * s);
                Part("Finger " + i, knuckle, new Vector3(0, 0, len / 2), new Vector3(0.011f * s, 0.013f * s, len), skin);
                knuckles.Add(knuckle);
            }
            var thumb = Part("Thumb", root, new Vector3(-0.034f * m, 0, 0.035f) * s, new Vector3(0.012f, 0.013f, 0.032f) * s, skin);
            thumb.transform.localRotation = Quaternion.Euler(0, -35f * m, 0);
            Part("Sleeve Cuff", root, new Vector3(0, 0, -0.02f) * s, new Vector3(0.06f, 0.045f, 0.05f) * s, sleeve);
            return root;
        }

        /// <summary>A sleeve that can be stretched from shoulder to wrist (scaled along Z).</summary>
        Transform Limb(string name)
        {
            var a = new GameObject(name).transform;
            a.SetParent(transform, false);
            var tube = Part("Sleeve", a, Vector3.zero, new Vector3(1f, 0.5f, 1f), sleeve, PrimitiveType.Capsule);
            tube.transform.localRotation = Quaternion.Euler(90f, 0, 0);   // capsule's long axis onto Z
            a.gameObject.SetActive(false);
            return a;
        }

        /// <summary>
        /// Daddy's big hand closed round the child's, in the child hand's space (+Z along the child's fingers,
        /// the child's palm facing -Y): Daddy's palm underneath, four fingers wrapped over the back, thumb across.
        /// </summary>
        Transform BuildGrip()
        {
            var g = new GameObject("Daddy's Grip").transform;
            g.SetParent(transform, false);
            var gm = grownUpSkin ? grownUpSkin : skin;
            Part("Daddy Palm", g, new Vector3(0, -0.024f, 0.005f), new Vector3(0.1f, 0.03f, 0.11f), gm, PrimitiveType.Sphere);
            for (int i = 0; i < 4; i++)
            {
                // fingers run across the back of the child's hand and curl down the far side
                float z = -0.018f + i * 0.019f;
                var f = Part("Daddy Finger " + i, g, new Vector3(0.006f, 0.017f, z), new Vector3(0.019f, 0.042f, 0.019f), gm, PrimitiveType.Capsule);
                f.transform.localRotation = Quaternion.Euler(0, 0, 90f);
                var tip = Part("Daddy Fingertip " + i, g, new Vector3(0.046f, -0.002f, z), new Vector3(0.018f, 0.02f, 0.018f), gm, PrimitiveType.Capsule);
                tip.transform.localRotation = Quaternion.Euler(0, 0, 15f);
            }
            var thumb = Part("Daddy Thumb", g, new Vector3(-0.04f, 0.012f, 0.02f), new Vector3(0.021f, 0.03f, 0.021f), gm, PrimitiveType.Capsule);
            thumb.transform.localRotation = Quaternion.Euler(70f, 0, -20f);
            g.gameObject.SetActive(false);
            return g;
        }

        static GameObject Part(string name, Transform parent, Vector3 pos, Vector3 size, Material mat, PrimitiveType shape = PrimitiveType.Cube)
        {
            var go = GameObject.CreatePrimitive(shape);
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
