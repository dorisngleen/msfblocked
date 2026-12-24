using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// Handwritten cards that float in front of the player for a choice ("Keep watching" / "Hide in my room").
    /// Point and pull the trigger (or look and press E). If nobody picks in time, the first card is picked:
    /// the child freezes. Built in code; the Story Manager adds it by itself.
    /// </summary>
    public class ChoiceCards : MonoBehaviour
    {
        [Tooltip("How far in front of the eyes the cards float (m).")]
        public float distance = 0.75f;
        [Tooltip("How far below the middle of the view the cards sit (m at their distance), so they never cover what you are looking at, like Daddy's face.")]
        public float below = 0.25f;
        [Tooltip("Card width (m).")]
        public float cardWidth = 0.3f;

        /// <summary>Make one card the player can point at. Also used by the empathy guide.</summary>
        static readonly List<GameObject> _spawned = new List<GameObject>();
        /// <summary>Remember a card or bell, so a restart can clear it away.</summary>
        public static void Track(GameObject go) { _spawned.RemoveAll(g => g == null); _spawned.Add(go); }
        /// <summary>Remove every choice card, bell and guide card still showing (the story restarted or was stopped).</summary>
        public static void ClearAll() { foreach (var g in _spawned) if (g) Destroy(g); _spawned.Clear(); }

        public static StoryInteractable MakeCard(string name, string text, string prompt, Vector3 pos, Quaternion rot, float width, Texture tex, Font font, int fontSize, Color textColor)
        {
            float height = width * 360f / 640f;
            var root = new GameObject(name);
            Track(root);
            root.SetActive(false);   // so the interactable is set up before it wakes
            root.transform.SetPositionAndRotation(pos, rot);

            var col = root.AddComponent<BoxCollider>();
            col.size = new Vector3(width, height, 0.03f);
            col.isTrigger = true;

            var canvas = UIKit.MakeCanvas("Card", root.transform, Vector3.zero, new Vector2(640, 360), width / 640f, 50);
            UIKit.Picture("Paper", canvas.transform, tex, new Vector2(640, 360), Vector2.zero);
            var t = UIKit.Label("Text", canvas.transform, font, fontSize, textColor, TextAnchor.MiddleCenter, new Vector2(560, 300), Vector2.zero);
            t.text = text;
            UIOnTop.Apply(t);   // never hidden inside a wall
            canvas.sortingOrder = 120;   // above the memory look and the dark room

            var it = root.AddComponent<StoryInteractable>();
            it.prompt = prompt; it.showMarker = false; it.holdWhenUsed = false; it.reusable = false; it.onlyWhenStoryAsks = false;
            it.maxDistance = 3f;
            it.glowColor = new Color(1f, 0.85f, 0.4f);
            root.SetActive(true);
            return it;
        }

        [Tooltip("The cards stay put while you look around a little (so you can point at each one), and float back in front of you if you look further away than this (degrees).")]
        public float followAngle = 26f;
        public string question = "What do you do?";
        [Tooltip("Optional small words on the card that happens if the countdown runs out (empty: none).")]
        public string defaultNote = "";

        /// <summary>Show the cards and wait for a pick. picked gets the option's index.
        /// A countdown under the default card runs once the cards are fully in; when it runs out the default is picked.</summary>
        public IEnumerator Ask(PlayerRig rig, IList<ChoiceOption> options, float seconds, Action<int> picked, Func<bool> cancelled = null)
        {
            if (options == null || options.Count == 0 || rig == null || rig.head == null) { picked?.Invoke(0); yield break; }
            Transform head = rig.head;
            int def = 0;
            for (int i = 0; i < options.Count; i++) if (options[i].isDefault) { def = i; break; }

            // everything hangs off one group that follows the view, up or down too
            var group = new GameObject("Choice"); Track(group);
            _dir = Gaze(head); _dist = distance;
            group.transform.SetPositionAndRotation(head.position + _dir * distance, Quaternion.LookRotation(_dir, Vector3.up));
            var tex = UIKit.Picture("card_paper");
            var cards = new List<StoryInteractable>();
            float spacing = cardWidth + 0.06f;
            var basePos = new List<Vector3>();
            for (int i = 0; i < options.Count; i++)
            {
                float x = (i - (options.Count - 1) * 0.5f) * spacing;
                var card = MakeCard("Choice: " + options[i].label, options[i].label, options[i].label, group.transform.position, group.transform.rotation, cardWidth, tex, UIKit.Hand, 92, new Color(0.18f, 0.15f, 0.13f));
                card.transform.SetParent(group.transform, false);
                card.transform.localPosition = new Vector3(x, 0, 0);
                card.transform.localRotation = Quaternion.Euler(0, Mathf.Atan2(x, distance) * Mathf.Rad2Deg, 0);   // each card turned to face you
                card.transform.localScale = Vector3.one * 0.01f;
                cards.Add(card); basePos.Add(card.transform.localPosition);
            }

            // the question above, the countdown under the default card
            float cardH = cardWidth * 360f / 640f;
            var top = UIKit.MakeCanvas("Question", group.transform, new Vector3(0, cardH * 0.5f + 0.03f, 0), new Vector2(900, 80), 0.00045f, 120);
            var q = UIKit.Label("Text", top.transform, UIKit.Bold, 52, Color.white, TextAnchor.MiddleCenter, new Vector2(900, 80), Vector2.zero);
            q.text = question;
            var qo = q.gameObject.AddComponent<Outline>(); qo.effectColor = new Color(0, 0, 0, 0.8f); qo.effectDistance = new Vector2(2.5f, -2.5f);
            UIOnTop.Apply(q); top.sortingOrder = 121;
            // the countdown: always at the bottom, in the middle, under both cards
            var timer = UIKit.MakeCanvas("Countdown", group.transform, new Vector3(0f, -cardH * 0.5f - 0.035f, 0), new Vector2(600, 70), cardWidth / 600f, 120);
            // the default card says so, quietly
            var defCanvas = cards[def] ? cards[def].transform.Find("Card") : null;
            if (defCanvas && !string.IsNullOrEmpty(defaultNote))
            {
                var note = UIKit.Label("If Time Runs Out", defCanvas, UIKit.Regular, 46, new Color(0.35f, 0.3f, 0.26f), TextAnchor.MiddleCenter, new Vector2(600, 60), new Vector2(0, -122));
                note.text = defaultNote;
                UIOnTop.Apply(note);
            }
            var track = UIKit.Panel("Track", timer.transform, UIKit.Rounded, new Color(0.08f, 0.08f, 0.11f, 0.85f), new Vector2(420, 26), new Vector2(-60, 0), sliced: true);
            var fill = UIKit.Panel("Fill", timer.transform, UIKit.Rounded, new Color(1f, 0.8f, 0.3f), new Vector2(412, 18), new Vector2(-60, 0), sliced: true);
            fill.rectTransform.pivot = new Vector2(0f, 0.5f); fill.rectTransform.anchoredPosition = new Vector2(-60 - 206, 0);
            var num = UIKit.Label("Seconds", timer.transform, UIKit.Bold, 44, Color.white, TextAnchor.MiddleLeft, new Vector2(110, 70), new Vector2(225, 0));
            var no = num.gameObject.AddComponent<Outline>(); no.effectColor = new Color(0, 0, 0, 0.8f); no.effectDistance = new Vector2(2, -2);
            UIOnTop.Apply(num); timer.sortingOrder = 121;
            float total = seconds > 0 ? seconds : 10f;
            num.text = Mathf.CeilToInt(total).ToString();
            var timerGroup = timer.gameObject.AddComponent<CanvasGroup>(); timerGroup.alpha = 0f;

            // pop in (the countdown waits until the cards are fully there)
            for (float t = 0; t < 0.35f; t += Time.deltaTime)
            {
                float s = Mathf.SmoothStep(0.01f, 1f, t / 0.35f);
                foreach (var c in cards) if (c) c.transform.localScale = Vector3.one * s;
                Follow(group.transform, head);
                yield return null;
            }
            foreach (var c in cards) if (c) c.transform.localScale = Vector3.one;
            timerGroup.alpha = 1f;

            int chosen = -1;
            float timer01 = 0f, left = total;
            while (chosen < 0)
            {
                left -= Time.deltaTime;
                timer01 = Mathf.Clamp01(left / total);
                fill.rectTransform.sizeDelta = new Vector2(Mathf.Max(18f, 412f * timer01), 18);
                num.text = Mathf.Max(0, Mathf.CeilToInt(left)).ToString();
                fill.color = left < 3f ? Color.Lerp(new Color(1f, 0.8f, 0.3f), new Color(1f, 0.55f, 0.45f), 0.5f + 0.5f * Mathf.Sin(Time.time * 8f)) : new Color(1f, 0.8f, 0.3f);
                Follow(group.transform, head);
                for (int i = 0; i < cards.Count; i++)
                {
                    if (cards[i] == null) continue;
                    cards[i].transform.localPosition = basePos[i] + Vector3.up * Mathf.Sin(Time.time * 1.6f + i) * 0.006f;
                    float target = cards[i].Highlighted ? 1.12f : 1f;   // the card you point at grows a little
                    cards[i].transform.localScale = Vector3.one * Mathf.MoveTowards(cards[i].transform.localScale.x, target, Time.deltaTime * 1.5f);
                    if (cards[i].WasUsed) chosen = i;
                }
                if (left <= 0f || (cancelled != null && cancelled())) chosen = def;   // froze: the default happens
                yield return null;
            }
            timerGroup.alpha = 0f; q.enabled = false;
            // the picked card stays a moment, the others fall away
            for (float t = 0; t < 0.5f; t += Time.deltaTime)
            {
                for (int i = 0; i < cards.Count; i++)
                {
                    if (cards[i] == null) continue;
                    float k = t / 0.5f;
                    cards[i].transform.localScale = Vector3.one * (i == chosen ? 1f + 0.08f * Mathf.Sin(k * Mathf.PI) : Mathf.Lerp(1f, 0.01f, k));
                }
                yield return null;
            }
            Destroy(group);
            picked?.Invoke(chosen);
        }

        [Tooltip("How far up or down the cards may go to stay in view (degrees). Looking further down or up still shows them, near the edge of the view.")]
        public float maxPitch = 65f;

        Vector3 _dir; float _dist;

        /// <summary>Where the player is looking, with the cards a little below the middle of the view, kept within maxPitch.</summary>
        Vector3 Gaze(Transform head)
        {
            Vector3 f = head.forward;
            float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg;
            float pitch = Mathf.Asin(Mathf.Clamp(f.y, -1f, 1f)) * Mathf.Rad2Deg - Mathf.Atan2(below, distance) * Mathf.Rad2Deg;
            if (new Vector2(f.x, f.z).sqrMagnitude < 1e-4f) yaw = head.eulerAngles.y;   // straight up or down: use the head's turn
            pitch = Mathf.Clamp(pitch, -maxPitch, maxPitch);
            return Quaternion.Euler(-pitch, yaw, 0f) * Vector3.forward;
        }

        /// <summary>Stay put while the player looks around a little; float back into view (left, right, up or down) if they look further away.
        /// The cards come closer, and shrink to match, if a wall, the floor or the shoes would be in the way, so they can always be pointed at.</summary>
        void Follow(Transform group, Transform head)
        {
            Vector3 look = Gaze(head);
            float off = Vector3.Angle(_dir, look);
            if (off > followAngle) _dir = Vector3.Slerp(_dir, look, Mathf.Clamp01(Time.deltaTime * 3f * (off - followAngle) / 10f)).normalized;
            Quaternion rot = Quaternion.LookRotation(_dir, Vector3.up);   // facing the eyes, no roll: upright and readable
            // check the middle and both ends of the row, at full distance
            float half = cardWidth + 0.03f, d = distance;
            foreach (float x in new[] { 0f, -half, half })
            {
                Vector3 p = head.position + rot * new Vector3(x, 0f, distance);
                Vector3 to = p - head.position; float len = to.magnitude;
                if (Physics.Raycast(head.position, to / len, out var hit, len + 0.1f, ~0, QueryTriggerInteraction.Ignore))
                    d = Mathf.Min(d, Mathf.Max(0.3f, (hit.distance - 0.08f) * distance / len));
            }
            _dist = Mathf.Lerp(_dist, d, d < _dist ? 1f : Time.deltaTime * 3f);   // come in at once, go back out gently
            group.position = head.position + _dir * _dist;
            group.rotation = rot;
            group.localScale = Vector3.one * (_dist / distance);   // same size in view at any distance
        }
    }
}
