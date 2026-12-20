using System.Collections;
using UnityEngine;

namespace ChildPOV
{
    /// <summary>Lift doors: two panels that slide apart along their local X.</summary>
    public class SlidingDoors : MonoBehaviour
    {
        public Transform leftPanel;
        public Transform rightPanel;
        public float slideDistance = 0.55f;
        public float seconds = 1.2f;
        public bool startOpen = false;
        public AudioClip dingSound;

        Vector3 _lClosed, _rClosed;
        AudioSource _audio;

        void Awake()
        {
            if (leftPanel) _lClosed = leftPanel.localPosition;
            if (rightPanel) _rClosed = rightPanel.localPosition;
            _audio = gameObject.AddComponent<AudioSource>(); _audio.spatialBlend = 1f; _audio.playOnAwake = false;
            if (startOpen) Set(1f);
        }

        public void Open() { StopAllCoroutines(); StartCoroutine(Animate(1f)); if (dingSound) _audio.PlayOneShot(dingSound); }
        public void Close() { StopAllCoroutines(); StartCoroutine(Animate(0f)); }

        float _k;
        IEnumerator Animate(float target)
        {
            while (!Mathf.Approximately(_k, target))
            {
                _k = Mathf.MoveTowards(_k, target, Time.deltaTime / seconds);
                Set(Mathf.SmoothStep(0, 1, _k));
                yield return null;
            }
        }

        void Set(float k)
        {
            _k = k;
            if (leftPanel) leftPanel.localPosition = _lClosed + Vector3.left * slideDistance * k;
            if (rightPanel) rightPanel.localPosition = _rClosed + Vector3.right * slideDistance * k;
        }
    }
}
