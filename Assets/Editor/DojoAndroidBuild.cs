#if UNITY_EDITOR && UNITY_ANDROID
using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace Moonwell.Dojo3D.Editor
{
    public static class DojoAndroidBuild
    {
        public static void Run()
        {
            var root=Directory.GetParent(Application.dataPath).FullName;
            if (!File.Exists(Path.Combine(root, "DojoAndroid.stage")) ||
                EditorUserBuildSettings.activeBuildTarget!=BuildTarget.Android)
                throw new InvalidOperationException("Use tools/Dojo3D/Build-DojoAndroid.ps1 in an isolated Android stage.");
            const string scene="Assets/Scenes/MoonwellDojo3D.unity";
            var scenes=Directory.GetFiles(Application.dataPath,"*.unity",SearchOption.AllDirectories);
            if (scenes.Length!=1 || !File.Exists(scene) || File.Exists("Assets/Resources/Dojo3D/FossilRim.png") ||
                File.Exists("Assets/Resources/Dojo3D/FossilPaint.shader"))
                throw new InvalidOperationException("Unexpected map content in the Moonwell build.");
            var android=NamedBuildTarget.Android;
            PlayerSettings.productName="月泉台演武场";
            PlayerSettings.SetApplicationIdentifier(android,"com.cngamerpgg.moonwell.dojo");
            PlayerSettings.bundleVersion="1.2.0";
            PlayerSettings.Android.bundleVersionCode=3;
            PlayerSettings.Android.minSdkVersion=(AndroidSdkVersions)26;
            PlayerSettings.Android.targetSdkVersion=(AndroidSdkVersions)36;
            PlayerSettings.defaultInterfaceOrientation=UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait=false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown=false;
            PlayerSettings.allowedAutorotateToLandscapeLeft=true;
            PlayerSettings.allowedAutorotateToLandscapeRight=true;
            PlayerSettings.SetScriptingBackend(android,ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures=AndroidArchitecture.ARM64;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android,false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android,new[]{GraphicsDeviceType.OpenGLES3});
            PlayerSettings.Android.useCustomKeystore=false;
            EditorUserBuildSettings.buildAppBundle=false;
            EditorUserBuildSettings.exportAsGoogleAndroidProject=false;
            var output=Path.Combine(root,"Build","Moonwell-Dojo3D-Android-v3.apk");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{scene},locationPathName=output,target=BuildTarget.Android,options=BuildOptions.None
            });
            if (report.summary.result!=BuildResult.Succeeded || !File.Exists(output))
                throw new BuildFailedException("Android build failed: "+report.summary.result);
            Debug.Log("[DojoAndroid] APK "+output+" bytes="+report.summary.totalSize);
        }
    }
}
#endif
