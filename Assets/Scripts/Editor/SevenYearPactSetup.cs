#if UNITY_EDITOR
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using SevenYearPact.Core;
using SevenYearPact.UI;

namespace SevenYearPact.EditorTools
{
    public static class SevenYearPactSetup
    {
        private const string MainScenePath = "Assets/SevenYearPact_Main.unity";

        [MenuItem("SevenYearPact/1. 一键搭建主场景与 UI")]
        public static void SetupMainScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            const string psPath = "Assets/UI/SevenYearPactPanelSettings.asset";
            var panelSettings = AssetDatabase.LoadAssetAtPath<PanelSettings>(psPath);
            if (panelSettings == null)
            {
                panelSettings = ScriptableObject.CreateInstance<PanelSettings>();
                panelSettings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panelSettings.referenceResolution = new Vector2Int(430, 932);
                panelSettings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
                panelSettings.match = 0.5f;
                AssetDatabase.CreateAsset(panelSettings, psPath);
                AssetDatabase.SaveAssets();
            }

            var uxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>("Assets/UI/SevenYearPact.uxml");
            if (uxml == null)
            {
                Debug.Log("缺少 UXML", "未找到 Assets/UI/SevenYearPact.uxml，请确认已将 Assets 文件夹完整导入。", "好");
                return;
            }

            var rootGo = new GameObject("SevenYearPactRoot");
            var uiDoc = rootGo.AddComponent<UIDocument>();
            uiDoc.panelSettings = panelSettings;
            uiDoc.visualTreeAsset = uxml;
            rootGo.AddComponent<LiquidGlassTheme>();
            rootGo.AddComponent<GameUIController>();
            rootGo.AddComponent<PerformanceBootstrap>();

            if (Camera.main != null)
            {
                Camera.main.clearFlags = CameraClearFlags.SolidColor;
                Camera.main.backgroundColor = new Color(0.043f, 0.063f, 0.141f, 1f);
            }

            EditorSceneManager.SaveScene(scene, MainScenePath);
            EnsureSceneInBuildSettings(MainScenePath);
            Debug.Log("搭建完成 ✨", "已创建主场景并自动加入 Build Settings（Scenes In Build）！现在可直接 Play 或执行安卓打包。", "太棒了");
        }

        [MenuItem("SevenYearPact/2. 配置安卓 120Hz 竖屏打包参数")]
        public static void ConfigureAndroid120Hz()
        {
            PlayerSettings.companyName = "KuriSu Studio";
            PlayerSettings.productName = "七年星契";
            PlayerSettings.bundleVersion = "3.6.1";
            PlayerSettings.Android.bundleVersionCode = 361;

#if UNITY_6000_0_OR_NEWER
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.kurisu.sevenyearpact");
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
#else
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.kurisu.sevenyearpact");
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
#endif
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.allowedAutorotateToPortrait = true;
            PlayerSettings.allowedAutorotateToLandscapeLeft = false;
            PlayerSettings.allowedAutorotateToLandscapeRight = false;

            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.optimizedFramePacing = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            QualitySettings.vSyncCount = 0;

            EnsureSceneInBuildSettings(MainScenePath);
            AssetDatabase.SaveAssets();

            Debug.Log("安卓高刷配置完成 🚀",
                "已配置：\n• 包名 com.kurisu.sevenyearpact\n• ARM64 + IL2CPP + API 24+\n• Swappy Optimized Frame Pacing + VSync=0\n• 全面屏安全区渲染（SafeArea 自适应）", "好");
        }

        [MenuItem("SevenYearPact/3. 安卓打包前自检报告")]
        public static void RunAndroidPreflightCheck()
        {
            var sb = new StringBuilder();
            bool hasError = false;

            bool androidSupported = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android);
            sb.AppendLine(androidSupported ? "✅ Android Build Support 模块已安装" : "❌ 未安装 Android Build Support（请在 Unity Hub 添加 Android 模块 + SDK/NDK/OpenJDK）");
            if (!androidSupported) hasError = true;

