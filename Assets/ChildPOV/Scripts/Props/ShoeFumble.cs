using System.Collections;
using UnityEngine;

namespace ChildPOV
{
    /// <summary>
    /// The child kneels at their shoes and tries to tie the laces with both hands, frantically,
    /// and only makes them worse: the neat laces come apart and a tangle grows.
    /// Call Play() from a beat's On Beat Start. Put this on the shoes.
    /// </summary>
    public class ShoeFumble : MonoBehaviour
    {
        public ChildHands hands;
        [Tooltip("Where the hands go (the shoe the child is working on).")]
        public Transform handsAt;
        public float seconds = 6.5f;
        [Tooltip("Neat laces, hidden as the child pulls them apart.")]
        public GameObject[] neatLaces;
        [Tooltip("Messy lace pieces, shown one after another and twitching while the child tugs.")]
        public Transform[] tangle;

        Vector3[] _tanglePos; Quaternion[] _tangleRot;

        void Awake()
        {
            _tanglePos = new Vector3[tangle.Length]; _tangleRot = new Quaternion[tangle.Length];
            for (int i = 0; i < tangle.Length; i++) if (tangle[i]) { _tanglePos[i] = tangle[i].localPosition; _tangleRot[i] = tangle[i].localRotation; }
            ResetLaces();
        }

        /// <summary>Neat laces again (the present-day shoes, or replaying the beat).</summary>
        public void ResetLaces()
        {
            StopAllCoroutines();
            foreach (var g in neatLaces) if (g) g.SetActive(true);
            for (int i = 0; i < tangle.Length; i++)
                if (tangle[i]) { tangle[i].gameObject.SetActive(false); tangle[i].localPosition = _tanglePos[i]; tangle[i].localRotation = _tangleRot[i]; }
        }

        public void Play()
        {
            ResetLaces();
            StartCoroutine(Run());
        }

        public void Stop()
        {
            StopAllCoroutines();
            if (hands) hands.StopFumbling();
        }

        IEnumerator Run()
        {
            yield return new WaitForSeconds(0.6f);   // kneel first
            if (hands) hands.Fumble(handsAt ? handsAt : transform, seconds);
            float t = 0;
            while (t < seconds)
            {
                t += Time.deltaTime;
                float k = t / seconds;
                // the neat bows come apart in the first third
                for (int i = 0; i < neatLaces.Length; i++)
                    if (neatLaces[i]) neatLaces[i].SetActive(k < 0.12f + 0.25f * i / Mathf.Max(1, neatLaces.Length));
                // the tangle grows and twitches with every tug
                for (int i = 0; i < tangle.Length; i++)
                {
                    var p = tangle[i]; if (!p) continue;
                    bool on = k > 0.1f + 0.75f * i / Mathf.Max(1, tangle.Length);
                    if (p.gameObject.activeSelf != on) p.gameObject.SetActive(on);
                    if (!on) continue;
                    float j = Mathf.Sin(t * 17f + i * 2.3f) * 0.006f;
                    p.localPosition = _tanglePos[i] + new Vector3(j, Mathf.Abs(j), -j);
                    p.localRotation = _tangleRot[i] * Quaternion.Euler(0, Mathf.Sin(t * 11f + i) * 18f, Mathf.Sin(t * 9f + i * 1.7f) * 10f);
                }
                yield return null;
            }
            for (int i = 0; i < tangle.Length; i++) if (tangle[i]) tangle[i].localRotation = _tangleRot[i];
        }
    }
}
