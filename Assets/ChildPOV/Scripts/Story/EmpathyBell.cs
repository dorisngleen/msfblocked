using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// The empathy guide. After some moments a small golden bell appears near the middle of the view,
    /// swinging and glowing. The story waits until the player taps it (point and pull the trigger, or look and press E).
    /// If they haven't after a few seconds, a prompt tells them to. Tapping opens a card with a few words for parents;
    /// "Continue" closes it and the story carries on. The words are each beat's Empathy Guide.
    /// The Story Manager adds this by itself.
    /// </summary>
    public class EmpathyBell : MonoBehaviour
    {
        public string title = "Empathy guide";
        [Tooltip("Seconds before the prompt tells the player to tap the bell.")]
        public float promptAfter = 5f;
        public string tapPrompt = "Tap the bell to read the empathy guide";
        [Tooltip("Seconds the card shows before Continue appears.")]
        public float readSeconds = 3f;
        [Tooltip("How far in front of the eyes the bell floats (m).")]
        public float bellDistance = 0.7f;
        [Tooltip("Bell size (m).")]
        public float bellSize = 0.1f;
        [Tooltip("Card width (m).")]
        public float cardWidth = 0.6f;
        public Color gold = new Color(1f, 0.8f, 0.3f);

        AudioSource _audio;
        float _cardHalfHeight = 0.17f;
        AudioClip _ding;

        void Awake()
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false; _audio.spatialBlend = 0f; _audio.bypassReverbZones = true;
            _ding = MakeDing();
        }

        public IEnumerator Run(PlayerRig rig, PlayerInteractor interactor, string text, System.Func<bool> cancelled = null)
        {
            if (string.IsNullOrEmpty(text) || rig == null || rig.head == null) yield break;
            Transform head = rig.head;

            // ---- the bell ----
            var bell = MakeBell(out var swing, out var glow);
            PlaceInView(bell.transform, head, bellDistance, 0.16f, -0.03f);
            _audio.PlayOneShot(_ding, 0.6f);
            float t = 0f, nextDing = 4f;
            bool prompted = false;
            for (float s = 0; s < 0.3f; s += Time.deltaTime) { bell.transform.localScale = Vector3.one * Mathf.SmoothStep(0.01f, 1f, s / 0.3f); yield return null; }
            bell.transform.localScale = Vector3.one;
            while (!bell.WasUsed && !(cancelled != null && cancelled()))
            {
                t += Time.deltaTime;
                // keep it in view: if the player looks well away, it floats back in front of them
                Vector3 to = bell.transform.position - head.position;
                if (Vector3.Angle(head.forward, to) > 38f || to.magnitude > 1.6f) PlaceInView(bell.transform, head, bellDistance, 0.16f, -0.03f, smooth: true);
                bell.transform.rotation = Quaternion.LookRotation(bell.transform.position - head.position, Vector3.up);
                float strength = prompted ? 22f : 12f;
                swing.localRotation = Quaternion.Euler(0, 0, Mathf.Sin(t * (prompted ? 7f : 4.5f)) * strength);
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3f);
                glow.color = new Color(gold.r, gold.g, gold.b, (bell.Highlighted ? 0.55f : 0.25f) + 0.25f * pulse);
                bell.transform.localScale = Vector3.one * (bell.Highlighted ? 1.15f : 1f);
                if (!prompted && t >= promptAfter)
                {
                    prompted = true;
                    if (interactor) interactor.SetHint(tapPrompt);
                }
                if (t >= nextDing) { nextDing = t + (prompted ? 3f : 5f); _audio.PlayOneShot(_ding, 0.45f); }
                yield return null;
            }
            if (interactor) interactor.SetHint(null);
            Destroy(bell.gameObject);

            // ---- the card ----
            var card = MakeCard(head, text, out var group);
            for (float s = 0; s < 0.35f; s += Time.deltaTime) { group.alpha = s / 0.35f; yield return null; }
            group.alpha = 1f;
            yield return new WaitForSeconds(readSeconds);
            Vector3 below = card.transform.position - card.transform.up * (_cardHalfHeight + 0.06f);
            var next = ChoiceCards.MakeCard("Continue", "Continue", "Continue", below, card.transform.rotation, 0.22f,
                                            UIKit.Picture("card_paper"), UIKit.Hand, 92, new Color(0.18f, 0.15f, 0.13f));
            float hintAt = promptAfter; t = 0f;
            while (!next.WasUsed && !(cancelled != null && cancelled()))
            {
                t += Time.deltaTime;
                next.transform.localScale = Vector3.one * (next.Highlighted ? 1.12f : 1f);
                if (t >= hintAt && interactor) { interactor.SetHint("Tap Continue when you're ready"); hintAt = float.MaxValue; }
                yield return null;
            }
            if (interactor) interactor.SetHint(null);
            Destroy(next.gameObject);
            for (float s = 0; s < 0.3f; s += Time.deltaTime) { group.alpha = 1f - s / 0.3f; yield return null; }
            Destroy(card);
        }

        static void PlaceInView(Transform t, Transform head, float dist, float right, float up, bool smooth = false)
        {
            Vector3 fwd = head.forward; fwd.y = Mathf.Clamp(fwd.y, -0.5f, 0.3f); fwd.Normalize();
            Vector3 r = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 p = head.position + fwd * dist + r * right + Vector3.up * up;
            t.position = smooth ? Vector3.Lerp(t.position, p, Time.deltaTime * 4f) : p;
        }

        StoryInteractable MakeBell(out RectTransform swing, out Image glow)
        {
            var root = new GameObject("Empathy Bell"); ChoiceCards.Track(root);
            root.SetActive(false);
            var col = root.AddComponent<SphereCollider>(); col.radius = bellSize * 0.75f; col.isTrigger = true;
            var canvas = UIKit.MakeCanvas("Bell", root.transform, Vector3.zero, new Vector2(300, 300), bellSize / 200f, 60);
            glow = UIKit.Panel("Glow", canvas.transform, UIKit.Rounded, new Color(gold.r, gold.g, gold.b, 0.3f), new Vector2(300, 300), Vector2.zero);
            swing = UIKit.Rect("Swing", canvas.transform, new Vector2(200, 200), new Vector2(0, 60));
            swing.pivot = new Vector2(0.5f, 1f);   // swings from the top
            var pic = UIKit.Picture("Bell Picture", swing, UIKit.Picture("bell"), new Vector2(200, 200), new Vector2(0, -100));
            UIOnTop.Apply(pic);
            var it = root.AddComponent<StoryInteractable>();
            it.prompt = "open the empathy guide"; it.showMarker = false; it.holdWhenUsed = false; it.reusable = false; it.onlyWhenStoryAsks = false;
            it.maxDistance = 3f;
            root.SetActive(true);
            return it;
        }

        GameObject MakeCard(Transform head, string text, out CanvasGroup group)
        {
            Vector3 fwd = head.forward; fwd.y = Mathf.Clamp(fwd.y, -0.3f, 0.2f); fwd.Normalize();
            Vector3 pos = head.position + fwd * 0.85f + Vector3.up * 0.04f;
            var root = new GameObject("Empathy Guide Card"); ChoiceCards.Track(root);
            root.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(pos - head.position, Vector3.up));
            var canvas = UIKit.MakeCanvas("Card", root.transform, Vector3.zero, new Vector2(1000, 560), cardWidth / 1000f, 70);
            group = canvas.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0;
            var panel = UIKit.Panel("Panel", canvas.transform, UIKit.Rounded, new Color(0.07f, 0.07f, 0.09f, 0.92f), new Vector2(1000, 560), Vector2.zero, sliced: true);
            var bellPic = UIKit.Picture("Bell", canvas.transform, UIKit.Picture("bell"), new Vector2(84, 84), Vector2.zero);
            var head1 = UIKit.Label("Title", canvas.transform, UIKit.Bold, 40, gold, TextAnchor.MiddleLeft, new Vector2(780, 60), Vector2.zero);
            head1.text = title.ToUpperInvariant();
            var body = UIKit.Label("Words", canvas.transform, UIKit.Regular, 38, Color.white, TextAnchor.UpperLeft, new Vector2(880, 10), Vector2.zero);
            body.rectTransform.pivot = new Vector2(0.5f, 1f);
            body.lineSpacing = 1.15f;
            body.text = text;
            // fit the panel round the words
            float h = 40 + 84 + 30 + body.preferredHeight + 50, top = h * 0.5f;
            panel.rectTransform.sizeDelta = new Vector2(1000, h);
            bellPic.rectTransform.anchoredPosition = new Vector2(-420, top - 40 - 42);
            head1.rectTransform.anchoredPosition = new Vector2(20, top - 40 - 42);
            body.rectTransform.anchoredPosition = new Vector2(0, top - 40 - 84 - 30);
            _cardHalfHeight = h * 0.5f * cardWidth / 1000f;
            UIOnTop.Apply(body);
            return root;
        }

        static AudioClip MakeDing()
        {
            const int rate = 44100; int n = (int)(rate * 1.6f);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                d[i] = (Mathf.Sin(2 * Mathf.PI * 1318.5f * t) * 0.5f + Mathf.Sin(2 * Mathf.PI * 1975.5f * t) * 0.25f + Mathf.Sin(2 * Mathf.PI * 2637f * t) * 0.12f)
                       * Mathf.Exp(-t * 3.2f) * Mathf.Min(1f, t * 300f) * 0.5f;
            }
            var clip = AudioClip.Create("Bell Ding", n, 1, rate, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}
