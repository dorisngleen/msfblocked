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
        public float seconds = 0.9f;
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

        IEnumerator Move(Vector3 b, Quaternion rb, float delay, float dur, float tilt)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            Vector3 a = transform.position; Quaternion ra = transform.rotation;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / dur);
                Vector3 p = Vector3.Lerp(a, b, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.1f;
                transform.SetPositionAndRotation(p, Quaternion.Slerp(ra, rb, k) * Quaternion.Euler(Mathf.Sin(k * Mathf.PI) * tilt, 0, 0));
                yield return null;
            }
            transform.SetPositionAndRotation(b, rb);
        }

        IEnumerator Lift()
        {
            if (openSpot == null) yield break;
            Vector3 a = transform.position, b = openSpot.position;
            Quaternion ra = transform.rotation, rb = openSpot.rotation;
            for (float t = 0; t < seconds; t += Time.deltaTime)
            {
                float k = Mathf.SmoothStep(0f, 1f, t / seconds);
                // up off the box, over, and down beside it, tilting as it goes
                Vector3 p = Vector3.Lerp(a, b, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.12f;
                transform.SetPositionAndRotation(p, Quaternion.Slerp(ra, rb, k) * Quaternion.Euler(Mathf.Sin(k * Mathf.PI) * 35f, 0, 0));
                yield return null;
            }
            transform.SetPositionAndRotation(b, rb);
        }
    }
}
