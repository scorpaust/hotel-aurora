using NUnit.Framework;
using UnityEngine.InputSystem;

// Assembly-wide (no namespace): runs once around every PlayMode test in this assembly.
[SetUpFixture]
public sealed class RealMouseOffDuringTests
{
    private Mouse _disabled;

    /// <summary>
    /// Why: InputTestFixture tests leave dead state-change monitors behind for the rest of the run
    /// (see Aurora.Tests.EditMode.PlayModeRunInputCleanup). If the developer moves the real mouse
    /// while later, non-fixture tests run, each move logs "Map index out of range in
    /// ProcessControlStateChange" and the test fails on the unexpected log. No PlayMode test reads
    /// the physical mouse (fixture tests add their own virtual devices), so it is switched off for
    /// the run and back on afterwards.
    /// </summary>
    [OneTimeSetUp]
    public void DisableRealMouse()
    {
        var mouse = Mouse.current;
        if (mouse == null || !mouse.enabled)
            return;

        InputSystem.DisableDevice(mouse);
        _disabled = mouse;
    }

    [OneTimeTearDown]
    public void EnableRealMouse()
    {
        if (_disabled != null && _disabled.added)
            InputSystem.EnableDevice(_disabled);
        _disabled = null;
    }
}
