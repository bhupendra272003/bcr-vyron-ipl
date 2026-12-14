#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace IPLLegends.EditorTools
{
    /// <summary>Creates a reproducible ARM64 Android APK from the enabled project scenes.</summary>
    public static class AndroidBuildPipeline
    {
        private const string OutputPath = "Build/Android/IPLLegends.apk";

        [MenuItem("IPLLegends/Build/Android ARM64 APK")]
        public static void BuildAndroidApk()
        {
            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
                throw new InvalidOperationException("No enabled scenes are registered in Build Settings.");

            foreach (string scene in scenes)
            {
                if (!File.Exists(scene))
                    throw new FileNotFoundException("A registered build scene is missing: " + scene, scene);
            }

            // Recreate the match graybox without dialogs, then stop the APK build if
            // any required gameplay component or serialized scene reference is missing.
            M33MatchSceneBuilder.BuildMatchSceneForBuild();
            if (!M67MatchSceneValidator.ValidateRegisteredSceneForBuild())
                throw new BuildFailedException("Match scene validation failed. Fix the Unity scene errors before producing an APK.");

            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            {
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                    throw new InvalidOperationException("Unity could not switch to the Android build target. Install Android Build Support, SDK, NDK and OpenJDK.");

                // A target switch can reload the Unity editor domain. Stop here and let
                // the user rerun the menu; CI already selects Android before this method.
                Debug.Log("Android build target selected. Run the ARM64 APK build command again after Unity finishes reloading.");
                return;
            }

            AndroidBrandingBuildPreprocessor.ApplyAndroidBranding();
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorUserBuildSettings.buildAppBundle = false;
            Debug.Log("Android identity: " + PlayerSettings.productName + " | " + PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) + " | entry=" + PlayerSettings.Android.applicationEntry);

            string absoluteOutput = Path.GetFullPath(OutputPath);
            Directory.CreateDirectory(Path.GetDirectoryName(absoluteOutput));

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = absoluteOutput,
                target = BuildTarget.Android,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException("Android APK build failed: " + report.summary.result +
                    " — " + report.summary.totalErrors + " errors. See the Unity build log.");

            Debug.Log("IPLLegends Android ARM64 APK created: " + absoluteOutput +
                " (" + report.summary.totalSize + " bytes)");
        }
    }

    
    /// <summary>
    /// Applies Android identity for every Unity build entry point, including GameCI's
    /// UnityBuilderAction. This callback is invoked by BuildPipeline.BuildPlayer;
    /// it does not depend on the custom menu command above being called.
    /// </summary>
    public sealed class AndroidBrandingBuildPreprocessor : IPreprocessBuildWithReport
    {
        private const string AppIconPath = "Assets/Branding/app_logo.png";

        public int callbackOrder => -1000;

        public void OnPreprocessBuild(BuildReport report)
        {
            if (report.summary.platform != BuildTarget.Android)
                return;

            ApplyAndroidBranding();
        }

        public static void ApplyAndroidBranding()
        {
            PlayerSettings.companyName = "BCR GROUP";
            PlayerSettings.productName = "BCR's IPL";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.bcrgroup.ipllegends");
            PlayerSettings.bundleVersion = "1.0";
            PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;

            AssetDatabase.ImportAsset(AppIconPath, ImportAssetOptions.ForceUpdate);
            Texture2D appIcon = AssetDatabase.LoadAssetAtPath<Texture2D>(AppIconPath);
            if (appIcon == null)
                throw new BuildFailedException("Android app icon is missing or failed to import: " + AppIconPath);

            PlayerSettings.SetIcons(NamedBuildTarget.Android, new[] { appIcon }, IconKind.Application);
            Debug.Log("Applied Android branding: " + PlayerSettings.productName +
                " | " + PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) +
                " | launcher icon=" + AppIconPath);
        }
    }
}
#endif
