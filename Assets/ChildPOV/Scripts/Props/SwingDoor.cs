using System.Collections;
using UnityEngine;

namespace ChildPOV
{
    /// <summary>A hinged door. Put this on an empty at the hinge, with the door mesh as a child.</summary>
    public class SwingDoor : MonoBehaviour
    {
        public float openAngle = -95f;
        public float openSeconds = 0.8f;
        public float slamSeconds = 0.18f;
        public AudioClip openSound;
        public AudioClip slamSound;

        Quaternion _closed;
        AudioSource _audio;

        void Awake()
        {
            _closed = transform.localRotation;
            _audio = GetComponent<AudioSource>();
            if (_audio == null) { _audio = gameObject.AddComponent<AudioSource>(); _audio.spatialBlend = 1f; _audio.playOnAwake = false; }
        }

        public void Open() { StopAllCoroutines(); StartCoroutine(RotateTo(_closed * Quaternion.Euler(0, openAngle, 0), openSeconds, openSound)); }
        public void Close() { StopAllCoroutines(); StartCoroutine(RotateTo(_closed, openSeconds, null)); }
        /// <summary>Open / shut with no animation (while the screen is black).</summary>
        public void SnapOpen() { StopAllCoroutines(); transform.localRotation = _closed * Quaternion.Euler(0, openAngle, 0); }
        public void SnapClosed() { StopAllCoroutines(); transform.localRotation = _closed; }

        public void Slam()
        {
            StopAllCoroutines();
            StartCoroutine(RotateTo(_closed, slamSeconds, null, true));
        }

        IEnumerator RotateTo(Quaternion target, float seconds, AudioClip clip, bool slam = false)
        {
            if (clip) _audio.PlayOneShot(clip);
            Quaternion start = transform.localRotation;
            float t = 0;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / seconds);
                transform.localRotation = Quaternion.Slerp(start, target, slam ? k * k : Mathf.SmoothStep(0, 1, k));
                yield return null;
            }
            transform.localRotation = target;
            if (slam)
            {
                if (slamSound) _audio.PlayOneShot(slamSound);
                Haptics.Pulse(HandSide.Both, 0.8f, 0.15f);
            }
        }
    }
}
