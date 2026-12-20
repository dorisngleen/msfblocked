using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// Full-view colour overlay right in front of the eyes. Used for fades between beats
    /// and for the warm sepia tint during the flashback.
    /// </summary>
    public class ScreenFader : MonoBehaviour
    {
        public Image fadeImage;   // black fade
        public Image tintImage;   // flashback tint
        public Color flashbackTint = new Color(0.55f, 0.38f, 0.18f, 0.35f);

        void Awake()
        {
            if (fadeImage) fadeImage.color = new Color(0, 0, 0, 0);
            if (tintImage) tintImage.color = Color.clear;
        }

        public IEnumerator FadeOut(float seconds) { yield return Fade(fadeImage, new Color(0, 0, 0, 1), seconds); }
        public IEnumerator FadeIn(float seconds) { yield return Fade(fadeImage, new Color(0, 0, 0, 0), seconds); }
        public IEnumerator SetFlashback(bool on, float seconds) { yield return Fade(tintImage, on ? flashbackTint : new Color(flashbackTint.r, flashbackTint.g, flashbackTint.b, 0), seconds); }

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
