using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// Speech-bubble style subtitles that float in front of the player's eyes.
    /// Colours follow the storyboard: Daddy blue, Mommy pink, child purple.
    /// </summary>
    public class SubtitleDisplay : MonoBehaviour
    {
        public Text label;
        public Image background;
        public Color daddyColor = new Color(0.20f, 0.55f, 0.80f, 0.92f);
        public Color mommyColor = new Color(0.93f, 0.40f, 0.66f, 0.92f);
        public Color childColor = new Color(0.66f, 0.45f, 0.90f, 0.92f);
        public Color narratorColor = new Color(0.1f, 0.1f, 0.1f, 0.75f);

        void Awake() { UIOnTop.Apply(label); Hide(); }

        public void Show(Speaker who, string text)
        {
            if (label == null) return;
            label.text = text;
            if (background)
            {
                background.color = who switch
                {
                    Speaker.Daddy => daddyColor,
                    Speaker.Mommy => mommyColor,
                    Speaker.Child => childColor,
                    _ => narratorColor
                };
                background.enabled = true;
            }
            label.enabled = true;
        }

        public void Hide()
        {
            if (label) label.enabled = false;
            if (background) background.enabled = false;
        }
    }
}
