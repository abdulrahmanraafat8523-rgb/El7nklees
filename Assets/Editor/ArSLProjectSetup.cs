using System.IO;
using ArSL.Core;
using ArSL.Data;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ArSL.Editor
{
    /// <summary>
    /// Unity Editor utility to generate the ScriptableObject database asset and MainScene.unity.
    /// </summary>
    public static class ArSLProjectSetup
    {
        private const string JsonPath = "Assets/Resources/Data/arsl_database.json";
        private const string SoAssetPath = "Assets/Resources/Data/SignDatabase.asset";
        private const string MainScenePath = "Assets/Scenes/MainScene.unity";

        [MenuItem("ArSL/Setup Project (Database + MainScene)")]
        public static void SetupProject()
        {
            CreateOrUpdateDatabaseAsset();
            CreateOrUpdateMainScene();
            ConfigureAndroidPlayerSettings();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArSL] Setup complete! Open MainScene.unity and press Play.");
        }

        private static void ConfigureAndroidPlayerSettings()
        {
            PlayerSettings.companyName = "SLLS Team";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.sllsteam.egyptiansignlanguage");
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel24;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevelAuto;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64 | AndroidArchitecture.ARMv7;

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;

            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Branding/slls_logo.png");
            if (iconTex != null)
            {
                int[] androidSizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Android, IconKind.Application);
                if (androidSizes != null && androidSizes.Length > 0)
                {
                    Texture2D[] icons = new Texture2D[androidSizes.Length];
                    for (int i = 0; i < icons.Length; i++) icons[i] = iconTex;
                    PlayerSettings.SetIcons(NamedBuildTarget.Android, icons, IconKind.Application);
                }
            }
        }

        [MenuItem("ArSL/Generate SignDatabase ScriptableObject Only")]
        public static void CreateOrUpdateDatabaseAsset()
        {
            if (!File.Exists(JsonPath))
            {
                Debug.LogError($"[ArSL] Missing source JSON at {JsonPath}");
                return;
            }

            string json = File.ReadAllText(JsonPath);
            SignDatabaseData data = JsonUtility.FromJson<SignDatabaseData>(json);
            if (data == null)
            {
                Debug.LogError("[ArSL] Failed to parse arsl_database.json");
                return;
            }

            SignDatabaseSO asset = AssetDatabase.LoadAssetAtPath<SignDatabaseSO>(SoAssetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<SignDatabaseSO>();
                AssetDatabase.CreateAsset(asset, SoAssetPath);
            }

            asset.LoadFromData(data);
            EditorUtility.SetDirty(asset);
            Debug.Log($"[ArSL] Synced SignDatabase.asset ({data.letters.Count} letters, {data.numbers.Count} numbers, {data.days.Count} days, {data.family.Count} family, {data.words.Count} words, {data.videoLessons.Count} video lessons).");
        }

        [MenuItem("ArSL/Create MainScene")]
        public static void CreateOrUpdateMainScene()
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

            ArSLAppController.EnsureEventSystem();

            GameObject appRoot = new GameObject("ArSL_App");
            appRoot.AddComponent<ArSLAppController>();

            Directory.CreateDirectory("Assets/Scenes");
            EditorSceneManager.SaveScene(scene, MainScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };

            Debug.Log($"[ArSL] Created {MainScenePath} and added to Build Settings.");
        }

        [MenuItem("ArSL/Build Windows Standalone (Desktop\\SLLS)")]
        public static void BuildWindowsStandalone()
        {
            SetupProject();

            PlayerSettings.productName = "Sign Language Learning System (SLLS)";
            PlayerSettings.companyName = "SLLS Team";
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            Texture2D iconTex = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/Branding/slls_logo.png");
            if (iconTex != null)
            {
                int[] sizes = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Application);
                if (sizes != null && sizes.Length > 0)
                {
                    Texture2D[] icons = new Texture2D[sizes.Length];
                    for (int i = 0; i < icons.Length; i++) icons[i] = iconTex;
                    PlayerSettings.SetIcons(NamedBuildTarget.Standalone, icons, IconKind.Application);
                }
            }

            string outDir = @"C:\Users\abdul\Desktop\SLLS";
            Directory.CreateDirectory(outDir);
            string exePath = Path.Combine(outDir, "SLLS.exe");

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[ArSL] Windows build failed: {summary.result} ({summary.totalErrors} errors)");
                EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"[ArSL] Windows build succeeded: {exePath} ({summary.totalSize / (1024f * 1024f):0.00} MB)");
        }

        [MenuItem("ArSL/Build Android APK (Desktop\\SLLS.apk)")]
        public static void BuildAndroidAPK()
        {
            SetupProject();

            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogError("[ArSL] Android Build Support is not installed. In Unity Hub -> Installs -> Add modules -> install Android Build Support (OpenJDK + Android SDK & NDK Tools).");
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
                return;
            }

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

            EditorUserBuildSettings.buildAppBundle = false;
            PlayerSettings.productName = "SLLS";
            ConfigureAndroidPlayerSettings();

            string desktopDir = System.Environment.GetFolderPath(System.Environment.SpecialFolder.DesktopDirectory);
            if (string.IsNullOrEmpty(desktopDir))
                desktopDir = @"C:\Users\abdul\OneDrive\Desktop";
            Directory.CreateDirectory(desktopDir);
            string apkPath = Path.Combine(desktopDir, "SLLS.apk");

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;
            if (summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[ArSL] Android APK build failed: {summary.result} ({summary.totalErrors} errors)");
                if (Application.isBatchMode)
                    EditorApplication.Exit(1);
                return;
            }

            Debug.Log($"[ArSL] Android APK build succeeded: {apkPath} ({summary.totalSize / (1024f * 1024f):0.00} MB)");
        }
    }
}
