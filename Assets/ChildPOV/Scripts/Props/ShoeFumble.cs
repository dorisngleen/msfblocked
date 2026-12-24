using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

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

        [Tooltip("The player tugs at the laces: each trigger pull (or E) makes it worse. If they do nothing it still gets worse by itself.")]
        public bool playerTugs = true;
        public string tugHint = "Pull the trigger to tie your laces";

        Vector3[] _tanglePos; Quaternion[] _tangleRot;
        /// <summary>True while the child is still fumbling with the laces (the story waits for it).</summary>
        public static bool AnyFumbling { get; private set; }
        UnityEngine.InputSystem.InputAction _tug;
        float _kick;

        void OnEnable()
        {
            if (_tug == null)
            {
                _tug = new UnityEngine.InputSystem.InputAction("Tug Laces", UnityEngine.InputSystem.InputActionType.Button);
                _tug.AddBinding("<Keyboard>/e"); _tug.AddBinding("<Mouse>/leftButton");
                _tug.AddBinding("<XRController>{RightHand}/{TriggerButton}"); _tug.AddBinding("<XRController>{LeftHand}/{TriggerButton}");
            }
            _tug.Enable();
        }
        void OnDisable() { _tug?.Disable(); AnyFumbling = false; }

        void Awake()
        {
            _tanglePos = new Vector3[tangle.Length]; _tangleRot = new Quaternion[tangle.Length];
            for (int i = 0; i < tangle.Length; i++) if (tangle[i]) { _tanglePos[i] = tangle[i].localPosition; _tangleRot[i] = tangle[i].localRotation; }
            ResetLaces();
        }

        // Only the middle of the laces (the knot in the child's hands) moves. Where they come out of the shoes they stay put:
        // each point moves by how close it is to the knot, nothing at all within a few cm of the eyelets.
        Mesh[] _mesh; Vector3[][] _base, _work; float[][] _weight;

        void PrepareWiggle()
        {
            if (_mesh != null) return;
            _mesh = new Mesh[tangle.Length]; _base = new Vector3[tangle.Length][]; _work = new Vector3[tangle.Length][]; _weight = new float[tangle.Length][];
            Transform knotAt = handsAt ? handsAt : transform;
            for (int i = 0; i < tangle.Length; i++)
            {
                if (!tangle[i] || !tangle[i].TryGetComponent<MeshFilter>(out var mf) || mf.sharedMesh == null) continue;
                var m = Instantiate(mf.sharedMesh); m.name = mf.sharedMesh.name + " (moving)"; m.MarkDynamic();
                mf.sharedMesh = m; _mesh[i] = m;
                _base[i] = m.vertices; _work[i] = new Vector3[_base[i].Length]; _weight[i] = new float[_base[i].Length];
                Vector3 k = tangle[i].InverseTransformPoint(knotAt.position);
                for (int v = 0; v < _base[i].Length; v++)
                {
                    float d = Vector3.Distance(_base[i][v], k);
                    float w = Mathf.Clamp01(1f - (d - 0.015f) / 0.055f);   // full at the knot, none 7 cm away (the eyelets are ~10 cm away)
                    _weight[i][v] = w * w * (3f - 2f * w);
                }
            }
        }

        /// <summary>Moves the middle of lace group i (t &lt; 0: back to rest).</summary>
        void Wiggle(int i, float t)
        {
            if (_mesh == null || _mesh[i] == null) return;
            var b = _base[i]; var o = _work[i]; var w = _weight[i];
            if (t < 0f) { _mesh[i].vertices = b; _mesh[i].RecalculateBounds(); return; }
            float amp = 0.004f + 0.008f * _kick;
            Vector3 shift = new Vector3(Mathf.Sin(t * 13f + i * 2.3f), 0.6f + 0.4f * Mathf.Sin(t * 7f + i), Mathf.Sin(t * 9f + i * 1.7f)) * amp;
            Quaternion twist = Quaternion.Euler(0, Mathf.Sin(t * 11f + i) * 14f * (0.5f + _kick), 0);
            Vector3 k = tangle[i].InverseTransformPoint((handsAt ? handsAt : transform).position);
            for (int v = 0; v < b.Length; v++)
            {
                float wv = w[v];
                if (wv <= 0f) { o[v] = b[v]; continue; }
                Vector3 moved = k + twist * (b[v] - k) + shift;
                o[v] = Vector3.LerpUnclamped(b[v], moved, wv);
            }
            _mesh[i].vertices = o;
            _mesh[i].RecalculateBounds();
        }

        /// <summary>Neat laces again (the present-day shoes, or replaying the beat).</summary>
        public void ResetLaces()
        {
            StopAllCoroutines();
            AnyFumbling = false;
            foreach (var g in neatLaces) if (g) g.SetActive(true);
            for (int i = 0; i < tangle.Length; i++)
                if (tangle[i]) { tangle[i].gameObject.SetActive(false); tangle[i].localPosition = _tanglePos[i]; tangle[i].localRotation = _tangleRot[i]; Wiggle(i, -1f); }
        }

        public void Play()
        {
            ResetLaces();
            StartCoroutine(Run());
        }

        public void Stop()
        {
            StopAllCoroutines();
            AnyFumbling = false;
            if (hands) { hands.StopFumbling(); var pi = hands.GetComponent<PlayerInteractor>(); if (pi) pi.SetHint(null); }
        }

        IEnumerator Run()
        {
            AnyFumbling = true;
            PrepareWiggle();
            yield return new WaitForSeconds(0.6f);   // kneel first
            if (hands) hands.Fumble(handsAt ? handsAt : transform, seconds * 3f);
            var interactor = hands ? hands.GetComponent<PlayerInteractor>() : null;
            if (playerTugs && interactor) interactor.SetHint(tugHint);
            float t = 0, k = 0;
            while (k < 1f && t < seconds * 3f)
            {
                t += Time.deltaTime;
                // it gets worse by itself, and faster with every tug the player makes
                float rate = playerTugs ? 0.45f / seconds : 1f / seconds;
                if (playerTugs && _tug != null && _tug.WasPressedThisFrame()) { k += 0.11f; _kick = 1f; Haptics.Pulse(HandSide.Both, 0.5f, 0.08f); }
                k = Mathf.Min(1f, k + rate * Time.deltaTime);
                _kick = Mathf.MoveTowards(_kick, 0f, Time.deltaTime * 4f);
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
                    Wiggle(i, t);
                }
                yield return null;
            }
            for (int i = 0; i < tangle.Length; i++) Wiggle(i, -1f);   // settle
            if (interactor) interactor.SetHint(null);
            AnyFumbling = false;
        }
    }
}
