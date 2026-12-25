using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ChildPOV
{
    public enum ScreenKind { None, Start, Warning, EndMessage, ForParents }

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

        [Header("End message")]
        [TextArea(2, 4)] public string endMessage = "Too little to explain.\nNot too little to feel.";

        [Header("For parents")]
        public string parentsTitle = "After a fight";
        public string[] tipTitles = { "Go to them", "Get down low", "Tell them" };
        [TextArea(2, 4)] public string[] tipWords = { "Don't wait for your child to come to you.", "Kneel until you are at their height.", "\"This is not your fault. We both love you.\"" };
        public string supportLead = "Need someone to talk to?";
        [Tooltip("PLACEHOLDER: replace with the support contact confirmed by MSF.")]
        public string supportContact = "[MSF support contact goes here]";
        public string thanks = "Thank you. You can take off the headset now.";

        readonly List<Graphic> _fade = new List<Graphic>();
        readonly List<float> _alpha = new List<float>();

        /// <summary>Show a screen and wait: until its button is used (Start, Warning), or for the given seconds (the end screens).</summary>
        public IEnumerator Show(ScreenKind kind, Transform head, string choiceLines, float seconds, Func<bool> skip)
        {
            if (kind == ScreenKind.None || head == null) yield break;
            _fade.Clear(); _alpha.Clear();
            var root = new GameObject("Screen: " + kind); ChoiceCards.Track(root);
            Vector3 fwd = head.forward; fwd.y = 0; if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward; fwd.Normalize();
            // come closer (and smaller, so it looks the same) if a wall is in the way, so the buttons can always be pointed at
            Quaternion rot = Quaternion.LookRotation(fwd, Vector3.up);
            float d = distance;
            foreach (float x in new[] { 0f, -0.8f, 0.8f })
            {
                Vector3 to = rot * new Vector3(x, 0f, distance); float len = to.magnitude;
                if (Physics.Raycast(head.position, to / len, out var hit, len + 0.1f, ~0, QueryTriggerInteraction.Ignore))
                    d = Mathf.Min(d, Mathf.Max(0.5f, (hit.distance - 0.1f) * distance / len));
            }
            root.transform.SetPositionAndRotation(head.position + fwd * d, rot);
            root.transform.localScale = Vector3.one * (d / distance);
            var canvas = UIKit.MakeCanvas("Screen", root.transform, Vector3.zero, new Vector2(1600, 900), unit, 130);
            Transform c = canvas.transform;

            StoryInteractable button = null; Image pill = null;
            switch (kind)
            {
                case ScreenKind.Start: button = BuildStart(c, root.transform, out pill); break;
                case ScreenKind.Warning: button = BuildWarning(c, root.transform, out pill); break;
                case ScreenKind.EndMessage: BuildEnd(c, choiceLines); break;
                case ScreenKind.ForParents: BuildParents(c); break;
            }
            foreach (var g in _fade) { _alpha.Add(g.color.a); UIOnTop.Apply(g); }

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
            if (button)
            {
                yield return new WaitForSeconds(0.6f);   // so a press from the last visitor doesn't skip it
                button.Available = true;
                float t = 0f;
                while (!button.WasUsed && !(skip != null && skip()))
                {
                    t += Time.deltaTime;
                    bool hi = button.Highlighted;
                    button.transform.localScale = Vector3.one * Mathf.MoveTowards(button.transform.localScale.x, hi ? 1.08f : 1f, Time.deltaTime * 1.5f);
                    if (pill) pill.color = hi ? new Color(1f, 0.88f, 0.5f) : gold;
                    yield return null;
                }
            }
            else
            {
                float t = 0f;
                while (t < seconds && !(skip != null && skip())) { t += Time.deltaTime; yield return null; }
            }
            if (src && src.isPlaying && (skip != null && skip())) src.Stop();
            yield return FadeAll(1f, 0f, 0.5f);
            if (src && src.isPlaying && src.clip == voice) src.Stop();
            Destroy(root);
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
            pill.pixelsPerUnitMultiplier = 0.45f;   // fully round ends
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
            Words("Tagline", c, UIKit.Regular, 38, cream, TextAnchor.MiddleLeft, new Vector2(700, 60), new Vector2(-800 + 136 + 350, -222), tagline);
            Words("Hint", c, UIKit.Regular, 26, new Color(0.81f, 0.77f, 0.71f), TextAnchor.MiddleLeft, new Vector2(700, 40), new Vector2(-800 + 136 + 350, -418), beginHint);
            return Button(c, root, beginLabel, new Vector2(-800 + 136 + 122, -333), new Vector2(244, 96), out pill);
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

        void BuildEnd(Transform c, string choiceLines)
        {
            Pic("Background", c, "screen_bg", new Vector2(1600, 900), Vector2.zero);
            Pic("Heart", c, "heart_4", new Vector2(250, 250), new Vector2(0, 230));
            Words("Message", c, UIKit.Hand, 84, Color.white, TextAnchor.MiddleCenter, new Vector2(1400, 220), new Vector2(0, 0), endMessage);
            if (!string.IsNullOrEmpty(choiceLines))
                Words("What I Chose", c, UIKit.Regular, 32, new Color(0.85f, 0.81f, 0.75f), TextAnchor.UpperCenter, new Vector2(1300, 280), new Vector2(0, -280), choiceLines);
        }

        void BuildParents(Transform c)
        {
            Pic("Background", c, "screen_bg", new Vector2(1600, 900), Vector2.zero);
            Words("Title", c, UIKit.Hand, 76, Color.white, TextAnchor.MiddleCenter, new Vector2(1400, 100), new Vector2(0, 300), parentsTitle);
            int n = Mathf.Min(tipTitles.Length, tipWords.Length);
            float w = 456, gap = 28, x0 = -(n * w + (n - 1) * gap) * 0.5f + w * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float x = x0 + i * (w + gap);
                var card = Add(UIKit.Panel("Tip " + (i + 1), c, UIKit.Rounded, new Color(0.173f, 0.149f, 0.125f), new Vector2(w, 256), new Vector2(x, 112), sliced: true));
                card.pixelsPerUnitMultiplier = 0.6f;
                Words("Tip Title " + (i + 1), c, UIKit.Hand, 54, Color.white, TextAnchor.MiddleCenter, new Vector2(w - 40, 70), new Vector2(x, 172), tipTitles[i]);
                Words("Tip Words " + (i + 1), c, UIKit.Regular, 31, cream, TextAnchor.UpperCenter, new Vector2(w - 60, 130), new Vector2(x, 72), tipWords[i]);
            }
            Pic("Support Frame", c, "dashed_frame", new Vector2(1420, 100), new Vector2(0, -150));
            Words("Support", c, UIKit.Bold, 32, Color.white, TextAnchor.MiddleCenter, new Vector2(1380, 90), new Vector2(0, -150),
                  supportLead + "   <color=#FFCB47>" + supportContact + "</color>");
            Words("Thanks", c, UIKit.Regular, 28, new Color(0.85f, 0.81f, 0.75f), TextAnchor.MiddleCenter, new Vector2(1400, 50), new Vector2(0, -258), thanks);
        }
    }
}
