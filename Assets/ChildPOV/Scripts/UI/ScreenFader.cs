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

        Font _cardFont; Color _cardColor; bool _cardSaved;

        public void ShowCard(string text) { if (cardText) { RestoreCardStyle(); cardText.text = text; cardText.enabled = true; } }

        /// <summary>Words on the white screen going into the memory: handwritten, dark grey.</summary>
        public void ShowMemoryCard(string text)
        {
            if (cardText == null) return;
            if (!_cardSaved) { _cardFont = cardText.font; _cardColor = cardText.color; _cardSaved = true; }
            cardText.font = UIKit.Hand; cardText.color = new Color(0.25f, 0.22f, 0.2f, 1f);
            cardText.text = text; cardText.enabled = true;
        }

        void RestoreCardStyle() { if (_cardSaved && cardText) { cardText.font = _cardFont; cardText.color = _cardColor; } }

        /// <summary>Fade to a colour (e.g. white for the memory flash).</summary>
        public IEnumerator FadeTo(Color color, float seconds) { yield return Fade(fadeImage, color, seconds); }

        /// <summary>Fade back to clear, keeping the current colour (white stays white while it fades).</summary>
        public IEnumerator FadeClear(float seconds)
        {
            if (fadeImage == null) yield break;
            var c = fadeImage.color; c.a = 0;
            yield return Fade(fadeImage, c, seconds);
        }
        public void HideCard() { if (cardText) cardText.enabled = false; }

        public IEnumerator FadeOut(float seconds) { yield return Fade(fadeImage, new Color(0, 0, 0, 1), seconds); }
        public IEnumerator FadeIn(float seconds) { yield return FadeClear(seconds); }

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
