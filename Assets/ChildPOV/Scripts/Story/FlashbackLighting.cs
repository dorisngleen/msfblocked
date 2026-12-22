using System.Collections.Generic;
using UnityEngine;

namespace ChildPOV
{
    /// <summary>
    /// Dims the home's lights during the memory (flashback) beats and brings them back in the present.
    /// Put it on the group that holds the lights. It listens to the Story Manager's On Flashback by itself.
    /// </summary>
    public class FlashbackLighting : MonoBehaviour
    {
        public StoryManager story;
        [Tooltip("Light brightness during the memory. 1 = unchanged, 0.5 = half.")]
        [Range(0f, 1f)] public float flashbackBrightness = 0.5f;
        [Tooltip("Also dim the general (ambient) light in the memory.")]
        public bool dimAmbient = true;
        [Tooltip("Lights to dim. Leave empty to use every light under this object.")]
        public List<Light> lights = new List<Light>();

        readonly Dictionary<Light, float> _normal = new Dictionary<Light, float>();
        Color _sky, _equator, _ground, _ambient;
        bool _dimmed;

        void Awake()
        {
            if (lights.Count == 0) lights.AddRange(GetComponentsInChildren<Light>(true));
            foreach (var l in lights) if (l) _normal[l] = l.intensity;
            _sky = RenderSettings.ambientSkyColor; _equator = RenderSettings.ambientEquatorColor;
            _ground = RenderSettings.ambientGroundColor; _ambient = RenderSettings.ambientLight;
            if (story) story.onFlashback.AddListener(SetFlashback);
        }

        void OnDestroy()
        {
            if (story) story.onFlashback.RemoveListener(SetFlashback);
            if (_dimmed) SetFlashback(false);
        }

        public void SetFlashback(bool on)
        {
            _dimmed = on;
            float k = on ? flashbackBrightness : 1f;
            foreach (var kv in _normal) if (kv.Key) kv.Key.intensity = kv.Value * k;
            if (!dimAmbient) return;
            float a = on ? Mathf.Lerp(flashbackBrightness, 1f, 0.3f) : 1f;
            RenderSettings.ambientSkyColor = _sky * a; RenderSettings.ambientEquatorColor = _equator * a;
            RenderSettings.ambientGroundColor = _ground * a; RenderSettings.ambientLight = _ambient * a;
        }
    }
}
