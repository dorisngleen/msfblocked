using System.Collections.Generic;
using UnityEngine;

namespace ChildPOV
{
    /// <summary>
    /// The child's own hands (smooth meshes from Resources/Meshes). In VR they follow the controllers.
    /// Without a headset they rest low in the view.
    /// When Daddy pulls the child along, his own hand is hidden and replaced by a big hand closed round the
    /// child's fist; the child's sleeve runs back from it to the bottom of the view.
    /// When fumbling with the laces, both hands pinch and tug at the knot from either side.
    /// Runs after ParentGestures so the hand lands where Daddy's hand ends up this frame.
    /// </summary>
    [DefaultExecutionOrder(100)]
    public class ChildHands : MonoBehaviour
    {
        public PlayerRig rig;
        public Material skin;
        public Material sleeve;
        [Tooltip("Hand size. 1 = as modelled (a small child's hand).")]
        public float handScale = 1f;
        [Header("Keyboard view: where the hands rest (local to the camera)")]
        public Vector3 desktopRight = new Vector3(0.15f, -0.27f, 0.33f);
        public Vector3 desktopLeft = new Vector3(-0.15f, -0.27f, 0.33f);

        [Tooltip("Colour of Daddy's hand closed round the child's.")]
        public Material grownUpSkin;
        [Tooltip("How thick the child's sleeves are when the arms reach out (m).")]
        public float armThickness = 0.05f;
        [Tooltip("Not used any more. Kept so older scenes still load.")]
        public float maxReach = 0.75f;

        // Where Daddy's wrist is in the grip mesh's space (the grip mesh is modelled round the child's fist).
        static readonly Vector3 GripWrist = new Vector3(-0.099f, -0.06f, 0.026f);

        Hand _r, _l;
        Transform _armR, _armL, _grip, _reachFor;
        StoryActor _puller;

        public bool IsPulled => _puller != null;
        public bool IsFumbling => _fumbleAt != null && Time.time < _fumbleUntil;

        Transform _fumbleAt; float _fumbleUntil, _fumbleStart;

        class Hand
        {
            public Transform root; public MeshFilter mesh; public string side;
            public void Pose(string pose) { var m = MeshLib.Get("child_hand_" + pose + "_" + side); if (m && mesh.sharedMesh != m) mesh.sharedMesh = m; }
        }

        /// <summary>Both hands go down to the shoes and fumble frantically at the laces for a while.</summary>
        public void Fumble(Transform at, float seconds)
        {
            _fumbleAt = at; _fumbleStart = Time.time; _fumbleUntil = Time.time + seconds;
        }

        public void StopFumbling() { _fumbleAt = null; }

        void Awake()
        {
            if (rig == null) rig = GetComponent<PlayerRig>();
            _r = BuildHand("Child Hand R", "R");
            _l = BuildHand("Child Hand L", "L");
            _armR = Limb("Child Arm R (reaching)");
            _armL = Limb("Child Arm L (reaching)");
            _grip = MeshPart("Daddy's Grip", transform, "dad_grip", grownUpSkin ? grownUpSkin : skin).transform;
            _grip.gameObject.SetActive(false);
            _reachFor = new GameObject("Child Hand Target (Daddy reaches here)").transform;
            _reachFor.SetParent(transform, false);
        }

        /// <summary>Daddy takes the child's right hand.</summary>
        public void Pull(StoryActor by)
        {
            _puller = by;
            _grip.gameObject.SetActive(true);
            var g = by ? by.Gestures : null;
            if (g) { g.holdTarget = _reachFor; g.hideHoldingHand = true; }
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

            if (IsFumbling) { FumbleHands(head.position, flatFwd, flatRight); return; }

            _armL.gameObject.SetActive(false);
            _l.Pose("open");
            Place(_l.root, vr ? Tracked("Left Hand") : null, head, desktopLeft);

            if (_puller == null)
            {
                _r.Pose("open");
                Place(_r.root, vr ? Tracked("Right Hand") : null, head, desktopRight);
                _armR.gameObject.SetActive(false);
                return;
            }

            // ---- held by Daddy ----
            Vector3 shoulder = head.position - Vector3.up * 0.25f + flatRight * 0.2f;
            Vector3 dadSide = _puller.transform.position + Vector3.up * 0.85f;
            Vector3 toDad = dadSide - shoulder;
            _reachFor.position = shoulder + (toDad.sqrMagnitude > 1e-4f ? toDad.normalized : flatFwd) * 0.38f;   // Daddy's arm reaches here

            var dadHand = _puller.HoldingHand;
            Vector3 wrist = dadHand ? dadHand.position : _puller.HoldingHandPosition;
            Vector3 palm0 = _puller.HoldingPalmPosition;
            Vector3 d = palm0 - shoulder; d = d.sqrMagnitude > 1e-4f ? d.normalized : flatFwd;
            Quaternion r0 = Quaternion.LookRotation(d, Vector3.up);
            // turn the joined hands round the arm so the grip's wrist meets Daddy's wrist
            Vector3 w = Vector3.ProjectOnPlane(r0 * (GripWrist * handScale), d);
            Vector3 t = Vector3.ProjectOnPlane(wrist - palm0, d);
            Quaternion rot = (w.sqrMagnitude > 1e-6f && t.sqrMagnitude > 1e-6f ? Quaternion.AngleAxis(Vector3.SignedAngle(w, t, d), d) : Quaternion.identity) * r0;
            Vector3 handPos = wrist - rot * (GripWrist * handScale);

            _r.Pose("hold");
            _r.root.SetParent(transform, true);
            _r.root.SetPositionAndRotation(handPos, rot);
            _r.root.localScale = Vector3.one * handScale;
            _grip.SetPositionAndRotation(handPos, rot);
            _grip.localScale = Vector3.one * handScale;
            Stretch(_armR, shoulder, handPos - rot * new Vector3(0, 0, 0.03f * handScale));
        }

