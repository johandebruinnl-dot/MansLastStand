using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MLS.EditorTools
{
    /// <summary>Configures the project and builds the game, from the menu or from the command line.</summary>
    public static class ProjectSetup
    {
        const string Scene = "Assets/Game/Scenes/Main.unity";

        [MenuItem("Man's Last Stand/Set up project")]
        public static void Run()
        {
            Directory.CreateDirectory("Assets/Game/Scenes");
            if (!File.Exists(Scene)) { var s = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); new GameObject("Game").AddComponent<Bootstrap>(); EditorSceneManager.SaveScene(s, Scene); AssetDatabase.Refresh(); }
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(Scene, true) };
            PlayerSettings.companyName = "ManMade"; PlayerSettings.productName = MLS.Sim.GameInfo.Title.Replace("'", ""); PlayerSettings.bundleVersion = MLS.Sim.GameInfo.Version;
            PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080; PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true; PlayerSettings.visibleInBackground = true; PlayerSettings.SplashScreen.show = false; PlayerSettings.gcIncremental = true;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "game.manslaststand"); PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            // The post-processing volume is made in code, so URP must not strip bloom and colour grading from the build.
            if (GraphicsSettings.TryGetRenderPipelineSettings<URPShaderStrippingSetting>(out var strip) && strip.stripUnusedPostProcessingVariants) { strip.stripUnusedPostProcessingVariants = false; EditorUtility.SetDirty(GraphicsSettings.GetSettingsForRenderPipeline<UniversalRenderPipeline>()); }
            var gs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset")[0]); var ins = gs.FindProperty("m_InstancingStripping"); if (ins != null && ins.intValue != 2) { ins.intValue = 2; gs.ApplyModifiedProperties(); } // trees and rocks are drawn instanced with materials made in code
            var rp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Settings/PC_RPAsset.asset");
            if (rp != null)
            {
                rp.shadowDistance = 420; rp.supportsHDR = true; rp.msaaSampleCount = 4; rp.supportsCameraDepthTexture = true; rp.supportsCameraOpaqueTexture = true; var so = new SerializedObject(rp);
                so.FindProperty("m_MainLightShadowmapResolution").intValue = 4096; so.FindProperty("m_HDRColorBufferPrecision").intValue = 1; so.FindProperty("m_SoftShadowQuality").intValue = 3; so.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 8; so.ApplyModifiedProperties(); EditorUtility.SetDirty(rp); GraphicsSettings.defaultRenderPipeline = rp;
            }
            AssetDatabase.SaveAssets(); Debug.Log("[Setup] done");
        }

        [MenuItem("Man's Last Stand/Build for Windows")]
        public static void BuildWindows()
        {
            Run(); string path = "Builds/Windows/MansLastStand.exe"; var a = Environment.GetCommandLineArgs(); for (int i = 0; i < a.Length - 1; i++) if (a[i] == "-buildPath") path = a[i + 1];
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { Scene }, locationPathName = path, target = BuildTarget.StandaloneWindows64, targetGroup = BuildTargetGroup.Standalone, options = BuildOptions.None });
            Debug.Log($"[Build] {r.summary.result} {r.summary.outputPath} {r.summary.totalSize / 1048576} MB, errors {r.summary.totalErrors}, {r.summary.totalTime}"); if (Application.isBatchMode) EditorApplication.Exit(r.summary.result == BuildResult.Succeeded ? 0 : 1);
        }
    }
}
