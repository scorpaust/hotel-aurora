using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Aurora.Tests.EditMode
{
    /// <summary>
    /// After a PlayMode test run, forces a domain reload once the Editor has fully settled back in
    /// Edit mode (the Test Runner has restored the user's scenes).
    ///
    /// Why: InputTestFixture nulls the project-wide actions during each test, so UI Toolkit's
    /// InputSystemProvider falls back to a fresh DefaultInputActions and, when it shuts down, leaves
    /// that asset's state-change monitors registered on the mouse. They outlive the run (domain
    /// reload on entering Play is disabled) and every mouse move in later Play sessions logs
    /// "Map index out of range in ProcessControlStateChange". Only a domain reload clears them.
    /// See also Aurora.Editor.ProjectWideActionsGuard, which stops the same leak outside tests.
    ///
    /// The reload waits until the active scene is no longer the runner's temporary InitTestScene
    /// and a few more frames have passed: reloading straight from RunFinished interrupted the
    /// runner's scene restore and left the user in InitTestScene.
    /// </summary>
    [InitializeOnLoad]
    internal static class PlayModeRunInputCleanup
    {
        private const int SettleFrames = 10;
        private static int _settledFrames;

        static PlayModeRunInputCleanup()
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Callbacks());
        }

        private static void ScheduleReload()
        {
            _settledFrames = 0;
            EditorApplication.update -= WaitThenReload;
            EditorApplication.update += WaitThenReload;
        }

        private static void WaitThenReload()
        {
            var settled = !EditorApplication.isPlayingOrWillChangePlaymode
                && !EditorApplication.isCompiling
                && !EditorApplication.isUpdating
                && !UnityEngine.SceneManagement.SceneManager.GetActiveScene().path.Contains("InitTestScene");

            _settledFrames = settled ? _settledFrames + 1 : 0;
            if (_settledFrames < SettleFrames)
                return;

            EditorApplication.update -= WaitThenReload;
            Debug.Log("[Aurora] PlayMode tests finished — reloading the domain to reset the Input System's state.");
            EditorUtility.RequestScriptReload();
        }

        private sealed class Callbacks : ICallbacks
        {
            private bool _ranPlayMode;

            public void RunStarted(ITestAdaptor testsToRun) =>
                _ranPlayMode = (testsToRun.TestMode & TestMode.PlayMode) != 0;

            public void RunFinished(ITestResultAdaptor result)
            {
                if (!_ranPlayMode)
                    return;

                _ranPlayMode = false;
                ScheduleReload();
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
            }
        }
    }
}
