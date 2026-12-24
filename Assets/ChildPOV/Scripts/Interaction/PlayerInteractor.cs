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

        InputAction _use;
        StoryInteractable _current;
        string _hint;

        void Awake()
        {
            if (rig == null) rig = GetComponent<PlayerRig>();
            UIOnTop.Apply(promptText);
            UIOnTop.Apply(crosshair);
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
            foreach (var hit in Physics.RaycastAll(from.position, from.forward, 3f, ~0, QueryTriggerInteraction.Collide))
            {
                if (hit.collider.transform.IsChildOf(rig.rigRoot)) continue;
                var it = hit.collider.GetComponentInParent<StoryInteractable>();
                if (it == null) { if (hit.distance < best) { best = hit.distance; found = null; } continue; }   // something in front blocks it
                if (!it.CanUse || hit.distance > it.maxDistance) continue;
                if (hit.distance < best) { best = hit.distance; found = it; }
            }
            // In VR also accept the hand simply touching it.
            if (found == null && vr)
                foreach (var c in Physics.OverlapSphere(rig.rightHand.position, 0.12f, ~0, QueryTriggerInteraction.Collide))
                {
                    var it = c.GetComponentInParent<StoryInteractable>();
                    if (it && it.CanUse) { found = it; break; }
                }

            if (found != _current) Target(found);
            if (found && _use.WasPressedThisFrame()) { found.Interact(); Target(null); }
            Refresh();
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
            if (_current) text = "Pull the trigger to " + LowerFirst(_current.prompt);
            else if (!string.IsNullOrEmpty(_hint)) { text = _hint; c = hintColor; }

            if (promptText) { promptText.enabled = text != null; promptText.text = text ?? ""; promptText.color = c; }
            if (promptBackground) promptBackground.enabled = text != null;
            if (crosshair)
            {
                crosshair.enabled = !vr;
                crosshair.color = _current ? hintColor : new Color(1, 1, 1, 0.6f);
                crosshair.rectTransform.localScale = Vector3.one * (_current ? 1.6f : 1f);
            }
        }
    }
}
