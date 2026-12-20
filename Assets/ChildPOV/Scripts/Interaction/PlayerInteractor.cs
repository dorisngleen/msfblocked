using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// Finds the StoryInteractable the player is looking at (keyboard) or pointing the right controller at (VR),
    /// shows "[E] Pick up ..." and uses it on E / left mouse / right trigger / right grip.
    /// </summary>
    public class PlayerInteractor : MonoBehaviour
    {
        public PlayerRig rig;
        [Tooltip("Small text in the middle of the view.")]
        public Text promptText;

        InputAction _use;
        StoryInteractable _current;

        void Awake()
        {
            if (rig == null) rig = GetComponent<PlayerRig>();
            UIOnTop.Apply(promptText);
            _use = new InputAction("Interact", InputActionType.Button);
            _use.AddBinding("<Keyboard>/e");
            _use.AddBinding("<Mouse>/leftButton");
            _use.AddBinding("<XRController>{RightHand}/{TriggerButton}");
            _use.AddBinding("<XRController>{RightHand}/{GripButton}");
            _use.AddBinding("<XRController>{LeftHand}/{TriggerButton}");
            _use.AddBinding("<Gamepad>/buttonWest");
        }

        void OnEnable() => _use.Enable();
        void OnDisable() { _use.Disable(); Show(null); }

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

            Show(found);
            if (found && _use.WasPressedThisFrame()) { found.Interact(); Show(null); }
        }

        void Show(StoryInteractable it)
        {
            _current = it;
            if (promptText == null) return;
            if (it == null) { promptText.enabled = false; return; }
            bool vr = rig && rig.HeadsetActive;
            promptText.text = (vr ? "Trigger: " : "[E] ") + it.prompt;
            promptText.enabled = true;
        }
    }
}