        void FumbleHands(Vector3 head, Vector3 flatFwd, Vector3 flatRight)
        {
            float t = Time.time - _fumbleStart;
            float reach = Mathf.Clamp01(t / 0.6f);                 // hands go down in just over half a second
            Vector3 c = _fumbleAt.position + Vector3.up * 0.025f;
            Vector3 back = c - head; back.y = 0; back = back.sqrMagnitude > 1e-4f ? -back.normalized : -flatFwd;
            Vector3 side = Vector3.Cross(Vector3.up, -back);        // the player's right
            for (int i = 0; i < 2; i++)
            {
                var h = i == 0 ? _l : _r;
                var arm = i == 0 ? _armL : _armR;
                float s = i == 0 ? -1f : 1f, ph = t * (i == 0 ? 13f : 15.5f) + i * 1.7f;
                // fingertips pinch at the knot from either side, tugging in and out and up
                Vector3 tip = c + side * s * (0.03f + 0.012f * Mathf.Sin(ph * 0.7f)) + back * (0.012f * Mathf.Sin(ph))
                              + Vector3.up * (0.012f * Mathf.Abs(Mathf.Sin(ph * 1.3f)));
                Vector3 shoulder = head - Vector3.up * 0.3f + flatRight * s * 0.24f - flatFwd * 0.02f;
                Vector3 dir = (tip - shoulder).normalized + Vector3.down * 0.35f;
                Quaternion rot = Quaternion.LookRotation(dir.normalized, Vector3.up) * Quaternion.Euler(0, 0, s * (35f + 15f * Mathf.Sin(ph * 1.1f)));
                Vector3 pos = tip - rot * new Vector3(0, 0, 0.06f * handScale);
                Vector3 rest = head + (Quaternion.LookRotation(flatFwd) * (i == 0 ? desktopLeft : desktopRight));
                pos = Vector3.Lerp(rest, pos, reach);
                h.Pose("fumble");
                h.root.SetParent(transform, true);
                h.root.SetPositionAndRotation(pos, rot);
                h.root.localScale = Vector3.one * handScale;
                Stretch(arm, shoulder, pos - rot * new Vector3(0, 0, 0.03f * handScale));
            }
        }

        void Stretch(Transform arm, Vector3 from, Vector3 to)
        {
            Vector3 d = to - from;
            if (d.sqrMagnitude < 1e-4f) { arm.gameObject.SetActive(false); return; }
            arm.gameObject.SetActive(true);
            arm.position = (from + to) * 0.5f;
            arm.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
            arm.localScale = new Vector3(armThickness, armThickness, d.magnitude);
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

        void Place(Transform hand, Transform tracked, Transform head, Vector3 desktopLocal)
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
            hand.localScale = Vector3.one * handScale;
        }

        Hand BuildHand(string name, string side)
        {
            var root = new GameObject(name).transform;
            root.SetParent(transform, false);
            var h = new Hand { root = root, side = side };
            h.mesh = MeshPart("Hand", root, "child_hand_open_" + side, skin).GetComponent<MeshFilter>();
            return h;
        }

        /// <summary>A sleeve that can be stretched from the shoulder to the wrist (scaled along Z).</summary>
        Transform Limb(string name)
        {
            var a = new GameObject(name).transform;
            a.SetParent(transform, false);
            MeshPart("Sleeve", a, "child_sleeve", sleeve);   // chunky low-poly sleeve, unit length along Z
            a.gameObject.SetActive(false);
            return a;
        }

        static GameObject MeshPart(string name, Transform parent, string mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = MeshLib.Get(mesh);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return go;
        }
    }
}