            bool sceneExists = File.Exists(MainScenePath);
            sb.AppendLine(sceneExists ? $"✅ 主场景存在：{MainScenePath}" : "❌ 缺少主场景，请先执行菜单 1");
            if (!sceneExists) hasError = true;

            bool inBuild = IsSceneInBuildSettings(MainScenePath);
            sb.AppendLine(inBuild ? "✅ 主场景已注册到 Scenes In Build" : "⚠️ 主场景尚未注册到 Scenes In Build（执行菜单 1 或 2 会自动修复）");

            bool hasLinkXml = File.Exists("Assets/link.xml");
            sb.AppendLine(hasLinkXml ? "✅ Assets/link.xml 已就绪（防 IL2CPP 存档裁剪）" : "⚠️ 缺少 Assets/link.xml");

            string appId = PlayerSettings.GetApplicationIdentifier(BuildTargetGroup.Android);
            bool validId = !string.IsNullOrEmpty(appId) && !appId.Contains("DefaultCompany");
            sb.AppendLine(validId ? $"✅ Android 包名：{appId}" : $"⚠️ 包名未配置（当前：{appId}），请先执行菜单 2");

            bool isArm64 = (PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) != 0;
            sb.AppendLine(isArm64 ? "✅ 目标架构包含 ARM64" : "⚠️ 未勾选 ARM64");

            sb.AppendLine($"ℹ️ 当前活动平台：{EditorUserBuildSettings.activeBuildTarget}");
            sb.AppendLine("ℹ️ 提示：若使用 LiquidGlassUI 折射材质，请确认 URP Asset 已勾选 Opaque Texture。");

            Debug.Log("[SevenYearPact Android 自检]\n" + sb);
            Debug.Log(hasError ? "安卓打包自检发现阻塞项 ⚠️" : "安卓打包自检通过 ✅", sb.ToString(), "知道了");
        }

        [MenuItem("SevenYearPact/4. 一键构建 Android APK (ARM64/IL2CPP)")]
        public static void BuildAndroidApk()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.Log("缺少 Android 模块", "当前 Unity 编辑器未安装 Android Build Support，请先在 Unity Hub 勾选安装 Android Build Support（含 OpenJDK、SDK & NDK Tools）。", "好");
                return;
            }

            if (!File.Exists(MainScenePath))
            {
                SetupMainScene();
            }
            ConfigureAndroid120Hz();

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                bool switched = EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
                if (!switched)
                {
                    Debug.Log("切换平台失败", "未能切换到 Android 平台，请检查 Console 日志。", "好");
                    return;
                }
            }

            string buildDir = "Builds/Android";
            Directory.CreateDirectory(buildDir);
            string apkPath = Path.Combine(buildDir, "SevenYearPact_v3.6.1_ARM64.apk");

            var options = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                double mb = summary.totalSize / (1024.0 * 1024.0);
                string msg = $"APK 构建成功！\n路径：{apkPath}\n体积：{mb:F2} MB\n耗时：{summary.totalTime.TotalSeconds:F1} 秒";
                Debug.Log("[SevenYearPact] " + msg);
                Debug.Log("安卓 APK 打包成功 🎉", msg, "打开目录");
                EditorUtility.RevealInFinder(apkPath);
            }
            else
            {
                string msg = $"APK 构建未成功（结果：{summary.result}，错误数：{summary.totalErrors}）。请查看 Console 日志定位具体原因。";
                Debug.LogError("[SevenYearPact] " + msg);
                Debug.Log("安卓 APK 打包失败 ❌", msg, "去查看 Console");
            }
        }

        private static void EnsureSceneInBuildSettings(string path)
        {
            if (IsSceneInBuildSettings(path)) return;
            var list = new System.Collections.Generic.List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            list.Insert(0, new EditorBuildSettingsScene(path, true));
            EditorBuildSettings.scenes = list.ToArray();
        }

        private static bool IsSceneInBuildSettings(string path)
        {
            foreach (var s in EditorBuildSettings.scenes)
                if (s.path == path && s.enabled) return true;
            return false;
        }
    }
}
#endif
