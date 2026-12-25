using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ChildPOV
{
    public enum ScreenKind { None, Start, Warning, EndMessage, ForParents, Choices }

    /// <summary>
    /// The full screens of "In My Little Shoes": the start screen (logo, Begin), the warning (I'm ready),
    /// the end message (with a line for each choice the player made), and what parents can do (with the support contact).
    /// Each is a big panel floating in front of the player, drawn over the black. Begin and I'm ready are real buttons:
    /// point and pull the trigger (on a computer: aim the centre dot at it and click, or press E).
    /// All the words are here in the Inspector. The logo is Resources/UI/logo.png: drop a bigger file in with the same name.
    /// The Story Manager adds this by itself and shows a screen when a beat's Screen is set.
    /// </summary>
    public class StoryScreens : MonoBehaviour
    {
        [Tooltip("How far in front of the eyes the screens float (m).")]
        public float distance = 1.45f;
        [Tooltip("Metres per canvas unit. The screens are 1600 x 900 units.")]
        public float unit = 0.001f;
        public Color gold = new Color(1f, 0.796f, 0.278f);
        public Color cream = new Color(0.965f, 0.937f, 0.894f);

        [Tooltip("The screens stay in view: if the player turns more than Follow Angle away, the screen glides back in front.")]
        public bool followView = true;
        [Range(10f, 60f)] public float followAngle = 30f;
        [Tooltip("How far below / above level a page may appear, when the player is looking down or up.")]
        public float maxDownAngle = 35f, maxUpAngle = 20f;
        [Tooltip("A small restart button in the top left corner of the end board: back to the start screen, choices cleared.")]
        public bool restartButton = true;

        [Header("Voiceovers (optional: drag a recording in and it plays when that screen shows)")]
        public AudioClip startVoice;
        public AudioClip warningVoice;
        public AudioClip endMessageVoice;
        public AudioClip forParentsVoice;
        [Range(0f, 1f)] public float voiceVolume = 1f;

        [Header("Start")]
        public string tagline = "A story through a child's eyes";
        public string beginLabel = "Begin";
        public string beginHint = "Point and pull the trigger";

        [Header("Warning")]
        public string warningTitle = "Before you begin";
        [TextArea(2, 4)] public string warningShouting = "You will see parents <b>shouting</b>, a <b>push</b>, and a small child being <b>pulled along</b>.";
        [TextArea(2, 4)] public string warningOkay = "If this feels close to home, it's okay to stop.";
        [TextArea(2, 4)] public string warningStop = "To stop at any time, <color=#FFCB47><b>hold both grip buttons for 2 seconds.</b></color>";
        public string readyLabel = "I'm ready";

        [Header("What you chose")]
        [Tooltip("Seconds between the lines appearing (each waits longer if its voiceover is longer).")]
        public float lineSeconds = 2f;
        public string choicesButton = "Continue";

        [Header("End message")]
        [TextArea(2, 4)] public string endMessage = "Too young to explain.\nNever too young to feel.";
        [Tooltip("Also show a line for each thing the player chose (the end beat's Choice Echoes) under the message.")]
        public bool showChoiceLines = false;

        [Header("For parents")]
        public string parentsTitle = "SUPPORTING A CHILD AFTER A CONFLICT";
        public string[] tipTitles = { "Initiate Contact", "Connect at Eye Level", "Offer Reassurance" };
        [TextArea(2, 4)] public string[] tipWords = { "Take the first step\u2014do not wait for your child to approach you.", "Kneel down until you are at their height.", "Speak gently: \u201CThis is not your fault. We both love you.\u201D" };
        public string thanks = "Thank you. You may remove the headset now.";

        readonly List<Graphic> _fade = new List<Graphic>();
        readonly List<float> _alpha = new List<float>();
        readonly List<Graphic> _lines = new List<Graphic>();
        /// <summary>True when the visitor pressed the restart button on the end board (the story goes back to the start).</summary>
        public bool RestartRequested { get; private set; }

        /// <summary>Show a screen and wait: until its button is used (Start, Warning), or for the given seconds (the end screens).</summary>
        public IEnumerator Show(ScreenKind kind, Transform head, string choiceLines, float seconds, Func<bool> skip, IList<AudioClip> lineClips = null)
        {
            if (kind == ScreenKind.None || head == null) yield break;
            _fade.Clear(); _alpha.Clear(); _lines.Clear(); RestartRequested = false; _holdStill = false;
            StoryInteractable restart = null; RawImage restartDisc = null;
            var root = new GameObject("Screen: " + kind); ChoiceCards.Track(root);
            Spot(head, out var p0, out var r0, out var s0);
            root.transform.SetPositionAndRotation(p0, r0);
            root.transform.localScale = Vector3.one * s0;
            _gliding = false;
            var canvas = UIKit.MakeCanvas("Screen", root.transform, Vector3.zero, new Vector2(1600, 900), unit, 130);
            Transform c = canvas.transform;

            StoryInteractable button = null; Image pill = null;
            switch (kind)
            {
                case ScreenKind.Start: button = BuildStart(c, root.transform, out pill); break;
                case ScreenKind.Warning: button = BuildWarning(c, root.transform, out pill); break;
                case ScreenKind.EndMessage: BuildEnd(c, choiceLines); if (restartButton) restart = RestartButton(root.transform, out restartDisc); break;
                case ScreenKind.ForParents: BuildParents(c); break;
                case ScreenKind.Choices: button = BuildChoices(c, root.transform, choiceLines, out pill); break;
            }
            foreach (var g in _fade) { _alpha.Add(g.color.a); UIOnTop.Apply(g); }
            // the choice lines start hidden and appear one by one
            var lineIdx = new List<int>();
            foreach (var l in _lines) { int i = _fade.IndexOf(l); if (i >= 0) { lineIdx.Add(i); } }
            var lineFull = new List<float>();
            foreach (int i in lineIdx) { lineFull.Add(_alpha[i]); _alpha[i] = 0f; }

            AudioClip voice = kind == ScreenKind.Start ? startVoice : kind == ScreenKind.Warning ? warningVoice
                            : kind == ScreenKind.EndMessage ? endMessageVoice : forParentsVoice;
            AudioSource src = null;
            if (voice)
            {
                src = gameObject.GetComponent<AudioSource>();
                if (src == null) { src = gameObject.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 0f; }
                src.clip = voice; src.volume = voiceVolume; src.Play();
                seconds = Mathf.Max(seconds, voice.length + 1.5f);   // the timed screens stay up until the voice has finished
            }
            yield return FadeAll(0f, 1f, 0.6f);
            if (kind == ScreenKind.Choices)
            {
                yield return new WaitForSeconds(0.4f);
                for (int n = 0; n < lineIdx.Count && !(skip != null && skip()); n++)
                {
                    AudioClip clip = lineClips != null && n < lineClips.Count ? lineClips[n] : null;
                    if (clip)
                    {
                        if (src == null) { src = gameObject.GetComponent<AudioSource>(); if (src == null) { src = gameObject.AddComponent<AudioSource>(); src.playOnAwake = false; src.spatialBlend = 0f; } }
                        src.PlayOneShot(clip, voiceVolume);
                    }
                    float wait = Mathf.Max(lineSeconds, clip ? clip.length + 0.3f : 0f);
                    for (float s = 0; s < wait && !(skip != null && skip()); s += Time.deltaTime)
                    {
                        _alpha[lineIdx[n]] = lineFull[n] * Mathf.Clamp01(s / 0.6f); Set(1f);
                        Follow(root.transform, head);
                        yield return null;
                    }
                    _alpha[lineIdx[n]] = lineFull[n]; Set(1f);
                }
                if (button) { button.gameObject.SetActive(true); foreach (var g in button.GetComponentsInChildren<Graphic>(true)) UIOnTop.Apply(g); }
            }
            if (button)
            {
                yield return new WaitForSeconds(0.6f);   // so a press from the last visitor doesn't skip it
                button.Available = true;
                float t = 0f;
                while (!button.WasUsed && !(skip != null && skip()))
                {
                    t += Time.deltaTime;
                    _holdStill = button.Highlighted;
                    Follow(root.transform, head);
                    bool hi = button.Highlighted;
                    button.transform.localScale = Vector3.one * Mathf.MoveTowards(button.transform.localScale.x, hi ? 1.08f : 1f, Time.deltaTime * 1.5f);
                    if (pill) pill.color = hi ? new Color(1f, 0.88f, 0.5f) : gold;
                    yield return null;
                }
            }
            else
            {
                float t = 0f;
                if (restart) { yield return new WaitForSeconds(0.6f); restart.Available = true; }
                // with a restart button the end board stays until it's pressed (Event Mode still starts over when the headset comes off)
                while ((restart || t < seconds) && !(skip != null && skip()))
                {
                    t += Time.deltaTime;
                    _holdStill = restart && restart.Highlighted;
                    Follow(root.transform, head);
                    if (restart)
                    {
                        if (restart.WasUsed) { RestartRequested = true; break; }
                        bool hi = restart.Highlighted;
                        restart.transform.localScale = Vector3.one * Mathf.MoveTowards(restart.transform.localScale.x, hi ? 1.15f : 1f, Time.deltaTime * 1.5f);
                        if (restartDisc) restartDisc.color = hi ? new Color(0.16f, 0.16f, 0.22f, 0.96f) : new Color(0.08f, 0.08f, 0.11f, 0.92f);
                        if (_restartRing) _restartRing.color = hi ? Color.white : gold;
                    }
                    yield return null;
                }
            }
            if (src && src.isPlaying && (skip != null && skip())) src.Stop();
            yield return FadeAll(1f, 0f, 0.5f);
            if (src && src.isPlaying && src.clip == voice) src.Stop();
            Destroy(root);
        }

        bool _gliding, _holdStill; Vector3 _toPos; Quaternion _toRot; float _toScale;

        /// <summary>Is the view (the centre dot) on the page, anywhere from corner to corner? Then it stays still, so a corner button can be aimed at.</summary>
        bool LookingAtPage(Transform root, Transform head)
        {
            var plane = new Plane(root.forward, root.position);
            var ray = new Ray(head.position, head.forward);
            if (!plane.Raycast(ray, out float d) || d <= 0f) return false;
            Vector3 local = root.InverseTransformPoint(ray.GetPoint(d)) / unit;   // canvas units
            return Mathf.Abs(local.x) <= 800f && Mathf.Abs(local.y) <= 450f;
        }

        /// <summary>Where the screen goes: straight ahead (level), closer and smaller if a wall is in the way, so the buttons can always be pointed at.</summary>
        void Spot(Transform head, out Vector3 pos, out Quaternion rot, out float scale)
        {
            // where the player is looking, but never far up or down (so a page still appears in view if they were looking down at the box)
            Vector3 flat = head.forward; flat.y = 0; if (flat.sqrMagnitude < 1e-4f) flat = Vector3.forward; flat.Normalize();
            float pitch = Mathf.Clamp(Mathf.Asin(Mathf.Clamp(head.forward.y, -1f, 1f)) * Mathf.Rad2Deg, -maxDownAngle, maxUpAngle);
            Vector3 fwd = Quaternion.AngleAxis(-pitch, Vector3.Cross(Vector3.up, flat)) * flat;
            rot = Quaternion.LookRotation(fwd, Vector3.up);
            float d = distance;
            foreach (float x in new[] { 0f, -0.8f, 0.8f })
            {
                Vector3 to = rot * new Vector3(x, 0f, distance); float len = to.magnitude;
                if (Physics.Raycast(head.position, to / len, out var hit, len + 0.1f, ~0, QueryTriggerInteraction.Ignore))
                    d = Mathf.Min(d, Mathf.Max(0.5f, (hit.distance - 0.1f) * distance / len));
            }
            pos = head.position + fwd * d; scale = d / distance;
        }

        /// <summary>Keeps the screen in view: if the player turns away (or walks off), it glides back in front. Otherwise it holds still, so a button can be pointed at.</summary>
        void Follow(Transform root, Transform head)
        {
            if (!followView || head == null) return;
            if (!_gliding)
            {
                Vector3 to = root.position - head.position;
                bool away = Vector3.Angle(head.forward, to) > followAngle && !LookingAtPage(root, head);   // up, down or to the side, and not looking at any part of it
                if (_holdStill) away = false;   // pointing at one of its buttons: never move it out from under the dot
                bool moved = Mathf.Abs(to.magnitude - distance * root.localScale.x) > 0.5f;
                if (away || moved) { _gliding = true; Spot(head, out _toPos, out _toRot, out _toScale); }
            }
            if (_gliding)
            {
                float k = 1f - Mathf.Exp(-Time.deltaTime * 4f);
                root.position = Vector3.Lerp(root.position, _toPos, k);
                root.rotation = Quaternion.Slerp(root.rotation, _toRot, k);
                root.localScale = Vector3.one * Mathf.Lerp(root.localScale.x, _toScale, k);
                if ((root.position - _toPos).sqrMagnitude < 0.0004f && Quaternion.Angle(root.rotation, _toRot) < 1f) _gliding = false;
            }
        }

        IEnumerator FadeAll(float from, float to, float seconds)
        {
            for (float s = 0f; s <= seconds; s += Time.deltaTime)
            {
                Set(Mathf.Lerp(from, to, s / seconds));
                yield return null;
            }
            Set(to);
        }

        void Set(float k)
        {
            for (int i = 0; i < _fade.Count; i++)
                if (_fade[i]) { var col = _fade[i].color; col.a = _alpha[i] * k; _fade[i].color = col; }
        }

        // ---------- building blocks ----------

        T Add<T>(T g) where T : Graphic { _fade.Add(g); return g; }

        RawImage Pic(string name, Transform parent, string file, Vector2 size, Vector2 pos, Color? tint = null)
        {
            var tex = UIKit.Picture(file);
            var p = Add(UIKit.Picture(name, parent, tex, size, pos));
            if (tint.HasValue) p.color = tint.Value;
            return p;
        }

        Text Words(string name, Transform parent, Font font, int size, Color color, TextAnchor align, Vector2 box, Vector2 pos, string text)
        {
            var t = Add(UIKit.Label(name, parent, font, size, color, align, box, pos));
            t.supportRichText = true; t.text = text; t.lineSpacing = 1.1f;
            return t;
        }

        /// <summary>A gold pill button, like Continue on the empathy guide. pos is in canvas units.</summary>
        StoryInteractable Button(Transform canvas, Transform root, string label, Vector2 pos, Vector2 size, out Image pill)
        {
            var b = new GameObject(label); ChoiceCards.Track(b);
            b.SetActive(false);
            b.transform.SetParent(root, false);
            b.transform.localPosition = new Vector3(pos.x * unit, pos.y * unit, -0.01f);
            var col = b.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(size.x * unit, size.y * unit, 0.03f);
            var bc = UIKit.MakeCanvas("Button", b.transform, Vector3.zero, size, unit, 132);
            pill = Add(UIKit.Panel("Pill", bc.transform, UIKit.Rounded, gold, size, Vector2.zero, sliced: true));
            pill.pixelsPerUnitMultiplier = 40f / (size.y * 0.5f);   // a true pill: the rounded sprite's 40 px corners become exactly half the height
            Words("Text", bc.transform, UIKit.Bold, 40, new Color(0.1f, 0.09f, 0.07f), TextAnchor.MiddleCenter, size, Vector2.zero, label);
            var it = b.AddComponent<StoryInteractable>();
            it.prompt = label; it.showMarker = false; it.showPrompt = false; it.holdWhenUsed = false; it.reusable = false; it.onlyWhenStoryAsks = false;
            it.maxDistance = 4f;
            b.SetActive(true);
            it.Available = false;
            return it;
        }

        StoryInteractable BuildStart(Transform c, Transform root, out Image pill)
        {
            Pic("Background", c, "screen_start_bg", new Vector2(1600, 900), Vector2.zero);
            // the logo, top left (swap Resources/UI/logo.png for a bigger file; it keeps its shape)
            var logoTex = UIKit.Picture("logo");
            float lh = 560f, lw = logoTex ? lh * logoTex.width / logoTex.height : lh;
            Pic("Logo", c, "logo", new Vector2(lw, lh), new Vector2(-800 + 120 + lw * 0.5f, 450 - 40 - lh * 0.5f));
            Words("Tagline", c, UIKit.Regular, 38, cream, TextAnchor.MiddleLeft, new Vector2(700, 60), new Vector2(-800 + 136 + 350, -198), tagline);
            Words("Hint", c, UIKit.Regular, 26, new Color(0.81f, 0.77f, 0.71f), TextAnchor.MiddleLeft, new Vector2(700, 40), new Vector2(-800 + 136 + 350, -358), beginHint);
            return Button(c, root, beginLabel, new Vector2(-800 + 136 + 122, -276), new Vector2(244, 96), out pill);
        }

        StoryInteractable BuildWarning(Transform c, Transform root, out Image pill)
        {
            Pic("Background", c, "screen_bg", new Vector2(1600, 900), Vector2.zero);
            Words("Title", c, UIKit.Hand, 76, Color.white, TextAnchor.MiddleCenter, new Vector2(1400, 100), new Vector2(0, 314), warningTitle);
            string[] icons = { "icon_sound", "icon_heart", "icon_stop" };
            string[] lines = { warningShouting, warningOkay, warningStop };
            float[] ys = { 176, 52, -70 };
            for (int i = 0; i < 3; i++)
            {
                Pic("Icon Circle " + (i + 1), c, "disc", new Vector2(92, 92), new Vector2(-614, ys[i]), new Color(0.227f, 0.196f, 0.165f));
                Pic("Icon " + (i + 1), c, icons[i], new Vector2(50, 50), new Vector2(-614, ys[i]));
                Words("Line " + (i + 1), c, UIKit.Regular, 34, cream, TextAnchor.MiddleLeft, new Vector2(1100, 110), new Vector2(-536 + 550, ys[i]), lines[i]);
            }
            return Button(c, root, readyLabel, new Vector2(0, -190), new Vector2(316, 96), out pill);
        }

        /// <summary>A small round button with a restart arrow, top left of the page.</summary>
        RawImage _restartRing;
        StoryInteractable RestartButton(Transform root, out RawImage disc)
        {
            var b = new GameObject("Restart"); ChoiceCards.Track(b);
            b.SetActive(false);
            b.transform.SetParent(root, false);
            Vector2 pos = new Vector2(-800 + 70, 450 - 70);
            b.transform.localPosition = new Vector3(pos.x * unit, pos.y * unit, -0.01f);
            var col = b.AddComponent<BoxCollider>(); col.isTrigger = true; col.size = new Vector3(100 * unit, 100 * unit, 0.03f);
            var bc = UIKit.MakeCanvas("Restart", b.transform, Vector3.zero, new Vector2(100, 100), unit, 132);
            // like the empathy bell: a dark circle, a thin gold ring, a white icon
            disc = Add(UIKit.Picture("Disc", bc.transform, UIKit.Picture("disc"), new Vector2(84, 84), Vector2.zero));
            disc.color = new Color(0.08f, 0.08f, 0.11f, 0.92f);
            _restartRing = Add(UIKit.Picture("Ring", bc.transform, UIKit.Picture("ring"), new Vector2(88, 88), Vector2.zero));
            _restartRing.color = gold;
            Add(UIKit.Picture("Icon", bc.transform, UIKit.Picture("icon_restart"), new Vector2(46, 46), Vector2.zero));
            var it = b.AddComponent<StoryInteractable>();
            it.prompt = "Start again"; it.showMarker = false; it.showPrompt = true; it.holdWhenUsed = false; it.reusable = false; it.onlyWhenStoryAsks = false;
            it.maxDistance = 4f;
            b.SetActive(true);
            it.Available = false;
            return it;
        }

        /// <summary>What you chose: one line for each choice, appearing one after another, then a button to the end board.</summary>
        StoryInteractable BuildChoices(Transform c, Transform root, string choiceLines, out Image pill)
        {
            Pic("Background", c, "screen_bg", new Vector2(1600, 900), Vector2.zero);
            var lines = string.IsNullOrEmpty(choiceLines) ? new string[0] : choiceLines.Split(new[] { "\n\n" }, StringSplitOptions.RemoveEmptyEntries);
            float step = 120f, top = (lines.Length - 1) * step * 0.5f + 70f;
            for (int i = 0; i < lines.Length; i++)
                _lines.Add(Words("Line " + (i + 1), c, UIKit.Hand, 58, Color.white, TextAnchor.MiddleCenter, new Vector2(1450, 110), new Vector2(0, top - i * step), lines[i].Trim()));
            var b = Button(c, root, choicesButton, new Vector2(0, -300), new Vector2(300, 96), out pill);
            b.gameObject.SetActive(false);   // appears after the last line
            return b;
        }

        /// <summary>The end board: the message, a thin line, then what parents can do after a fight.</summary>
        void BuildEnd(Transform c, string choiceLines)
        {
            Pic("Background", c, "screen_bg", new Vector2(1600, 900), Vector2.zero);
            bool lines = showChoiceLines && !string.IsNullOrEmpty(choiceLines);
            Words("Message", c, UIKit.Hand, 84, Color.white, TextAnchor.MiddleCenter, new Vector2(1400, 200), new Vector2(0, lines ? 300 : 255), endMessage);
            if (lines)
                Words("What I Chose", c, UIKit.Regular, 26, new Color(0.85f, 0.81f, 0.75f), TextAnchor.MiddleCenter, new Vector2(1300, 110), new Vector2(0, 150), choiceLines.Replace("\n\n", "\n"));
            Add(UIKit.Panel("Divider", c, null, new Color(1f, 1f, 1f, 0.22f), new Vector2(140, 2), new Vector2(0, lines ? 82 : 115)));
            Words("Heading", c, UIKit.Regular, 28, new Color(0.78f, 0.75f, 0.71f), TextAnchor.MiddleCenter, new Vector2(1400, 50), new Vector2(0, 20), parentsTitle);
            Tips(c, -135f, 190f, 46, 30);
            Words("Thanks", c, UIKit.Regular, 30, new Color(0.78f, 0.75f, 0.71f), TextAnchor.MiddleCenter, new Vector2(1400, 50), new Vector2(0, -345), thanks);
        }

        void Tips(Transform c, float y, float h, int titleSize, int wordSize)
        {
            int n = Mathf.Min(tipTitles.Length, tipWords.Length);
            float w = 474, gap = 30, x0 = -(n * w + (n - 1) * gap) * 0.5f + w * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float x = x0 + i * (w + gap);
                // a thin light edge, then the card
                var edge = Add(UIKit.Panel("Tip Edge " + (i + 1), c, UIKit.Rounded, new Color(1f, 1f, 1f, 0.12f), new Vector2(w + 4, h + 4), new Vector2(x, y), sliced: true));
                edge.pixelsPerUnitMultiplier = 0.9f;
                var card = Add(UIKit.Panel("Tip " + (i + 1), c, UIKit.Rounded, new Color(0.17f, 0.155f, 0.14f, 0.96f), new Vector2(w, h), new Vector2(x, y), sliced: true));
                card.pixelsPerUnitMultiplier = 0.9f;
                Words("Tip Title " + (i + 1), c, UIKit.Hand, titleSize, Color.white, TextAnchor.MiddleCenter, new Vector2(w - 30, 60), new Vector2(x, y + h * 0.5f - 46f), tipTitles[i]);
                Words("Tip Words " + (i + 1), c, UIKit.Regular, wordSize, new Color(0.85f, 0.82f, 0.78f), TextAnchor.UpperCenter, new Vector2(w - 50, 100), new Vector2(x, y + h * 0.5f - 84f - 50f), tipWords[i]);
            }
        }

        /// <summary>What parents can do on its own (the end board already has it; kept for a beat set to For Parents).</summary>
        void BuildParents(Transform c)
        {
            Pic("Background", c, "screen_bg", new Vector2(1600, 900), Vector2.zero);
            Words("Title", c, UIKit.Hand, 76, Color.white, TextAnchor.MiddleCenter, new Vector2(1400, 100), new Vector2(0, 220), parentsTitle);
            Tips(c, 0f, 256f, 54, 31);
            Words("Thanks", c, UIKit.Regular, 28, new Color(0.85f, 0.81f, 0.75f), TextAnchor.MiddleCenter, new Vector2(1400, 50), new Vector2(0, -220), thanks);
        }
    }
}
