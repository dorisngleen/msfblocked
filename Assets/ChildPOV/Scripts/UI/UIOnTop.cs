using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace ChildPOV
{
    /// <summary>
    /// Makes head-locked UI (subtitles, prompts, fades, end cards) draw on top of everything,
    /// so it never disappears inside a wall or a character standing close to the player.
    /// Uses Resources/UIOnTop.mat (shader "ChildPOV/UI Always On Top": depth test off, drawn last).
    /// </summary>
    public static class UIOnTop
    {
        static Material _mat;

        public static Material Material
        {
            get
            {
                if (_mat == null)
                {
                    var asset = Resources.Load<Material>("UIOnTop");
                    if (asset && asset.shader && asset.shader.isSupported) _mat = new Material(asset) { name = "UI (always on top)" };
                    else
                    {
                        var sh = Shader.Find("ChildPOV/UI Always On Top");
                        _mat = sh ? new Material(sh) : new Material(Graphic.defaultGraphicMaterial);
                        _mat.name = "UI (always on top)";
                        _mat.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always);
                    }
                    _mat.renderQueue = 5000;   // after everything else in the scene, including the characters
                }
                return _mat;
            }
        }

        public static void Apply(Component root)
        {
            if (root == null) return;
            var canvas = root.GetComponentInParent<Canvas>(true);   // true: also while the object is still switched off (cards and bells are built switched off)
            if (canvas) canvas.sortingOrder = Mathf.Max(canvas.sortingOrder, 100);
            var scope = canvas ? canvas.transform : root.transform;
            foreach (var g in scope.GetComponentsInChildren<Graphic>(true)) g.material = Material;
        }
    }
}
