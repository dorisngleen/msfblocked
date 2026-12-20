using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace ChildPOV
{
    /// <summary>
    /// A prop the story moves around: the child can be made to hold it (the yellow plush), drop it,
    /// or have it put back where it started (the "Old shoes" box at the end).
    /// </summary>
    public class StoryProp : MonoBehaviour
    {
        public PlayerRig player;
        [Tooltip("Where it sits in the hand (local to the right controller).")]
        public Vector3 handOffset = new Vector3(0f, -0.04f, 0.07f);
        [Tooltip("Where it sits when there's no headset (local to the camera), so you can see it in the editor.")]
        public Vector3 desktopOffset = new Vector3(0.14f, -0.3f, 0.35f);

        Vector3 _startPos; Quaternion _startRot; Transform _startParent;
        Rigidbody _rb; XRBaseInteractable _grab;

        void Awake()
        {
            _startPos = transform.position; _startRot = transform.rotation; _startParent = transform.parent;
            _rb = GetComponent<Rigidbody>(); _grab = GetComponent<XRBaseInteractable>();
        }

        public void Hold()
        {
            if (player == null) return;
            ReleaseGrab();
            bool vr = player.HeadsetActive && player.rightHand != null;
            Transform hand = vr ? player.rightHand : player.head;
            if (hand == null) return;
            if (_rb) _rb.isKinematic = true;
            transform.SetParent(hand, false);
            transform.localPosition = vr ? handOffset : desktopOffset;
            transform.localRotation = Quaternion.Euler(0, 180, 0);
        }

        public void Drop()
        {
            transform.SetParent(_startParent, true);
            if (_rb) { _rb.isKinematic = false; _rb.linearVelocity = Vector3.down * 0.5f; }
        }

        public void ResetToStart()
        {
            ReleaseGrab();
            transform.SetParent(_startParent, false);
            transform.SetPositionAndRotation(_startPos, _startRot);
            if (_rb) { _rb.isKinematic = false; _rb.linearVelocity = Vector3.zero; _rb.angularVelocity = Vector3.zero; }
        }

        void ReleaseGrab()
        {
            // Switching the interactable off makes XRI let go of it.
            if (_grab && _grab.isSelected) { _grab.enabled = false; _grab.enabled = true; }
        }
    }
}
