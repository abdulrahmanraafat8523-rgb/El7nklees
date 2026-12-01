using System.IO;
using ArSL.Core;
using ArSL.Data;
using UnityEditor;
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
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[ArSL] Setup complete! Open MainScene.unity and press Play.");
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
    }
}
