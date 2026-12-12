#nullable enable

namespace Aurora.Core
{
    public enum InputContext
    {
        Gameplay,
        UI,
        Dialogue,
        Cutscene,
        Pause,
        // F1-05: Tomas is busy disassembling; the world (and any chase) keeps running.
        Mechanism
    }
}
