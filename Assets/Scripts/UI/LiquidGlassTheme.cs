using UnityEngine;
using UnityEngine.UIElements;
using SevenYearPact.Core;

namespace SevenYearPact.UI
{
    /// <summary>
    /// Synchronizes Glass-Morphism presets (clear/regular/tinted/prism),
    /// 3-tier performance mode (full/balanced/smooth), Dark/Light themes,
    /// and updates the native URP LiquidGlassUI shader's pointer light angle.
    /// </summary>
    public class LiquidGlassTheme : MonoBehaviour
    {
        [Tooltip("Optional material using SevenYearPact/LiquidGlassUI shader for URP background/panels")]
        public Material liquidGlassMaterial;

        private static readonly int LightAngleId = Shader.PropertyToID("_LightAngle");
        private static readonly int ChromaticId = Shader.PropertyToID("_Chromatic");
        private static readonly int RefractionId = Shader.PropertyToID("_Refraction");

        public void ApplyToRoot(VisualElement root, AppSettingsData settings)
        {
            if (root == null || settings == null) return;

            root.EnableInClassList("theme-dark", settings.darkTheme);
            root.EnableInClassList("theme-light", !settings.darkTheme);

            root.EnableInClassList("glass-full", settings.glassQuality == "full");
            root.EnableInClassList("glass-balanced", settings.glassQuality == "balanced");
            root.EnableInClassList("glass-smooth", settings.glassQuality == "smooth");

            root.EnableInClassList("preset-clear", settings.lgPreset == "clear");
            root.EnableInClassList("preset-regular", settings.lgPreset == "regular");
            root.EnableInClassList("preset-tinted", settings.lgPreset == "tinted");
            root.EnableInClassList("preset-prism", settings.lgPreset == "prism");

            if (liquidGlassMaterial != null)
            {
                bool allowRefract = settings.glassQuality != "smooth";
                liquidGlassMaterial.SetFloat(RefractionId, allowRefract ? (settings.lgPreset == "clear" ? 0.032f : 0.022f) : 0f);
                liquidGlassMaterial.SetFloat(ChromaticId, allowRefract && settings.lgPreset == "prism" ? 0.012f : 0.002f);
            }
        }

        private void Update()
        {
            if (liquidGlassMaterial == null) return;
            Vector2 p = Input.mousePosition;
            Vector2 center = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            float angle = Mathf.Atan2(p.y - center.y, p.x - center.x);
            liquidGlassMaterial.SetFloat(LightAngleId, angle);
        }
    }
}
