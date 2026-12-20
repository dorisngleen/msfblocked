using UnityEngine;
using UnityEngine.InputSystem;

namespace ChildPOV
{
    /// <summary>
    /// Lets the player walk around: WASD / arrow keys on a keyboard, left thumbstick in VR (right thumbstick snap-turns).
    /// Walls and furniture block the way. The story can switch walking off (while Daddy drags you) or keep you
    /// inside a circle (during the fight you can move and look around, but you can't leave).
    /// </summary>
    public class PlayerMovement : MonoBehaviour
    {
        public PlayerRig rig;
        [Tooltip("Metres per second.")]
        public float walkSpeed = 1.3f;
        [Tooltip("Degrees per right-thumbstick flick in VR.")]
        public float snapTurnDegrees = 45f;
        [Tooltip("How wide the player's body is, for bumping into walls.")]
        public float bodyRadius = 0.2f;

        [Header("Set by the story")]
        public bool canWalk = true;
        [Tooltip("0 = anywhere. Otherwise the player has to stay within this many metres of Area Centre.")]
        public float areaRadius = 0f;
        public Vector3 areaCentre;

        InputAction _move, _turn;
        bool _turnReady = true;

        void Awake()
        {
            if (rig == null) rig = GetComponent<PlayerRig>();
            _move = new InputAction("Move", InputActionType.Value, expectedControlType: "Vector2");
            _move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
            _move.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/upArrow").With("Down", "<Keyboard>/downArrow").With("Left", "<Keyboard>/leftArrow").With("Right", "<Keyboard>/rightArrow");
            _move.AddBinding("<XRController>{LeftHand}/{Primary2DAxis}");
            _move.AddBinding("<Gamepad>/leftStick");
            _turn = new InputAction("Turn", InputActionType.Value, expectedControlType: "Vector2");
            _turn.AddBinding("<XRController>{RightHand}/{Primary2DAxis}");
            _turn.AddBinding("<Gamepad>/rightStick");
        }

        void OnEnable() { _move.Enable(); _turn.Enable(); }
        void OnDisable() { _move.Disable(); _turn.Disable(); }

        /// <summary>Keep the player within radius metres of centre (0 = no limit).</summary>
        public void SetArea(Vector3 centre, float radius) { areaCentre = centre; areaRadius = radius; }

        void Update()
        {
            if (rig == null || rig.rigRoot == null || rig.head == null) return;

            if (canWalk)
            {
                Vector2 input = Vector2.ClampMagnitude(_move.ReadValue<Vector2>(), 1f);
                if (input.sqrMagnitude > 0.01f)
                {
                    Vector3 fwd = rig.head.forward; fwd.y = 0; fwd = fwd.sqrMagnitude < 1e-4f ? rig.rigRoot.forward : fwd.normalized;
                    Vector3 right = Vector3.Cross(Vector3.up, fwd);
                    Vector3 step = (fwd * input.y + right * input.x) * walkSpeed * Time.deltaTime;
                    TryMove(step);
                }

                // Snap turn (VR). Turning on a keyboard is done with the mouse.
                float tx = _turn.ReadValue<Vector2>().x;
                if (Mathf.Abs(tx) < 0.3f) _turnReady = true;
                else if (_turnReady && Mathf.Abs(tx) > 0.7f)
                {
                    _turnReady = false;
                    rig.rigRoot.RotateAround(rig.head.position, Vector3.up, Mathf.Sign(tx) * snapTurnDegrees);
                }
            }

            // Stay inside the area, even when walking around a real room in VR.
            if (areaRadius > 0f)
            {
                Vector3 off = rig.head.position - areaCentre; off.y = 0;
                if (off.magnitude > areaRadius) rig.rigRoot.position -= off - off.normalized * areaRadius;
            }
        }

        void TryMove(Vector3 step)
        {
            // Try the full step, then slide along whatever is in the way.
            if (Free(step)) { rig.rigRoot.position += step; return; }
            var sx = new Vector3(step.x, 0, 0); var sz = new Vector3(0, 0, step.z);
            if (Free(sx)) rig.rigRoot.position += sx;
            else if (Free(sz)) rig.rigRoot.position += sz;
        }

        bool Free(Vector3 step)
        {
            float dist = step.magnitude;
            if (dist < 1e-5f) return true;
            Vector3 feet = rig.head.position; feet.y = rig.rigRoot.position.y;
            Vector3 origin = feet + Vector3.up * 0.5f;   // above rugs and floor, below table tops
            foreach (var hit in Physics.SphereCastAll(origin, bodyRadius, step / dist, dist + 0.05f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.IsChildOf(rig.rigRoot)) continue;     // own hands and held props
                if (hit.distance <= 0f && hit.point == Vector3.zero) continue;    // already touching it: let the player step away
                return false;   // walls, doors, furniture, boxes, Mommy and Daddy all block
            }
            return true;
        }
    }
}
