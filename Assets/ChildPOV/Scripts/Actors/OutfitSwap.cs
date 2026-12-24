using UnityEngine;

namespace ChildPOV
{
    /// <summary>
    /// Dresses Daddy differently in the present day, so it's clearly years later. The memory keeps his own red top.
    /// The story calls Present() and Memory() at the start of the present-day and memory beats.
    /// </summary>
    public class OutfitSwap : MonoBehaviour
    {
        [Tooltip("Name of the top's mesh inside the character model.")]
        public string topName = "MP_Male_A1_Tops";
        [Tooltip("The present-day top.")]
        public Material presentTop;

        Renderer _top; Material _memoryTop;

        Renderer Top()
        {
            if (_top) return _top;
            foreach (var r in GetComponentsInChildren<Renderer>(true)) if (r.name == topName) { _top = r; _memoryTop = r.sharedMaterial; break; }
            return _top;
        }

        public void Present() { var r = Top(); if (r && presentTop) r.sharedMaterial = presentTop; }
        public void Memory() { var r = Top(); if (r && _memoryTop) r.sharedMaterial = _memoryTop; }
    }
}
