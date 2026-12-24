#nullable enable
using System;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Aurora.Editor
{
    /// <summary>
    /// Gives the Editor its real keyboard and mouse back when a test run has lost them.
    ///
    /// Why: a domain reload in the middle of an InputTestFixture test makes the Input System save the
    /// fixture's virtual devices as its own state. The operating system announces the real ones only
    /// once per Editor process, so from then on no key or click reached the game until a restart.
    /// Before every Play it remembers them (for this Editor process only) or, if gone, announces them again.
    /// </summary>
    [InitializeOnLoad]
    internal static class RealInputDevicesGuard
    {
        private const string SessionKey = "Aurora.RealInputDevices";

        [Serializable]
        private struct Known
        {
            public int[] Ids;
            public string[] Descriptions;
        }

        static RealInputDevicesGuard()
        {
            EditorApplication.playModeStateChanged += change =>
            {
                if (change == PlayModeStateChange.ExitingEditMode)
                    Check();
            };
        }

        private static bool HasRealDevices =>
            InputSystem.devices.Any(d => d.native && d is Keyboard) && InputSystem.devices.Any(d => d.native && d is Mouse);

        private static void Check()
        {
            if (!HasRealDevices)
                InputSystem.Update(); // after a reload, it only puts its devices back on the first update
            if (HasRealDevices)
            {
                var real = InputSystem.devices.Where(d => d.native).ToArray();
                SessionState.SetString(SessionKey, JsonUtility.ToJson(new Known
                {
                    Ids = real.Select(d => d.deviceId).ToArray(),
                    Descriptions = real.Select(d => d.description.ToJson()).ToArray()
                }));
                return;
            }

            var saved = SessionState.GetString(SessionKey, "");
            if (saved.Length == 0)
                return;
            var known = JsonUtility.FromJson<Known>(saved);
            foreach (var device in InputSystem.devices.Where(d => !d.native).ToArray())
                InputSystem.RemoveDevice(device);
            // Not public: without it the only way back is restarting the Editor.
            var announce = Type.GetType("UnityEngineInternal.Input.NativeInputSystem, UnityEngine.InputModule")
                ?.GetMethod("NotifyDeviceDiscovered", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            if (announce != null)
                for (var i = 0; i < known.Ids.Length; i++)
                    announce.Invoke(null, new object[] { known.Ids[i], known.Descriptions[i] });

            if (HasRealDevices)
                Debug.Log("[Aurora] Gave the Editor its real keyboard and mouse back (a test run had lost them).");
            else
                Debug.LogWarning("[Aurora] The Editor lost its real keyboard and mouse: the game will not respond to input. Restart the Editor.");
        }
    }
}
