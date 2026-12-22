using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// Makes head-locked UI (subtitles, prompts, fades, end cards) draw on top of everything,
    /// so it never disappears inside a wall or a character standing close to the player.
    /// </summary>
    public static class UIOnTop
    {
        static Material _mat;

        public static void Apply(Component root)
        {
            if (root == null) return;
            if (_mat == null)
            {
                _mat = new Material(Graphic.defaultGraphicMaterial) { name = "UI (always on top)" };
                _mat.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
                _mat.renderQueue = 4000;   // after everything else in the scene, including the characters
            }
            var canvas = root.GetComponentInParent<Canvas>();
            var scope = canvas ? canvas.transform : root.transform;
            foreach (var g in scope.GetComponentsInChildren<Graphic>(true)) g.material = _mat;
        }
    }
}
