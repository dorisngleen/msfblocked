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
        [Tooltip("How far below eye level (m).")]
        public float below = 0.12f;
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

            var it = root.AddComponent<StoryInteractable>();
            it.prompt = prompt; it.showMarker = false; it.holdWhenUsed = false; it.reusable = false; it.onlyWhenStoryAsks = false;
            it.maxDistance = 3f;
            it.glowColor = new Color(1f, 0.85f, 0.4f);
            root.SetActive(true);
            return it;
        }

        /// <summary>Show the cards and wait for a pick. picked gets the option's index.</summary>
        public IEnumerator Ask(PlayerRig rig, IList<ChoiceOption> options, float seconds, Action<int> picked, Func<bool> cancelled = null)
        {
            if (options == null || options.Count == 0 || rig == null || rig.head == null) { picked?.Invoke(0); yield break; }
            Transform head = rig.head;
            Vector3 fwd = head.forward; fwd.y = 0; fwd = fwd.sqrMagnitude < 1e-4f ? Vector3.forward : fwd.normalized;
            Vector3 right = Vector3.Cross(Vector3.up, fwd);
            Vector3 centre = head.position + fwd * distance - Vector3.up * below;
            var tex = UIKit.Picture("card_paper");
            var cards = new List<StoryInteractable>();
            float spacing = cardWidth + 0.06f;
            for (int i = 0; i < options.Count; i++)
            {
                float x = (i - (options.Count - 1) * 0.5f) * spacing;
                Vector3 p = centre + right * x;
                var rot = Quaternion.LookRotation(p - head.position, Vector3.up);
                var card = MakeCard("Choice: " + options[i].label, options[i].label, options[i].label, p, rot, cardWidth, tex, UIKit.Hand, 92, new Color(0.18f, 0.15f, 0.13f));
                card.transform.localScale = Vector3.one * 0.01f;
                cards.Add(card);
            }
            // pop in
            for (float t = 0; t < 0.35f; t += Time.deltaTime)
            {
                float s = Mathf.SmoothStep(0.01f, 1f, t / 0.35f);
                foreach (var c in cards) if (c) c.transform.localScale = Vector3.one * s;
                yield return null;
            }
            foreach (var c in cards) if (c) c.transform.localScale = Vector3.one;

            int chosen = -1;
            float timer = 0f;
            var basePos = new List<Vector3>(); foreach (var c in cards) basePos.Add(c.transform.position);
            while (chosen < 0)
            {
                timer += Time.deltaTime;
                for (int i = 0; i < cards.Count; i++)
                {
                    if (cards[i] == null) continue;
                    cards[i].transform.position = basePos[i] + Vector3.up * Mathf.Sin(Time.time * 1.6f + i) * 0.008f;
                    float target = cards[i].Highlighted ? 1.12f : 1f;   // the card you point at grows a little
                    cards[i].transform.localScale = Vector3.one * Mathf.MoveTowards(cards[i].transform.localScale.x, target, Time.deltaTime * 1.5f);
                    if (cards[i].WasUsed) chosen = i;
                }
                if ((seconds > 0 && timer >= seconds) || (cancelled != null && cancelled())) chosen = 0;   // froze: nothing picked
                yield return null;
            }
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
            foreach (var c in cards) if (c) Destroy(c.gameObject);
            picked?.Invoke(chosen);
        }
    }
}
