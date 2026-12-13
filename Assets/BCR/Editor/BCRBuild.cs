#if UNITY_EDITOR
using System;using System.IO;using System.Linq;using UnityEditor;using UnityEditor.Build.Reporting;using UnityEngine;
namespace BCR.IPL.Editor{public static class BCRBuild{
public static void BuildAndroid(){BCRProjectSetup.Setup();Directory.CreateDirectory("Builds/Android");var opts=new BuildPlayerOptions{scenes=EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>x.path).ToArray(),locationPathName="Builds/Android/BCRsIPL.apk",target=BuildTarget.Android,options=BuildOptions.None};var report=BuildPipeline.BuildPlayer(opts);if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Android APK build failed: "+report.summary.result);}
public static void BuildIOS(){BCRProjectSetup.Setup();Directory.CreateDirectory("Builds/iOS");var opts=new BuildPlayerOptions{scenes=EditorBuildSettings.scenes.Where(x=>x.enabled).Select(x=>x.path).ToArray(),locationPathName="Builds/iOS",target=BuildTarget.iOS,options=BuildOptions.None};var report=BuildPipeline.BuildPlayer(opts);if(report.summary.result!=BuildResult.Succeeded)throw new Exception("iOS Xcode build failed: "+report.summary.result);}
}}
#endif