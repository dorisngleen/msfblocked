using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// Full-view black overlay right in front of the eyes, used for fades between beats.
    /// Also shows end-card text on black (the cards themselves are written into the last beat).
    /// The flashback look is not done here: post-processing hooks into StoryManager > On Flashback.
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        public Image fadeImage;   // black fade
        [Tooltip("Big text shown on black (end cards). Lives on its own canvas further away so it is comfortable to read.")]
        public Text cardText;

        void Awake()
        {
            if (fadeImage) fadeImage.color = new Color(0, 0, 0, 0);
            UIOnTop.Apply(fadeImage);
            UIOnTop.Apply(cardText);
            HideCard();
        }

        public void ShowCard(string text) { if (cardText) { cardText.text = text; cardText.enabled = true; } }
        public void HideCard() { if (cardText) cardText.enabled = false; }

        public IEnumerator FadeOut(float seconds) { yield return Fade(fadeImage, new Color(0, 0, 0, 1), seconds); }
        public IEnumerator FadeIn(float seconds) { yield return Fade(fadeImage, new Color(0, 0, 0, 0), seconds); }

        static IEnumerator Fade(Image img, Color to, float seconds)
        {
            if (img == null) yield break;
            Color from = img.color;
            float t = 0;
            while (t < seconds)
            {
                t += Time.deltaTime;
                img.color = Color.Lerp(from, to, seconds <= 0 ? 1 : t / seconds);
                yield return null;
            }
            img.color = to;
        }
    }
}
