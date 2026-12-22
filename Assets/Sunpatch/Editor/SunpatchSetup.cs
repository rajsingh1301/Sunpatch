using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Sunpatch.EditorTools
{
    /// <summary>
    /// One-click project setup for a PICO Android build. The PICO loader itself is
    /// ticked by hand in Project Settings > XR Plug-in Management (see README).
    /// </summary>
    public static class SunpatchSetup
    {
        const string ScenePath = "Assets/Scenes/Sunpatch.unity";

        [MenuItem("Sunpatch/1. Configure Android player settings for PICO")]
        public static void ConfigurePlayer()
        {
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
            PlayerSettings.companyName = "Sunpatch";
            PlayerSettings.productName = "Sunpatch";
            PlayerSettings.SetApplicationIdentifier(BuildTargetGroup.Android, "com.sunpatch.app");
            PlayerSettings.SetScriptingBackend(BuildTargetGroup.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            Debug.Log("Sunpatch: Android player settings applied. Next: tick PICO under XR Plug-in Management > Android.");
        }

        [MenuItem("Sunpatch/2. Create the Sunpatch scene")]
        public static void CreateScene()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Scenes")) AssetDatabase.CreateFolder("Assets", "Scenes");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var light = new GameObject("Light").AddComponent<Light>();
            light.type = LightType.Directional;
            light.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
            new GameObject("Sunpatch").AddComponent<SunpatchApp>();
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            Debug.Log("Sunpatch: scene saved to " + ScenePath + " and added to Build Settings.");
        }
    }
}
