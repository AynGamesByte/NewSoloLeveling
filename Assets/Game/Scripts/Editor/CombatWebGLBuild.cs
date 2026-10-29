using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SoloLeveling.Combat.Editor
{
    [InitializeOnLoad]
    public static class CombatWebGLBuild
    {
        const string Pending = "CombatPrototype.BuildWebGL";
        public const string Output = "Build/WebGL";
        static CombatWebGLBuild() { EditorApplication.delayCall += ResumePending; }

        [MenuItem("Tools/Combat/Build WebGL Smoke Player")]
        public static void Build()
        {
            if (EditorApplication.isPlaying) throw new InvalidOperationException("Exit Play Mode before building.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL)) throw new InvalidOperationException("WebGL Build Support is not installed.");
            SessionState.SetBool(Pending, true);
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL)
            {
                File.WriteAllText("Library/CombatPrototype.webgl.txt", "Switching active build target to WebGL...");
                if (!EditorUserBuildSettings.SwitchActiveBuildTarget(NamedBuildTarget.WebGL, BuildTarget.WebGL))
                { SessionState.SetBool(Pending, false); throw new InvalidOperationException("Could not activate WebGL build target."); }
                EditorApplication.delayCall += ResumePending;
            }
            else ResumePending();
        }
        static void ResumePending()
        {
            if (!SessionState.GetBool(Pending, false)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += ResumePending; return; }
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.WebGL) return;
            SessionState.SetBool(Pending, false);
            File.WriteAllText("Library/CombatPrototype.webgl.txt", "Building WebGL development player...");
            var result = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { CombatSceneBuilder.ScenePath }, target = BuildTarget.WebGL,
                locationPathName = Output, options = BuildOptions.Development
            });
            if (result == null) { File.WriteAllText("Library/CombatPrototype.webgl.txt", "Failed: Unity did not return a build report. See Editor.log."); return; }
            File.WriteAllText("Library/CombatPrototype.webgl.txt", $"{result.summary.result}\nErrors: {result.summary.totalErrors}\nWarnings: {result.summary.totalWarnings}\nSize: {result.summary.totalSize} bytes\nDuration: {result.summary.totalTime}\nOutput: {Output}\n");
            if (result.summary.result != BuildResult.Succeeded) Debug.LogError("CombatTest WebGL build failed. See Library/CombatPrototype.webgl.txt");
        }
    }
}
