// Build entry point for the CI platform.
// Copy this file to Assets/Editor/CIBuild.cs and commit it.
//
// The CI calls it once per target:
//   Unity -batchmode -nographics -quit -projectPath <clone> \
//         -buildTarget WebGL -executeMethod CI.BuildScript.PerformBuild \
//         -buildOutput /srv/ci/artifacts/<job>/webgl -buildVersion <commit>
//
// It builds every scene that is enabled in File > Build Settings, and exits
// non-zero when the build fails.

using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CI
{
    public static class BuildScript
    {
        public static void PerformBuild()
        {
            string output = GetArg("-buildOutput");
            string version = GetArg("-buildVersion");

            if (string.IsNullOrEmpty(output))
            {
                Fail("no -buildOutput was passed");
                return;
            }

            string[] scenes = EditorBuildSettings.scenes
                .Where(scene => scene.enabled)
                .Select(scene => scene.path)
                .ToArray();

            if (scenes.Length == 0)
            {
                Fail("no scenes are enabled in Build Settings");
                return;
            }

            if (!string.IsNullOrEmpty(version))
            {
                PlayerSettings.bundleVersion = version;
            }

            string fullOutput = Path.GetFullPath(output);
            Directory.CreateDirectory(Path.GetDirectoryName(fullOutput) ?? ".");

            BuildTarget target = EditorUserBuildSettings.activeBuildTarget;
            Debug.Log($"[CI] building {target} with {scenes.Length} scene(s) to {fullOutput}");

            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = fullOutput,
                target = target,
                options = BuildOptions.None,
            };

            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary summary = report.summary;

            Debug.Log(
                $"[CI] result={summary.result} errors={summary.totalErrors} " +
                $"size={summary.totalSize} bytes time={summary.totalTime}"
            );

            if (summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }

        private static string GetArg(string name)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
            {
                if (args[i] == name)
                {
                    return args[i + 1];
                }
            }
            return null;
        }

        private static void Fail(string message)
        {
            Debug.LogError($"[CI] {message}");
            EditorApplication.Exit(2);
        }
    }
}
