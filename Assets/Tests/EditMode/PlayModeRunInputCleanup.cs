using UnityEditor;
using UnityEditor.TestTools.TestRunner.Api;
using UnityEngine;

namespace Aurora.Tests.EditMode
{
    /// <summary>
    /// After a PlayMode test run, forces a domain reload once the Editor is back in Edit mode.
    ///
    /// Why: this project has domain reload on entering Play disabled, and InputTestFixture saves
    /// and restores the Input System's static state around each test. That restore leaves state
    /// monitors pointing at action assets Unity destroyed when the run left Play mode, so the
    /// first Play session after a test run threw "Map index out of range" / NullReferenceException
    /// on every mouse move and keys stopped responding (seen twice by the user). A domain reload
    /// rebuilds the Input System's static state from scratch. Never reloads while playing.
    /// </summary>
    [InitializeOnLoad]
    internal static class PlayModeRunInputCleanup
    {
        static PlayModeRunInputCleanup()
        {
            var api = ScriptableObject.CreateInstance<TestRunnerApi>();
            api.RegisterCallbacks(new Callbacks());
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
                if (EditorApplication.isPlayingOrWillChangePlaymode)
                    EditorApplication.playModeStateChanged += ReloadOnceInEditMode;
                else
                    Reload();
            }

            public void TestStarted(ITestAdaptor test)
            {
            }

            public void TestFinished(ITestResultAdaptor result)
            {
            }

            private static void ReloadOnceInEditMode(PlayModeStateChange change)
            {
                if (change != PlayModeStateChange.EnteredEditMode)
                    return;

                EditorApplication.playModeStateChanged -= ReloadOnceInEditMode;
                Reload();
            }

            private static void Reload()
            {
                Debug.Log("[Aurora] PlayMode tests finished — reloading the domain to reset the Input System's state.");
                EditorUtility.RequestScriptReload();
            }
        }
    }
}
