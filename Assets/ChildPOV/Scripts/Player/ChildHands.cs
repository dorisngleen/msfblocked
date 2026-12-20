using UnityEngine;

namespace ChildPOV
{
    /// <summary>
    /// The child's own hands. In VR they follow the controllers. Without a headset they rest low in the view.
    /// When Daddy pulls the child along, the right hand and arm reach out and the hand sits in Daddy's grip
    /// (Daddy's arm is turned back towards the child by ParentGestures).
    /// </summary>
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

        Transform _right, _left, _arm;
        StoryActor _puller;

        public bool IsPulled => _puller != null;

        void Awake()
        {
            if (rig == null) rig = GetComponent<PlayerRig>();
            _right = BuildHand("Child Hand R", false);
            _left = BuildHand("Child Hand L", true);
            _arm = Part("Child Arm (when pulled)", null, Vector3.zero, Vector3.one, sleeve).transform;
            _arm.SetParent(transform, false);
            _arm.gameObject.SetActive(false);
        }

        /// <summary>Daddy takes the child's right hand.</summary>
        public void Pull(StoryActor by)
        {
            _puller = by;
            _arm.gameObject.SetActive(true);
            var g = by ? by.Gestures : null;
            if (g) g.holdTarget = _right;
        }

        public void Release()
        {
            if (_puller && _puller.Gestures) _puller.Gestures.holdTarget = null;
            _puller = null;
            _arm.gameObject.SetActive(false);
        }

        void LateUpdate()
        {
            if (rig == null || rig.head == null) return;
            bool vr = rig.HeadsetActive;
            Transform head = rig.head;
            Vector3 flatFwd = head.forward; flatFwd.y = 0; flatFwd = flatFwd.sqrMagnitude < 1e-4f ? transform.forward : flatFwd.normalized;
            Vector3 flatRight = Vector3.Cross(Vector3.up, flatFwd);

            // left hand: controller in VR, resting low in view otherwise
            Place(_left, vr ? Tracked("Left Hand") : null, head, desktopLeft);

            if (_puller == null)
            {
                Place(_right, vr ? Tracked("Right Hand") : null, head, desktopRight);
                return;
            }

            // Pulled: arm from the shoulder towards Daddy's hand.
            Vector3 shoulder = head.position - Vector3.up * 0.22f + flatRight * 0.13f;
            Vector3 grip = _puller.RightHandPosition;
            Vector3 toGrip = grip - shoulder;
            float reach = Mathf.Min(toGrip.magnitude, 0.45f);   // a child's arm can't stretch further
            Vector3 dir = toGrip.sqrMagnitude > 1e-4f ? toGrip.normalized : flatFwd;
            Vector3 wrist = shoulder + dir * reach;

            _right.SetParent(transform, true);
            _right.position = wrist;
            _right.rotation = Quaternion.LookRotation(dir, Vector3.up);

            _arm.position = (shoulder + wrist) * 0.5f;
            _arm.rotation = Quaternion.LookRotation(dir, Vector3.up);
            _arm.localScale = new Vector3(0.055f, 0.055f, reach);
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
