using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// Finds the StoryInteractable the player is looking at (keyboard) or pointing the right controller at (VR),
    /// highlights it, shows "Pull the trigger to pick up ..." at the top middle of the view and uses it on E / left mouse / right trigger / right grip.
    /// When a beat is waiting for the player and they haven't found the thing yet, the same spot shows a hint.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public PlayerRig rig;
        [Tooltip("Text at the top middle of the view.")]
        public Text promptText;
        [Tooltip("Dark box behind the prompt.")]
        public Image promptBackground;
        [Tooltip("Small dot in the middle of the screen (keyboard only), so you know what you're looking at.")]
        public Graphic crosshair;
        public Color promptColor = Color.white;
        public Color hintColor = new Color(1f, 0.85f, 0.35f);
        [Tooltip("In the headset: a thin line from the right hand and a dot where it points, so you can always see what you're aiming at.")]
        public bool showPointer = true;
        [Tooltip("How far the pointer line reaches when it isn't touching anything (m).")]
        public float pointerLength = 1.2f;

        InputAction _use;
        StoryInteractable _current;
        string _hint;
        LineRenderer _line; Image _dot; Canvas _dotCanvas;
        Vector3 _aimFrom, _aimTo; bool _aimHit;

        void Awake()
        {
            if (rig == null) rig = GetComponent<PlayerRig>();
            UIOnTop.Apply(promptText);
            UIOnTop.Apply(crosshair);
            // above the screens and choice cards, so the dot and the prompt always show
            foreach (var g in new Graphic[] { promptText, promptBackground, crosshair })
                if (g) { var cv = g.GetComponentInParent<Canvas>(true); if (cv) cv.sortingOrder = 200; }
            _use = new InputAction("Interact", InputActionType.Button);
            _use.AddBinding("<Keyboard>/e");
            _use.AddBinding("<Mouse>/leftButton");
            _use.AddBinding("<XRController>{RightHand}/{TriggerButton}");
            _use.AddBinding("<XRController>{RightHand}/{GripButton}");
            _use.AddBinding("<XRController>{LeftHand}/{TriggerButton}");
            _use.AddBinding("<Gamepad>/buttonWest");
        }

        void OnEnable() => _use.Enable();
        void OnDisable() { _use.Disable(); Target(null); Refresh(); }

        /// <summary>Shown at the top of the view while nothing is targeted (null to clear). The story uses this.</summary>
        public void SetHint(string hint) { _hint = hint; Refresh(); }
        public string Hint => _hint;

        void Update()
        {
            if (rig == null || rig.head == null) return;
            bool vr = rig.HeadsetActive && rig.rightHand != null;
            Transform from = vr ? rig.rightHand : rig.head;

            StoryInteractable found = null;
            float best = float.MaxValue;
            Vector3 hitAt = from.position + from.forward * pointerLength; bool any = false;
            foreach (var hit in Physics.RaycastAll(from.position, from.forward, 3f, ~0, QueryTriggerInteraction.Collide))
            {
                if (hit.collider.transform.IsChildOf(rig.rigRoot)) continue;
                var it = hit.collider.GetComponentInParent<StoryInteractable>();
                if (it == null) { if (hit.distance < best) { best = hit.distance; found = null; hitAt = hit.point; any = true; } continue; }   // something in front blocks it
                if (!it.CanUse || hit.distance > it.maxDistance) continue;
                if (hit.distance < best) { best = hit.distance; found = it; hitAt = hit.point; any = true; }
            }
            // In VR also accept the hand simply touching it.
            if (found == null && vr)
                foreach (var c in Physics.OverlapSphere(rig.rightHand.position, 0.12f, ~0, QueryTriggerInteraction.Collide))
                {
                    var it = c.GetComponentInParent<StoryInteractable>();
                    if (it && it.CanUse) { found = it; break; }
                }

            _aimFrom = from.position; _aimTo = hitAt; _aimHit = any;
            if (found != _current) Target(found);
            if (found && _use.WasPressedThisFrame()) { found.Interact(); Target(null); }
            Refresh();
        }

        void UpdatePointer(bool vr)
        {
            bool on = showPointer && vr && rig && rig.rightHand;
            if (!on) { if (_line) _line.enabled = false; if (_dotCanvas) _dotCanvas.enabled = false; return; }
            if (_line == null)
            {
                var go = new GameObject("Pointer Line");
                _line = go.AddComponent<LineRenderer>();
                _line.useWorldSpace = true; _line.positionCount = 2; _line.numCapVertices = 2;
                _line.material = UIOnTop.Material;   // drawn on top, like the screens, so it never hides behind them
                _line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; _line.receiveShadows = false;
                _line.widthCurve = new AnimationCurve(new Keyframe(0, 0.004f), new Keyframe(1, 0.0015f));
                var dot = new GameObject("Pointer Dot");
                _dotCanvas = UIKit.MakeCanvas("Pointer Dot", dot.transform, Vector3.zero, new Vector2(40, 40), 0.001f, 210);
                _dot = UIKit.Panel("Dot", _dotCanvas.transform, UIKit.Rounded, Color.white, new Vector2(40, 40), Vector2.zero, sliced: true);
                _dot.pixelsPerUnitMultiplier = 0.2f;   // a round dot
                UIOnTop.Apply(_dot); _dotCanvas.sortingOrder = 210;
            }
            Color c = _current ? hintColor : new Color(1, 1, 1, 0.8f);
            _line.enabled = true;
            _line.SetPosition(0, _aimFrom); _line.SetPosition(1, _aimTo);
            _line.startColor = new Color(c.r, c.g, c.b, 0.55f); _line.endColor = new Color(c.r, c.g, c.b, 0.15f);
            _dotCanvas.enabled = _aimHit || _current;
            var t = _dotCanvas.transform.parent;
            t.position = _aimTo - (rig.head ? (_aimTo - rig.head.position).normalized * 0.01f : Vector3.zero);
            if (rig.head) t.rotation = Quaternion.LookRotation(t.position - rig.head.position, Vector3.up);
            float d = rig.head ? Vector3.Distance(rig.head.position, _aimTo) : 1f;
            t.localScale = Vector3.one * Mathf.Clamp(d, 0.3f, 3f) * (_current ? 0.5f : 0.35f);
            _dot.color = c;
        }

        static string LowerFirst(string s) => string.IsNullOrEmpty(s) ? s : char.ToLowerInvariant(s[0]) + s.Substring(1);

        void Target(StoryInteractable it)
        {
            if (_current) _current.SetHighlighted(false);
            _current = it;
            if (_current) _current.SetHighlighted(true);
        }

        void Refresh()
        {
            bool vr = rig && rig.HeadsetActive;
            string text = null; Color c = promptColor;
            // Worded for the headset (the trigger). E / left click still work on a keyboard.
            if (_current) { if (_current.showPrompt) text = "Pull the trigger to " + LowerFirst(_current.prompt); }
            else if (!string.IsNullOrEmpty(_hint)) { text = _hint; c = hintColor; }

            if (promptText) { promptText.enabled = text != null; promptText.text = text ?? ""; promptText.color = c; }
            if (promptBackground) promptBackground.enabled = text != null;
            UpdatePointer(vr);
            if (crosshair)
            {
                crosshair.enabled = !vr;
                crosshair.color = _current ? hintColor : new Color(1, 1, 1, 0.6f);
                crosshair.rectTransform.localScale = Vector3.one * (_current ? 1.6f : 1f);
            }
        }
    }
}
