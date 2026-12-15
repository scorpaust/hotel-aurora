#nullable enable
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aurora.Editor
{
    /// <summary>
    /// Makes sure <see cref="InputSystem.actions"/> points at the configured project-wide asset
    /// (AuroraInput) before every Play session and after every domain reload.
    ///
    /// Why: InputTestFixture (PlayMode tests) nulls <c>InputSystem.actions</c> during setup and the
    /// null can survive — the Input System persists its manager state across domain reloads for the
    /// whole Editor process. With no project-wide actions, UI Toolkit's InputSystemProvider falls back
    /// to a fresh <c>DefaultInputActions</c> each Play and, on exit, leaves its state-change monitors
    /// on the mouse behind. Every mouse move then logs "Map index out of range in
    /// ProcessControlStateChange" and gameplay input stops responding reliably.
    /// </summary>
    [InitializeOnLoad]
    internal static class ProjectWideActionsGuard
    {
        private const string ConfigKey = "com.unity.input.settings.actions";

        static ProjectWideActionsGuard()
        {
            EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
            EditorApplication.delayCall += Restore;
        }

        private static void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingEditMode || change == PlayModeStateChange.EnteredEditMode)
                Restore();
        }

        private static void Restore()
        {
            if (Application.isPlaying || InputSystem.actions != null)
                return;
            if (!EditorBuildSettings.TryGetConfigObject(ConfigKey, out InputActionAsset configured) || configured == null)
                return;

            InputSystem.actions = configured;
            Debug.Log($"[Aurora] Restored project-wide input actions ({configured.name}) — something (usually InputTestFixture) had cleared them.");
        }
    }
}
