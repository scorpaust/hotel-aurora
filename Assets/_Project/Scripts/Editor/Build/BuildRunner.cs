#nullable enable

using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Aurora.Editor.Build
{
    /// <summary>
    /// CLI-callable build entry points (`-executeMethod Aurora.Editor.Build.BuildRunner.BuildX`).
    /// Each writes to Builds/&lt;profile&gt;/&lt;version&gt;/ and a buildinfo.json alongside it,
    /// then exits batchmode with code 1 on failure so CI can detect it.
    /// </summary>
    public static class BuildRunner
    {
        private const string WebGLTemplate = "PROJECT:AuroraMinimal";

        [MenuItem("Aurora/Build/Web")]
        public static void BuildWeb() => RunWeb(development: false);

        [MenuItem("Aurora/Build/Web (Dev)")]
        public static void BuildWebDev() => RunWeb(development: true);

        [MenuItem("Aurora/Build/Windows")]
        public static void BuildWindows() => RunWindows(development: false, steam: false);

        [MenuItem("Aurora/Build/Windows (Dev)")]
        public static void BuildWindowsDev() => RunWindows(development: true, steam: false);

        [MenuItem("Aurora/Build/Windows (Steam)")]
        public static void BuildSteam() => RunWindows(development: false, steam: true);

        /// <summary>
        /// An APK to try the on-screen pad on a phone (F4-07): development defines, debug key and a
        /// provisional application id. The one for the store, signed and an .aab, is F7-04's.
        /// </summary>
        [MenuItem("Aurora/Build/Android (Test APK)")]
        public static void BuildAndroidTest()
        {
            var android = UnityEditor.Build.NamedBuildTarget.Android;
            var originalId = PlayerSettings.GetApplicationIdentifier(android);
            var originalBundle = EditorUserBuildSettings.buildAppBundle;
            try
            {
                PlayerSettings.SetApplicationIdentifier(android, "com.hotelaurora.test");
                EditorUserBuildSettings.buildAppBundle = false;
                Run("Android", BuildTarget.Android, development: false, extraDefines: new[] { "AURORA_DEV", "APP_UI_EDITOR_ONLY" });
            }
            finally
            {
                PlayerSettings.SetApplicationIdentifier(android, originalId);
                EditorUserBuildSettings.buildAppBundle = originalBundle;
            }
        }

        private static void RunWeb(bool development)
        {
            var originalTemplate = PlayerSettings.WebGL.template;
            var originalCompression = PlayerSettings.WebGL.compressionFormat;
            var originalFallback = PlayerSettings.WebGL.decompressionFallback;
            var originalExceptions = PlayerSettings.WebGL.exceptionSupport;

            try
            {
                PlayerSettings.WebGL.template = WebGLTemplate;
                // TODO F0-04: spec asks for Brotli, but it hung this Editor/Unity combo for
                // over an hour on the data-file compression step (0% CPU, "Not Responding").
                // Using Gzip until that's root-caused — revisit before shipping (F7-01).
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

                Run("Web", BuildTarget.WebGL, development, extraDefines: null);
            }
            finally
            {
                PlayerSettings.WebGL.template = originalTemplate;
                PlayerSettings.WebGL.compressionFormat = originalCompression;
                PlayerSettings.WebGL.decompressionFallback = originalFallback;
                PlayerSettings.WebGL.exceptionSupport = originalExceptions;
            }
        }

        private static void RunWindows(bool development, bool steam)
        {
            var profileName = steam ? "Windows-Steam" : "Windows";
            var extraDefines = steam ? new[] { "STEAM_BUILD" } : null;
            Run(profileName, BuildTarget.StandaloneWindows64, development, extraDefines);
        }

        private static void Run(string profileName, BuildTarget target, bool development, string[]? extraDefines)
        {
            // Addressables bakes content for EditorUserBuildSettings.activeBuildTarget, not
            // for BuildPlayerOptions.target — without this switch, building e.g. Web right
            // after a Windows build silently packs Windows bundles into the Web player
            // (confirmed live: WebGL build loaded StreamingAssets/aa/StandaloneWindows64/...
            // and 404'd in the browser).
            if (EditorUserBuildSettings.activeBuildTarget != target)
            {
                var switched = EditorUserBuildSettings.SwitchActiveBuildTarget(
                    BuildPipeline.GetBuildTargetGroup(target), target);
                if (!switched)
                {
                    Debug.LogError($"[BuildRunner] Could not switch active build target to {target}.");
                    FailBatchmode();
                    return;
                }
            }

            // The tab picked in the build window, which switching leaves behind: Addressables asks it whether
            // the build is possible, and the Web tab answers with its own IL2CPP even for Windows.
            EditorUserBuildSettings.selectedBuildTargetGroup = BuildPipeline.GetBuildTargetGroup(target);

            var cliArgs = Environment.GetCommandLineArgs();
            var version = BuildArgsParser.ResolveVersion(cliArgs, PlayerSettings.bundleVersion);
            var outputRoot = BuildArgsParser.ResolveOutputPath(cliArgs, profileName, version);
            var executableName = PlayerSettings.productName + (target == BuildTarget.Android ? ".apk" : ".exe");
            var locationPathName = target == BuildTarget.WebGL
                ? outputRoot
                : Path.Combine(outputRoot, executableName);

            var namedBuildTarget = UnityEditor.Build.NamedBuildTarget.FromBuildTargetGroup(BuildPipeline.GetBuildTargetGroup(target));

            var previousDefines = PlayerSettings.GetScriptingDefineSymbols(namedBuildTarget);

            if (extraDefines is { Length: > 0 })
            {
                var merged = previousDefines.Split(';')
                    .Concat(extraDefines)
                    .Where(d => !string.IsNullOrWhiteSpace(d))
                    .Distinct()
                    .ToArray();
                PlayerSettings.SetScriptingDefineSymbols(namedBuildTarget, string.Join(";", merged));
            }

            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = locationPathName,
                target = target,
                options = development ? BuildOptions.Development : BuildOptions.None
            };

            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(options);
            }
            finally
            {
                if (extraDefines is { Length: > 0 })
                    PlayerSettings.SetScriptingDefineSymbols(namedBuildTarget, previousDefines);
            }

            if (report.summary.result != BuildResult.Succeeded)
            {
                Debug.LogError($"[BuildRunner] {profileName} build failed: {report.summary.result} " +
                                $"({report.summary.totalErrors} error(s)).");
                FailBatchmode();
                return;
            }

            WriteBuildInfo(outputRoot, version);
            Debug.Log($"[BuildRunner] {profileName} build succeeded: {locationPathName} " +
                      $"({report.summary.totalSize / 1024 / 1024} MB).");
        }

        private static void WriteBuildInfo(string outputRoot, string version)
        {
            Directory.CreateDirectory(outputRoot);

            var commit = TryGetGitCommit() ?? "unknown";
            var json = "{\n" +
                       $"  \"version\": \"{version}\",\n" +
                       $"  \"commit\": \"{commit}\",\n" +
                       $"  \"builtAtUtc\": \"{DateTime.UtcNow:O}\"\n" +
                       "}\n";

            File.WriteAllText(Path.Combine(outputRoot, "buildinfo.json"), json);
        }

        private static string? TryGetGitCommit()
        {
            try
            {
                using var process = Process.Start(new ProcessStartInfo
                {
                    FileName = "git",
                    Arguments = "rev-parse --short HEAD",
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                });

                if (process == null)
                    return null;

                var output = process.StandardOutput.ReadToEnd().Trim();
                process.WaitForExit(2000);
                return string.IsNullOrEmpty(output) ? null : output;
            }
            catch
            {
                return null;
            }
        }

        private static void FailBatchmode()
        {
            if (UnityEngine.Application.isBatchMode)
                EditorApplication.Exit(1);
        }
    }
}
