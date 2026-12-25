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

        [Header("Putting it down (Put Down Slowly)")]
        [Tooltip("Where it ends up when Put Down Slowly is called (e.g. a spot on the floor).")]
        public Transform putDownSpot;
        [Tooltip("Wait this long before starting to put it down.")]
        public float putDownDelay = 1.5f;
        [Tooltip("How long lowering it takes.")]
        public float putDownSeconds = 1.6f;

        Vector3 _startPos; Quaternion _startRot; Transform _startParent;
        Rigidbody _rb; XRBaseInteractable _grab; bool _startKinematic;

        void Awake()
        {
            _startPos = transform.position; _startRot = transform.rotation; _startParent = transform.parent;
            _rb = GetComponent<Rigidbody>(); _startKinematic = _rb && _rb.isKinematic; _grab = GetComponent<XRBaseInteractable>();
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

        /// <summary>Slowly lowers it from the hand onto Put Down Spot (after Put Down Delay). Call from a beat's hooks.</summary>
        public void PutDownSlowly()
        {
            if (putDownSpot == null) return;
            StopAllCoroutines();
            StartCoroutine(PutDownRoutine());
        }

        System.Collections.IEnumerator PutDownRoutine()
        {
            if (putDownDelay > 0) yield return new WaitForSeconds(putDownDelay);
            ReleaseGrab();
            if (_rb) _rb.isKinematic = true;
            transform.SetParent(_startParent, true);
            Vector3 p0 = transform.position; Quaternion r0 = transform.rotation;
            Vector3 p1 = putDownSpot.position; Quaternion r1 = putDownSpot.rotation;
            float t = 0, dur = Mathf.Max(0.05f, putDownSeconds);
            while (t < 1f)
            {
                t = Mathf.Min(1f, t + Time.deltaTime / dur);
                float e = t * t * (3f - 2f * t);
                // dips a little lower first, like a tired arm, then settles
                transform.position = Vector3.Lerp(p0, p1, e) + Vector3.up * (Mathf.Sin(e * Mathf.PI) * 0.05f);
                transform.rotation = Quaternion.Slerp(r0, r1, e);
                yield return null;
            }
        }

        public void Drop()
        {
            transform.SetParent(_startParent, true);
            if (_rb) { _rb.isKinematic = false; _rb.linearVelocity = Vector3.down * 0.5f; }
        }

        public void ResetToStart()
        {
            StopAllCoroutines();
            ReleaseGrab();
            transform.SetParent(_startParent, false);
            transform.SetPositionAndRotation(_startPos, _startRot);
            if (_rb) { _rb.isKinematic = _startKinematic; if (!_startKinematic) { _rb.linearVelocity = Vector3.zero; _rb.angularVelocity = Vector3.zero; } }
        }

        void ReleaseGrab()
        {
            // Switching the interactable off makes XRI let go of it.
            if (_grab && _grab.isSelected) { _grab.enabled = false; _grab.enabled = true; }
        }
    }
}
