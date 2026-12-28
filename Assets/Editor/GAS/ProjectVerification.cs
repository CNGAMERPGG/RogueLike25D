using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace RogueLike25D.Editor
{
    public static class ProjectVerification
    {
        public static void Run()
        {
            try
            {
                SootAnimationBuilder.BuildClean();
                SootAlignmentVerification.Verify();
                GASAssetBuilder.BuildAssets();
                SwordAssetUpgrade.Apply();
                ProgressionAssetUpgrade.Apply();
                SurvivalAssetUpgrade.Apply();
                WarriorAssetUpgrade.Apply();
                EnemyAssetUpgrade.Apply();
                EnemyAnimationBuilder.Build();WardenArtBuilder.Build();SpiderBossArtBuilder.Build();
                PlayerWeaponBuilder.Build();
                WoodlandAssetBuilder.Build();
                HudAssetUpgrade.Apply();
                PlayerPoseAuditVerification.Verify();
                EditorSceneManager.OpenScene("Assets/Scenes/RogueLike25D.unity",OpenSceneMode.Single);
                GASAssetBuilder.BuildScene();
                WoodlandAssetBuilder.UpgradeScenes();
                AntialiasingAssetUpgrade.Apply();
                DryInkAssetUpgrade.Apply();
                AudioAssetUpgrade.Apply();
                AssetDatabase.SaveAssets();
                var clean = Resources.Load<SootAnimationLibrary>("Characters/Soot/Clean/SootLibrary");
                if (!clean || clean.directions.Length != 5) throw new Exception("Clean character library missing.");
                foreach (var direction in clean.directions)
                {
                    if (direction.parts.Length != 9 || direction.material.shader.name != "RogueLike25D/PaperCutout")
                        throw new Exception("Clean sprite material/parts invalid.");
                    if (ShaderUtil.ShaderHasError(direction.material.shader)) throw new Exception("Paper shader compile error.");
                }
                PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone,ScriptingImplementation.Mono2x);
                PlayerSettings.defaultScreenWidth=1440;PlayerSettings.defaultScreenHeight=900;
                PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
                PlayerSettings.runInBackground=true;
                Directory.CreateDirectory("Build/GASDemo");
                var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                    scenes=new[] {MoonwellPlay.Path, GASAssetBuilder.ScenePath},locationPathName="Build/GASDemo/SootGAS.exe",
                    target=BuildTarget.StandaloneWindows64,options=BuildOptions.Development});
                if (report.summary.result!=BuildResult.Succeeded) throw new Exception("Build failed: "+report.summary.result);
                Directory.CreateDirectory("Verification");
                File.WriteAllText("Verification/editor-result.json","{\"passed\":true,\"build\":\"Windows64 Mono\",\"cleanViews\":5,\"cleanParts\":45,\"buildErrors\":"+report.summary.totalErrors+"}");
                Debug.Log("[GAS VERIFICATION] EDITOR AND BUILD PASS");
                EditorApplication.Exit(0);
            }
            catch (Exception error) {Debug.LogException(error);EditorApplication.Exit(1);}
        }
    }
}
