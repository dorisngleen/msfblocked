using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace ChildPOV.EditorTools
{
    /// <summary>
    /// Menu: Child POV > Fix Pink Materials.
    /// Asset Store packs made for the Built-in renderer show up pink in a URP project because their
    /// materials use the "Standard" (or other legacy) shaders. This switches every such material in the
    /// chosen folders to the project's own default Lit shader, keeping its colour, texture, normal map and tiling.
    /// </summary>
    public static class PinkMaterialFixer
    {
        [MenuItem("Child POV/Fix Pink Materials (whole project)", priority = 20)]
        public static void FixAll() => Fix(new[] { "Assets" });

        [MenuItem("Assets/Child POV/Fix Pink Materials In This Folder", priority = 2000)]
        public static void FixSelected()
        {
            var folders = new List<string>();
            foreach (var o in Selection.GetFiltered<Object>(SelectionMode.Assets))
            {
                var p = AssetDatabase.GetAssetPath(o);
                if (AssetDatabase.IsValidFolder(p)) folders.Add(p);
            }
            if (folders.Count == 0) { Debug.LogWarning("[Child POV] Select a folder in the Project window first."); return; }
            Fix(folders.ToArray());
        }

        static void Fix(string[] folders)
        {
            var rp = GraphicsSettings.defaultRenderPipeline;
            if (rp == null || rp.defaultShader == null)
            {
                EditorUtility.DisplayDialog("Child POV", "This project uses the Built-in renderer, so materials should not be pink because of the pipeline. " +
                    "If they are, the shader is missing: re-import the asset pack.", "OK");
                return;
            }
            Shader lit = rp.defaultShader;
            int fixedCount = 0, checkedCount = 0;

            var guids = AssetDatabase.FindAssets("t:Material", folders);
            try
            {
                for (int i = 0; i < guids.Length; i++)
                {
                    var path = AssetDatabase.GUIDToAssetPath(guids[i]);
                    if (!path.StartsWith("Assets/")) continue; // never touch package materials
                    if (EditorUtility.DisplayCancelableProgressBar("Fixing pink materials", path, (float)i / guids.Length)) break;
                    var m = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (m == null) continue;
                    checkedCount++;
                    if (!NeedsFix(m)) continue;
                    Convert(m, lit);
                    EditorUtility.SetDirty(m);
                    fixedCount++;
                }
            }
            finally { EditorUtility.ClearProgressBar(); }

            AssetDatabase.SaveAssets();
            Debug.Log($"[Child POV] Checked {checkedCount} materials, converted {fixedCount} to '{lit.name}'.");
        }

        static bool NeedsFix(Material m)
        {
            var s = m.shader;
            if (s == null || s.name == "Hidden/InternalErrorShader") return true;
            if (!s.isSupported) return true;
            string n = s.name;
            // Built-in renderer shaders that render pink under URP/HDRP.
            return n == "Standard" || n == "Standard (Specular setup)" || n.StartsWith("Legacy Shaders/")
                   || n.StartsWith("Mobile/") || n == "Autodesk Interactive" || n.StartsWith("Nature/");
        }

        static void Convert(Material m, Shader lit)
        {
            // Read what we can before switching shaders.
            Color color = Get(m, "_Color", Color.white);
            Texture mainTex = GetTex(m, "_MainTex");
            Vector2 scale = m.HasProperty("_MainTex") ? m.GetTextureScale("_MainTex") : Vector2.one;
            Vector2 offset = m.HasProperty("_MainTex") ? m.GetTextureOffset("_MainTex") : Vector2.zero;
            Texture bump = GetTex(m, "_BumpMap");
            Texture emissionTex = GetTex(m, "_EmissionMap");
            Color emission = Get(m, "_EmissionColor", Color.black);
            float metallic = m.HasProperty("_Metallic") ? m.GetFloat("_Metallic") : 0f;
            float smooth = m.HasProperty("_Glossiness") ? m.GetFloat("_Glossiness") : 0.3f;
            bool cutout = m.IsKeywordEnabled("_ALPHATEST_ON");
            bool transparent = m.renderQueue >= 3000 || m.IsKeywordEnabled("_ALPHABLEND_ON");

            m.shader = lit;

            Set(m, "_BaseColor", color);
            SetTex(m, "_BaseMap", mainTex, scale, offset);
            if (bump) { SetTex(m, "_BumpMap", bump, scale, offset); m.EnableKeyword("_NORMALMAP"); }
            if (emissionTex || emission.maxColorComponent > 0.01f)
            {
                SetTex(m, "_EmissionMap", emissionTex, scale, offset);
                Set(m, "_EmissionColor", emission);
                m.EnableKeyword("_EMISSION");
            }
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);

            if (cutout && m.HasProperty("_AlphaClip"))
            {
                m.SetFloat("_AlphaClip", 1); m.EnableKeyword("_ALPHATEST_ON");
            }
            if (transparent && m.HasProperty("_Surface"))
            {
                m.SetFloat("_Surface", 1); // Transparent
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
            }
        }

        static Color Get(Material m, string p, Color fallback) => m.HasProperty(p) ? m.GetColor(p) : fallback;
        static Texture GetTex(Material m, string p) => m.HasProperty(p) ? m.GetTexture(p) : null;
        static void Set(Material m, string p, Color c) { if (m.HasProperty(p)) m.SetColor(p, c); }
        static void SetTex(Material m, string p, Texture t, Vector2 scale, Vector2 offset)
        {
            if (!m.HasProperty(p) || t == null) return;
            m.SetTexture(p, t); m.SetTextureScale(p, scale); m.SetTextureOffset(p, offset);
        }
    }
}
