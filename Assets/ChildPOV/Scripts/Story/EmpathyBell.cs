using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// The empathy guide. When a beat ends, a small golden bell appears towards the upper right of where the player
    /// is looking, then stays still in the room so it can be aimed at. If the player turns away until it's out of sight,
    /// it glides back into view and stops again. The story waits until the player points at it and pulls the trigger
    /// (on a computer: aim the centre dot at it and click, or press E). It lights up while it's being pointed at.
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
        [Tooltip("Volume of the guide voiceovers (each beat's Empathy Guide Clip).")]
        [Range(0f, 1f)] public float voiceVolume = 1f;
        [Tooltip("Seconds the card shows before Continue appears.")]
        public float readSeconds = 3f;
        [Tooltip("Where the bell appears, relative to where the player is looking (m): right, up, forward.")]
        public Vector3 appearOffset = new Vector3(0.17f, 0.09f, 0.7f);
        [Tooltip("If the bell is further than this from the middle of the view (degrees), it glides back into view.")]
        public float keepInViewAngle = 40f;
        [Tooltip("Bell size (m).")]
        public float bellSize = 0.1f;
        [Tooltip("Card width (m).")]
        public float cardWidth = 0.6f;
        public Color gold = new Color(1f, 0.8f, 0.3f);

        AudioSource _audio;
        RawImage _ring; Text _label;
        float _cardHalfHeight = 0.17f;
        AudioClip _ding;

        void Awake()
        {
            _audio = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false; _audio.spatialBlend = 0f; _audio.bypassReverbZones = true;
            _ding = MakeDing();
        }

        /// <summary>Where the bell should be: up and to the right of the gaze. The gaze is kept between looking a bit down and a bit up,
        /// so the bell never ends up in the floor or the ceiling.</summary>
        Vector3 SpotInView(Transform head)
        {
            Vector3 fwd = head.forward; fwd.y = Mathf.Clamp(fwd.y, -0.7f, 0.5f); fwd.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, fwd).normalized;
            Vector3 p = head.position + fwd * appearOffset.z + right * appearOffset.x + Vector3.up * appearOffset.y;
            return ClearOfWalls(head.position, p);
        }

        /// <summary>Pulls a spot in towards the eyes if a wall or furniture is in the way, so the pointer can always reach it.</summary>
        public static Vector3 ClearOfWalls(Vector3 eye, Vector3 p, float margin = 0.12f, float minDist = 0.35f)
        {
            Vector3 d = p - eye; float dist = d.magnitude;
            if (dist < 1e-3f) return p;
            if (Physics.Raycast(eye, d / dist, out var hit, dist + margin, ~0, QueryTriggerInteraction.Ignore))
                return eye + d / dist * Mathf.Max(minDist, hit.distance - margin);
            return p;
        }

        public IEnumerator Run(PlayerRig rig, PlayerInteractor interactor, string text, System.Func<bool> cancelled = null, AudioClip voice = null)
        {
            if (string.IsNullOrEmpty(text) || rig == null || rig.head == null) yield break;
            Transform head = rig.head;

            // ---- the bell ----
            var bell = MakeBell(out var swing, out var glow, out var ripple, out var disc);
            bell.transform.position = SpotInView(head);
            bool gliding = false; Vector3 glideTo = Vector3.zero;
            _audio.PlayOneShot(_ding, 0.6f);
            float t = 0f, nextDing = 4f;
            bool prompted = false;
            for (float s = 0; s < 0.3f; s += Time.deltaTime) { bell.transform.localScale = Vector3.one * Mathf.SmoothStep(0.01f, 1f, s / 0.3f); yield return null; }
            bell.transform.localScale = Vector3.one;
            while (!bell.WasUsed && !(cancelled != null && cancelled()))
            {
                t += Time.deltaTime;
                // still in the room (easy to aim at); if it drifts out of sight, it glides back into view and stops again
                if (!gliding && Vector3.Angle(head.forward, bell.transform.position - head.position) > keepInViewAngle) { gliding = true; glideTo = SpotInView(head); }
                if (gliding)
                {
                    bell.transform.position = Vector3.Lerp(bell.transform.position, glideTo, 1f - Mathf.Exp(-Time.deltaTime * 5f));
                    if ((bell.transform.position - glideTo).sqrMagnitude < 0.0004f) gliding = false;
                }
                // face the player, upright (no roll)
                bell.transform.rotation = Quaternion.LookRotation(bell.transform.position - head.position, Vector3.up);
                // the bell rings in little bursts (swing, then rest), faster once the prompt is up
                float period = prompted ? 1.6f : 2.6f, ph = (t % period) / period;
                float ring = ph < 0.45f ? Mathf.Sin(ph / 0.45f * Mathf.PI * 4f) * (1f - ph / 0.45f) : 0f;
                swing.localRotation = Quaternion.Euler(0, 0, ring * 18f);
                // a ripple goes out from the button now and then
                float rp = (t % 1.6f) / 1.6f;
                ripple.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, 1.7f, rp);
                ripple.color = new Color(gold.r, gold.g, gold.b, 0.7f * (1f - rp) * (1f - rp));
                float pulse = 0.5f + 0.5f * Mathf.Sin(t * 3f);
                glow.color = new Color(gold.r, gold.g, gold.b, (bell.Highlighted ? 0.55f : 0.3f) + 0.15f * pulse);
                disc.color = bell.Highlighted ? new Color(0.16f, 0.16f, 0.22f, 0.96f) : new Color(0.08f, 0.08f, 0.11f, 0.92f);
                // pointed at: the ring turns white and the label says what to do
                if (_ring) _ring.color = bell.Highlighted ? Color.white : gold;
                if (_label) _label.text = bell.Highlighted ? "Pull the trigger" : title;
                bell.transform.localScale = Vector3.one * Mathf.MoveTowards(bell.transform.localScale.x, bell.Highlighted ? 1.12f : 1f, Time.deltaTime * 1.5f);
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
            if (voice) { _audio.PlayOneShot(voice, voiceVolume); }
            float wait = voice ? Mathf.Max(readSeconds, voice.length) : readSeconds;
            for (float w = 0; w < wait && !(cancelled != null && cancelled()); w += Time.deltaTime) yield return null;
            var next = MakeContinue(card.transform, out var pill, out var pillText);
            for (float s = 0; s < 0.25f; s += Time.deltaTime) { next.transform.localScale = Vector3.one * Mathf.SmoothStep(0.6f, 1f, s / 0.25f); yield return null; }
            float hintAt = promptAfter; t = 0f;
            while (!next.WasUsed && !(cancelled != null && cancelled()))
            {
                t += Time.deltaTime;
                bool hi = next.Highlighted;
                next.transform.localScale = Vector3.one * Mathf.MoveTowards(next.transform.localScale.x, hi ? 1.08f : 1f, Time.deltaTime * 1.5f);
                pill.color = hi ? new Color(1f, 0.88f, 0.5f) : gold;
                if (t >= hintAt && interactor) { interactor.SetHint("Tap Continue when you're ready"); hintAt = float.MaxValue; }
                yield return null;
            }
            if (interactor) interactor.SetHint(null);
            if (voice && _audio.isPlaying) _audio.Stop();
            Destroy(next.gameObject);
            for (float s = 0; s < 0.3f; s += Time.deltaTime) { group.alpha = 1f - s / 0.3f; yield return null; }
            Destroy(card);
        }

        // A round dark button with a thin gold ring and a white bell, a soft glow behind it and a ripple going out.
        StoryInteractable MakeBell(out RectTransform swing, out RawImage glow, out RawImage ripple, out RawImage disc)
        {
            var root = new GameObject("Empathy Bell"); ChoiceCards.Track(root);
            root.SetActive(false);
            var col = root.AddComponent<SphereCollider>(); col.radius = bellSize * 0.7f; col.isTrigger = true;
            var canvas = UIKit.MakeCanvas("Bell", root.transform, Vector3.zero, new Vector2(400, 460), bellSize / 200f, 120);
            glow = UIKit.Picture("Glow", canvas.transform, UIKit.Picture("glow"), new Vector2(400, 400), new Vector2(0, 30));
            ripple = UIKit.Picture("Ripple", canvas.transform, UIKit.Picture("ring"), new Vector2(200, 200), new Vector2(0, 30));
            disc = UIKit.Picture("Button", canvas.transform, UIKit.Picture("disc"), new Vector2(200, 200), new Vector2(0, 30));
            var ring = UIKit.Picture("Gold Ring", canvas.transform, UIKit.Picture("ring"), new Vector2(200, 200), new Vector2(0, 30));
            ring.color = gold; _ring = ring;
            // the bell hangs from its top: the swing's pivot is at the top, and the icon fills the swing exactly,
            // so the icon's centre is the circle's centre (y = 30)
            swing = UIKit.Rect("Swing", canvas.transform, new Vector2(110, 110), Vector2.zero);
            swing.pivot = new Vector2(0.5f, 1f);
            swing.anchoredPosition = new Vector2(0, 30 + 55);
            var pic = UIKit.Picture("Bell Icon", swing, UIKit.Picture("bell_icon"), new Vector2(110, 110), Vector2.zero);
            pic.color = Color.white;
            var label = UIKit.Label("Label", canvas.transform, UIKit.Bold, 34, Color.white, TextAnchor.MiddleCenter, new Vector2(400, 50), new Vector2(0, -115));
            label.text = title; _label = label;
            var o = label.gameObject.AddComponent<Outline>(); o.effectColor = new Color(0, 0, 0, 0.7f); o.effectDistance = new Vector2(2, -2);
            UIOnTop.Apply(pic);
            canvas.sortingOrder = 120;   // above the memory look and the dark room
            var it = root.AddComponent<StoryInteractable>();
            it.prompt = "open the empathy guide"; it.showMarker = false; it.holdWhenUsed = false; it.reusable = false; it.onlyWhenStoryAsks = false;
            it.maxDistance = 3f;
            root.SetActive(true);
            return it;
        }

        // A gold pill under the card, in the same style as the card: "Continue".
        StoryInteractable MakeContinue(Transform card, out Image pill, out Text label)
        {
            float w = 0.2f, h = 0.055f;
            Vector3 pos = card.position - card.up * (_cardHalfHeight + 0.02f + h * 0.5f);
            var root = new GameObject("Continue"); ChoiceCards.Track(root);
            root.SetActive(false);
            root.transform.SetPositionAndRotation(pos, card.rotation);
            var col = root.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(w, h, 0.02f);
            var canvas = UIKit.MakeCanvas("Button", root.transform, Vector3.zero, new Vector2(400, 110), w / 400f, 120);
            pill = UIKit.Panel("Pill", canvas.transform, UIKit.Rounded, gold, new Vector2(400, 110), Vector2.zero, sliced: true);
            pill.pixelsPerUnitMultiplier = 40f / (110 * 0.5f);   // a true pill, like Begin: the rounded corners are exactly half the height
            label = UIKit.Label("Text", canvas.transform, UIKit.Bold, 46, new Color(0.1f, 0.08f, 0.05f), TextAnchor.MiddleCenter, new Vector2(400, 110), Vector2.zero);
            label.text = "Continue  \u203A";
            UIOnTop.Apply(label);
            canvas.sortingOrder = 121;
            var it = root.AddComponent<StoryInteractable>();
            it.prompt = "continue"; it.showMarker = false; it.holdWhenUsed = false; it.reusable = false; it.onlyWhenStoryAsks = false;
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
            var bellPic = UIKit.Picture("Bell", canvas.transform, UIKit.Picture("bell_icon"), new Vector2(64, 64), Vector2.zero);
            bellPic.color = gold;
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
            canvas.sortingOrder = 119;   // above the memory look and the dark room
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
