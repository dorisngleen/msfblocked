using System.Collections;
using UnityEngine;

namespace ChildPOV
{
    /// <summary>
    /// The shoebox lid: Open() lifts it off and lays it down beside the box, so the old shoes inside show.
    /// Close() puts it back (the story does this when the present day starts).
    /// </summary>
    public class BoxLid : MonoBehaviour
    {
        [Tooltip("Where the lid ends up, lying on the table beside the box.")]
        public Transform openSpot;
        public float seconds = 1.3f;
        public AudioClip openSound;

        Vector3 _closedPos; Quaternion _closedRot; bool _saved;

        void Save() { if (_saved) return; _closedPos = transform.position; _closedRot = transform.rotation; _saved = true; }
        void Awake() => Save();

        public void Close() { Save(); StopAllCoroutines(); transform.SetPositionAndRotation(_closedPos, _closedRot); }
        [Tooltip("CloseSlowly waits this long first (s), so the box is down on the table before the lid goes on.")]
        public float closeDelay = 1.9f;
        [Tooltip("How long putting the lid back on takes (s).")]
        public float closeSeconds = 1.4f;

        /// <summary>Puts the lid back on the box slowly, after Close Delay (the ending).</summary>
        public void CloseSlowly() { Save(); StopAllCoroutines(); StartCoroutine(Move(_closedPos, _closedRot, closeDelay, closeSeconds, 18f)); }

        public void SnapOpen() { Save(); StopAllCoroutines(); if (openSpot) transform.SetPositionAndRotation(openSpot.position, openSpot.rotation); }

        public void Open()
        {
            Save();
            if (openSound) AudioSource.PlayClipAtPoint(openSound, transform.position, 0.6f);
            Haptics.Pulse(HandSide.Right, 0.25f, 0.08f);
            StopAllCoroutines();
            StartCoroutine(Lift());
        }

        [Tooltip("How high the lid lifts straight up before it moves sideways (m above the higher end), so its rim never cuts through the box.")]
        public float liftHeight = 0.3f;

        // Straight up until clear of the box, across (turning over on the way), then straight down.
        // The lid never moves sideways while it is low, so it can't pass through the box.
        IEnumerator Move(Vector3 b, Quaternion rb, float delay, float dur, float unusedTilt = 0f)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            Vector3 a = transform.position; Quaternion ra = transform.rotation;
            float h = Mathf.Max(a.y, b.y) + liftHeight;
            Vector3 a2 = new Vector3(a.x, h, a.z), b2 = new Vector3(b.x, h, b.z);
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float k = t / dur; Vector3 p; Quaternion r;
                if (k < 0.3f) { float u = Mathf.SmoothStep(0f, 1f, k / 0.3f); p = Vector3.Lerp(a, a2, u); r = ra; }
                else if (k < 0.7f) { float u = Mathf.SmoothStep(0f, 1f, (k - 0.3f) / 0.4f); p = Vector3.Lerp(a2, b2, u); r = Quaternion.Slerp(ra, rb, u); }
                else { float u = Mathf.SmoothStep(0f, 1f, (k - 0.7f) / 0.3f); p = Vector3.Lerp(b2, b, u); r = rb; }
                transform.SetPositionAndRotation(p, r);
                yield return null;
            }
            transform.SetPositionAndRotation(b, rb);
        }

        IEnumerator Lift()
        {
            if (openSpot == null) yield break;
            yield return Move(openSpot.position, openSpot.rotation, 0f, seconds);
        }
    }
}
