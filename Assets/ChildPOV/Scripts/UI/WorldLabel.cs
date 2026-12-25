using UnityEngine;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// Handwritten words drawn on a flat surface in the room, like marker on cardboard (the "Old shoes" label on the shoebox).
    /// Put it on the label object: the words lie on its top face (or its front face with On Front ticked) and fill its width.
    /// </summary>
    public class WorldLabel : MonoBehaviour
    {
        [TextArea(1, 3)] public string text = "Old shoes";
        public Color color = new Color(0.16f, 0.14f, 0.13f);
        [Tooltip("Size of the words compared with the label (1 = as wide as it allows).")]
        [Range(0.3f, 1.2f)] public float fill = 0.9f;
        [Tooltip("Off: the words lie on the top face. On: they're on the front face (the side facing -Z).")]
        public bool onFront = false;
        [Tooltip("Turns the words on the top face so they read the right way up from where the player stands (180 = from the label's -Z side).")]
        public float spin = 180f;

        void Start()
        {
            // the label is a scaled cube: undo its scale so the words aren't stretched
            Vector3 s = transform.lossyScale;
            var holder = new GameObject("Label Words");
            holder.transform.SetParent(transform, false);
            float w = Mathf.Abs(s.x), h = Mathf.Abs(onFront ? s.y : s.z);
            if (onFront)
            {
                holder.transform.localPosition = new Vector3(0, 0, -0.5f - 0.002f / Mathf.Max(1e-4f, Mathf.Abs(s.z)));
                holder.transform.localRotation = Quaternion.identity;
            }
            else
            {
                holder.transform.localPosition = new Vector3(0, 0.5f + 0.002f / Mathf.Max(1e-4f, Mathf.Abs(s.y)), 0);
                holder.transform.localRotation = Quaternion.Euler(90, spin, 0);
            }
            // world size of one canvas unit: 1 mm
            holder.transform.localScale = new Vector3(0.001f / Mathf.Max(1e-4f, Mathf.Abs(s.x)), 0.001f / Mathf.Max(1e-4f, Mathf.Abs(onFront ? s.y : s.z)), 1f);
            var canvas = holder.AddComponent<Canvas>(); canvas.renderMode = RenderMode.WorldSpace;
            var rt = (RectTransform)holder.transform; rt.sizeDelta = new Vector2(w * 1000f, h * 1000f);
            var go = new GameObject("Text"); go.transform.SetParent(holder.transform, false);
            var t = go.AddComponent<Text>();
            t.font = UIKit.Hand; t.text = text; t.color = color; t.alignment = TextAnchor.MiddleCenter;
            t.resizeTextForBestFit = true; t.resizeTextMinSize = 4; t.resizeTextMaxSize = 300; t.fontSize = 300;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
            var trt = t.rectTransform; trt.sizeDelta = new Vector2(w * 1000f * fill, h * 1000f * fill); trt.anchoredPosition = Vector2.zero;
        }
    }
}
