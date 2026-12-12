using UnityEngine;

namespace SevenYearPact.Core
{
    /// <summary>
    /// Configures native 60/90/120Hz high-refresh rendering on Android/iOS/Desktop.
    /// Zero WebView throttling — directly drives Unity's native frame pacing.
    /// </summary>
    public class PerformanceBootstrap : MonoBehaviour
    {
        public static PerformanceBootstrap Instance { get; private set; }
        public float MeasuredFps { get; private set; } = 60f;

        private int _frames;
        private float _elapsed;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            var settings = SaveManager.LoadSettings();
            ApplyFrameRate(settings.fpsTarget);
        }

        public void ApplyFrameRate(int targetFps)
        {
            QualitySettings.vSyncCount = 0; // Required on mobile for Application.targetFrameRate
            int clamped = Mathf.Clamp(targetFps, 30, 120);
            Application.targetFrameRate = clamped;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
        }

        private void Update()
        {
            _frames++;
            _elapsed += Time.unscaledDeltaTime;
            if (_elapsed >= 0.5f)
            {
                MeasuredFps = _frames / _elapsed;
                _frames = 0;
                _elapsed = 0f;
            }
        }
    }
}
